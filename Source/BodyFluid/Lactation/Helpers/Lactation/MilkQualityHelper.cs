using System.Linq;
using BodyFluid.Core;
using static BodyFluid.Data.ForemilkHindmilkMath;
using RimWorld;
using UnityEngine;
using Verse;
using BodyFluid.Compat;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>奶质量：阈值、食用心情、婴儿禁劣质。见 记忆库/逻辑.md §12.11。</summary>
public static class MilkQualityHelper
{
    public const float PoorThreshold = 0.5f;
    public const float GoodThreshold = 0.85f;
    public const float ExcellentThreshold = 0.95f;
    /// <summary>含病对抽奶时质量上限（劣质档）。</summary>
    public const float MastitisDrainQualityCap = 0.35f;

    public static bool IsPoor(float milkQuality) => milkQuality >= 0f && milkQuality < PoorThreshold;
    public static bool IsGood(float milkQuality) => milkQuality >= GoodThreshold;
    public static bool IsExcellent(float milkQuality) => milkQuality >= ExcellentThreshold;

    /// <summary>从物品读已盖章质量；未盖章返回 -1。</summary>
    public static float GetStampedQuality(Thing food)
    {
        if (food == null) return -1f;
        var show = food.TryGetComp<Comp_ShowProducer>();
        return show?.milkQuality ?? -1f;
    }

    /// <summary>挤奶盖章用：基础 GetMilkQuality，若本次扣到带乳腺炎的乳对则压到劣质档。</summary>
    public static float QualityForGather(Pawn milked, System.Collections.Generic.List<string> drainedKeys)
    {
        return BaseQualityForGather(milked, drainedKeys);
    }

    static float BaseQualityForGather(Pawn milked, System.Collections.Generic.List<string> drainedKeys)
    {
        if (!BodyFluidSettings.enableMilkQuality || milked == null) return -1f;
        float q = milked.LactatingHediffComp()?.GetMilkQuality() ?? 1f;
        if (DrainedMastiticPair(milked, drainedKeys))
            q = Mathf.Min(q, MastitisDrainQualityCap);
        var milk = milked.Comp_BodyFluidMilkable();
        if (milk != null && milk.demonClimaxQualityBoostUntilTick > 0
            && Find.TickManager != null
            && Find.TickManager.TicksGame < milk.demonClimaxQualityBoostUntilTick)
            q = Mathf.Min(1f, q + 0.08f);
        return q;
    }

    public static float QualityValueFactor(float milkQuality) => NutritionAndValueFactor(milkQuality);

    /// <summary>成人排空产瓶：前奶/后奶深度 + 可选质量系统（关质量时仍用 1.0 基底调制营养）。</summary>
    public static float QualityForAdultDrainStamp(Pawn milked, System.Collections.Generic.List<string> drainedKeys, float depth01)
    {
        float q = QualityForGather(milked, drainedKeys);
        if (q < 0f) q = 1f;
        return ModulateQuality(q, depth01);
    }

    public static bool DrainedMastiticPair(Pawn milked, System.Collections.Generic.List<string> drainedKeys)
    {
        if (milked == null || drainedKeys == null || drainedKeys.Count == 0) return false;
        if (BodyFluidDefOf.BodyFluid_Mastitis == null || milked.health?.hediffSet == null) return false;
        var milk = milked.Comp_BodyFluidMilkable();
        milk?.PruneMastitisInflamedSides();
        var inflamed = milk?.MastitisInflamedSides;
        if (inflamed != null && inflamed.Count > 0)
        {
            for (int i = 0; i < drainedKeys.Count; i++)
            {
                string key = drainedKeys[i];
                if (!QualityPoolDrainMath.CountsTowardMastitisCap(milk.qualityPoolDrainedKeysValid, milk.qualityPoolDrainedKeys, key))
                    continue;
                if (inflamed.Contains(key)) return true;
            }
            return false;
        }
        for (int i = 0; i < drainedKeys.Count; i++)
        {
            BodyPartRecord part = milked.GetPartForSideKey(drainedKeys[i]);
            if (part == null) continue;
            if (milked.GetMilkFlowMultiplierFromConditions(part) < 0.999f)
                return true;
        }
        return false;
    }

    /// <summary>母体任一对乳有乳腺炎（Conditions 惩罚）。亲喂无 drainedKeys 回退用。</summary>
    public static bool MotherHasMastiticPair(Pawn milked)
    {
        if (milked == null || BodyFluidDefOf.BodyFluid_Mastitis == null) return false;
        return milked.health?.hediffSet?.HasHediff(BodyFluidDefOf.BodyFluid_Mastitis) == true;
    }

    /// <summary>食用/哺乳后按质量给心情；enableMilkQuality 关则 no-op。</summary>
    public static void ApplyIngestThoughts(Pawn ingester, float milkQuality)
    {
        if (!BodyFluidSettings.enableMilkQuality || ingester?.needs?.mood?.thoughts?.memories == null)
            return;
        if (milkQuality < 0f) return;
        if (IsPoor(milkQuality))
        {
            // 劣质负心情：仅婴儿（0–2 岁 Baby/幼体）；非婴儿不叠惩罚
            if (ingester.IsBabyForNursing() && BodyFluidDefOf.BodyFluid_PoorMilkIngested != null)
                ingester.needs.mood.thoughts.memories.TryGainMemory(BodyFluidDefOf.BodyFluid_PoorMilkIngested);
            return;
        }
        if (!IsGood(milkQuality) || BodyFluidDefOf.BodyFluid_GoodMilkIngested == null) return;
        var thought = (Thought_Memory)ThoughtMaker.MakeThought(BodyFluidDefOf.BodyFluid_GoodMilkIngested);
        if (thought == null) return;
        // stage0 优质；stage1 极优（ThoughtDefs 两档）
        if (IsExcellent(milkQuality) && BodyFluidDefOf.BodyFluid_GoodMilkIngested.stages != null
            && BodyFluidDefOf.BodyFluid_GoodMilkIngested.stages.Count > 1)
            thought.SetForcedStage(1);
        ingester.needs.mood.thoughts.memories.TryGainMemory(thought);
    }

    public static void ApplyIngestThoughtsFromThing(Pawn ingester, Thing food)
    {
        if (food == null) return;
        ApplyIngestThoughts(ingester, GetStampedQuality(food));
        var show = food.TryGetComp<Comp_ShowProducer>();
        if (show != null && show.isColostrum)
            LactationPhysiologyHelper.TryGiveColostrumImmunity(ingester, true);
        // 高质冻奶：额外婴儿免疫（仅冻奶袋；勿用 CompRottable 误伤瓶装人奶）
        if (show != null && IsExcellent(show.milkQuality)
            && BodyFluidDefOf.BodyFluid_FrozenBreastMilk != null
            && food.def == BodyFluidDefOf.BodyFluid_FrozenBreastMilk
            && ingester.IsBabyForNursing())
            LactationPhysiologyHelper.TryGiveColostrumImmunity(ingester, false);
        ApplyFlavorIngestEffects(ingester, show);
        ApplyAgedReserveAndXenotypeEffects(ingester, food, show);
        EcoSocialHelper.NotifyWarmMilkDrink(ingester, food);
        // Royalty：贵族饮用优质奶额外满意
        if (BodyFluidSettings.enableMilkQuality && show != null && IsGood(show.milkQuality)
            && ModsConfig.RoyaltyActive && ingester?.royalty?.MostSeniorTitle != null)
        {
            ThoughtDef royal = BodyFluidDefOf.BodyFluid_RoyalFineDairy;
            if (royal != null)
                ingester.needs?.mood?.thoughts?.memories?.TryGainMemory(royal);
        }
    }

    /// <summary>4.2 单产主臻选熟成乳品 + 4.4 高脉安神蜜乳等特色风味饮用增益（纯无酒精）。</summary>
    public static void ApplyAgedReserveAndXenotypeEffects(Pawn ingester, Thing food, Comp_ShowProducer show)
    {
        if (ingester == null || food?.def == null) return;
        string defName = food.def.defName;

        // 4.4 高脉安神蜜乳心情舒缓（Hediff 已由 outcomeDoers 挂载）
        if (defName == "BodyFluid_HighmateNectarMilk")
        {
            ThoughtDef nectarThought = DefDatabase<ThoughtDef>.GetNamedSilentFail("BodyFluid_HighmateNectarThought");
            if (nectarThought != null)
                ingester.needs?.mood?.thoughts?.memories?.TryGainMemory(nectarThought);
        }

        // 4.2 单产主臻选熟成乳 / 熟成乳酪（纯无酒精）
        if (defName != "BodyFluid_AgedReserveMilk" && defName != "BodyFluid_AgedReserveCheese")
            return;

        Pawn producer = show?.producer;
        if (producer != null && producer != ingester && ingester.needs?.mood?.thoughts?.memories != null)
        {
            bool isPartner = LovePartnerRelationUtility.LovePartnerRelationExists(ingester, producer);
            bool isKin = !isPartner && ingester.relations != null
                && (ingester.relations.FamilyByBlood.Contains(producer)
                    || ingester.relations.DirectRelationExists(PawnRelationDefOf.Parent, producer)
                    || ingester.relations.DirectRelationExists(PawnRelationDefOf.Child, producer)
                    || ingester.relations.DirectRelationExists(PawnRelationDefOf.Sibling, producer));

            if (isPartner || isKin)
            {
                ThoughtDef bondDef = DefDatabase<ThoughtDef>.GetNamedSilentFail("BodyFluid_AgedReserveBondSipped");
                if (bondDef != null)
                {
                    var mem = (Thought_MemorySocial)ThoughtMaker.MakeThought(bondDef);
                    if (mem != null)
                    {
                        if (isPartner && bondDef.stages != null && bondDef.stages.Count > 1)
                            mem.SetForcedStage(1);
                        ingester.needs.mood.thoughts.memories.TryGainMemory(mem, producer);
                    }
                }
                return;
            }
        }

        ThoughtDef reserveDef = DefDatabase<ThoughtDef>.GetNamedSilentFail("BodyFluid_AgedReserveSipped");
        if (reserveDef != null)
            ingester.needs?.mood?.thoughts?.memories?.TryGainMemory(reserveDef);
    }

    /// <summary>异种风味饮用效果。见 记忆库/逻辑.md §12.16。</summary>
    public static void ApplyFlavorIngestEffects(Pawn ingester, Comp_ShowProducer show)
    {
        if (ingester?.health == null || show == null) return;
        switch (show.flavorOrigin)
        {
            case MilkFlavorOrigin.Fungoid:
            {
                var toxic = ingester.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.ToxicBuildup);
                if (toxic != null)
                    toxic.Severity = Mathf.Max(0f, toxic.Severity - 0.05f);
                TryGainFungoidFlavorMemory(ingester, show);
                break;
            }
            case MilkFlavorOrigin.Phytokin:
                if (ingester.needs?.rest != null)
                    ingester.needs.rest.CurLevel = Mathf.Min(ingester.needs.rest.MaxLevel, ingester.needs.rest.CurLevel + 0.05f);
                if (BodyFluidDefOf.BodyFluid_PhytokinDairyRefresh != null)
                    ingester.needs?.mood?.thoughts?.memories?.TryGainMemory(BodyFluidDefOf.BodyFluid_PhytokinDairyRefresh);
                break;
            case MilkFlavorOrigin.Alien:
                if (BodyFluidDefOf.BodyFluid_AlienDairyEerie != null
                    && !IdeoCompat.HasPrecept(ingester, "BodyFluid_Milking_RanchUtility"))
                    ingester.needs?.mood?.thoughts?.memories?.TryGainMemory(BodyFluidDefOf.BodyFluid_AlienDairyEerie);
                break;
        }
    }

    static void TryGainFungoidFlavorMemory(Pawn ingester, Comp_ShowProducer show)
    {
        if (ingester?.needs?.mood?.thoughts?.memories == null || show == null) return;
        if (!ingester.IsAdult()) return;
        if (show.flavorOrigin != MilkFlavorOrigin.Fungoid) return;
        if (show.producer == null && show.milkQuality < 0f) return;
        if (BodyFluidDefOf.BodyFluid_FungoidFlavorSipped == null) return;
        string label = show.FlavorTransformLabel();
        if (label.NullOrEmpty()) return;
        var mem = (Thought_Memory_FlavorDairy)ThoughtMaker.MakeThought(BodyFluidDefOf.BodyFluid_FungoidFlavorSipped);
        if (mem == null) return;
        mem.flavorDisplayLabel = label;
        ingester.needs.mood.thoughts.memories.TryGainMemory(mem);
    }

    /// <summary>婴儿（0–2 岁 Baby）不可食用已盖章的劣质奶制品。</summary>
    public static bool IsBabyBlockedByPoorMilk(Pawn consumer, Thing food)
    {
        if (!BodyFluidSettings.enableMilkQuality || consumer == null || food == null) return false;
        if (!consumer.RaceProps.Humanlike) return false;
        if (!consumer.IsBabyForNursing()) return false;
        return IsPoor(GetStampedQuality(food));
    }

    /// <summary>从配方原料取最低已盖章质量（未盖章原料忽略）；全无则 -1。</summary>
    public static float MinIngredientQuality(System.Collections.Generic.List<Thing> ingredients)
    {
        float min = float.MaxValue;
        bool any = false;
        if (ingredients == null) return -1f;
        for (int i = 0; i < ingredients.Count; i++)
        {
            float q = GetStampedQuality(ingredients[i]);
            if (q < 0f) continue;
            any = true;
            if (q < min) min = q;
        }
        return any ? min : -1f;
    }
}
