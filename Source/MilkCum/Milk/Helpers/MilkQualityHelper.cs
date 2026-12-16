using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Data;
using static MilkCum.Milk.Data.ForemilkHindmilkMath;
using MilkCum.Milk.Thoughts;
using RimWorld;
using UnityEngine;
using Verse;
using MilkCum.Compat;

namespace MilkCum.Milk.Helpers;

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
        var show = food.TryGetComp<CompShowProducer>();
        return show?.milkQuality ?? -1f;
    }

    /// <summary>挤奶盖章用：基础 GetMilkQuality，若本次扣到带乳腺炎的乳对则压到劣质档。</summary>
    public static float QualityForGather(Pawn milked, System.Collections.Generic.List<string> drainedKeys)
    {
        return BaseQualityForGather(milked, drainedKeys);
    }

    /// <summary>单侧排空深度调制后的盖章质量（gameplay 前奶/后奶）。</summary>
    public static float QualityForGatherAtDepth(Pawn milked, System.Collections.Generic.List<string> drainedKeys, float depth01)
    {
        float q = BaseQualityForGather(milked, drainedKeys);
        if (q < 0f) return -1f;
        return ModulateQuality(q, depth01);
    }

    static float BaseQualityForGather(Pawn milked, System.Collections.Generic.List<string> drainedKeys)
    {
        if (!MilkCumSettings.enableMilkQuality || milked == null) return -1f;
        float q = milked.LactatingHediffComp()?.GetMilkQuality() ?? 1f;
        if (DrainedMastiticPair(milked, drainedKeys))
            q = Mathf.Min(q, MastitisDrainQualityCap);
        var milk = milked.CompMilkCumMilkable();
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
        if (MilkCumDefOf.MilkCum_Mastitis == null || milked.health?.hediffSet == null) return false;
        var milk = milked.CompMilkCumMilkable();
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
            string poolKey = BreastPoolExtensions.GetPoolKeyFromSideKey(drainedKeys[i]);
            BodyPartRecord part = milked.GetPartForPoolKey(poolKey);
            if (part == null) continue;
            if (milked.GetMilkFlowMultiplierFromConditions(part) < 0.999f)
                return true;
        }
        return false;
    }

    /// <summary>母体任一对乳有乳腺炎（Conditions 惩罚）。亲喂无 drainedKeys 回退用。</summary>
    public static bool MotherHasMastiticPair(Pawn milked)
    {
        if (milked == null || MilkCumDefOf.MilkCum_Mastitis == null) return false;
        return milked.health?.hediffSet?.HasHediff(MilkCumDefOf.MilkCum_Mastitis) == true;
    }

    /// <summary>食用/哺乳后按质量给心情；enableMilkQuality 关则 no-op。</summary>
    public static void ApplyIngestThoughts(Pawn ingester, float milkQuality)
    {
        if (!MilkCumSettings.enableMilkQuality || ingester?.needs?.mood?.thoughts?.memories == null)
            return;
        if (milkQuality < 0f) return;
        if (IsPoor(milkQuality))
        {
            // 劣质负心情：婴儿/幼童；成人不叠惩罚（避免人人喝一口都崩）
            if (!ingester.IsAdult() && MilkCumDefOf.MilkCum_PoorMilkIngested != null)
                ingester.needs.mood.thoughts.memories.TryGainMemory(MilkCumDefOf.MilkCum_PoorMilkIngested);
            return;
        }
        if (!IsGood(milkQuality) || MilkCumDefOf.MilkCum_GoodMilkIngested == null) return;
        var thought = (Thought_Memory)ThoughtMaker.MakeThought(MilkCumDefOf.MilkCum_GoodMilkIngested);
        if (thought == null) return;
        // stage0 优质；stage1 极优（ThoughtDefs 两档）
        if (IsExcellent(milkQuality) && MilkCumDefOf.MilkCum_GoodMilkIngested.stages != null
            && MilkCumDefOf.MilkCum_GoodMilkIngested.stages.Count > 1)
            thought.SetForcedStage(1);
        ingester.needs.mood.thoughts.memories.TryGainMemory(thought);
    }

    public static void ApplyIngestThoughtsFromThing(Pawn ingester, Thing food)
    {
        if (food == null) return;
        ApplyIngestThoughts(ingester, GetStampedQuality(food));
        var show = food.TryGetComp<CompShowProducer>();
        if (show != null && show.isColostrum)
            LactationPhysiologyHelper.TryGiveColostrumImmunity(ingester, true);
        // 高质冻奶：额外婴儿免疫（仅冻奶袋；勿用 CompRottable 误伤瓶装人奶）
        if (show != null && IsExcellent(show.milkQuality)
            && MilkCumDefOf.MilkCum_FrozenBreastMilk != null
            && food.def == MilkCumDefOf.MilkCum_FrozenBreastMilk
            && !ingester.IsAdult())
            LactationPhysiologyHelper.TryGiveColostrumImmunity(ingester, false);
        ApplyFlavorIngestEffects(ingester, show);
        EcoSocialHelper.NotifyWarmMilkDrink(ingester, food);
        // Royalty：贵族饮用优质奶额外满意
        if (MilkCumSettings.enableMilkQuality && show != null && IsGood(show.milkQuality)
            && ModsConfig.RoyaltyActive && ingester?.royalty?.MostSeniorTitle != null)
        {
            ThoughtDef royal = DefDatabase<ThoughtDef>.GetNamedSilentFail("MilkCum_RoyalFineDairy");
            if (royal != null)
                ingester.needs?.mood?.thoughts?.memories?.TryGainMemory(royal);
        }
    }

    /// <summary>异种风味饮用效果。见 记忆库/逻辑.md §12.16。</summary>
    public static void ApplyFlavorIngestEffects(Pawn ingester, CompShowProducer show)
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
                if (MilkCumDefOf.MilkCum_PhytokinDairyRefresh != null)
                    ingester.needs?.mood?.thoughts?.memories?.TryGainMemory(MilkCumDefOf.MilkCum_PhytokinDairyRefresh);
                break;
            case MilkFlavorOrigin.Alien:
                if (MilkCumDefOf.MilkCum_AlienDairyEerie != null
                    && !IdeoCompat.HasPrecept(ingester, "MilkCum_Milking_RanchUtility"))
                    ingester.needs?.mood?.thoughts?.memories?.TryGainMemory(MilkCumDefOf.MilkCum_AlienDairyEerie);
                break;
        }
    }

    static void TryGainFungoidFlavorMemory(Pawn ingester, CompShowProducer show)
    {
        if (ingester?.needs?.mood?.thoughts?.memories == null || show == null) return;
        if (!ingester.IsAdult()) return;
        if (show.flavorOrigin != MilkFlavorOrigin.Fungoid) return;
        if (show.producer == null && show.milkQuality < 0f) return;
        if (MilkCumDefOf.MilkCum_FungoidFlavorSipped == null) return;
        string label = show.FlavorTransformLabel();
        if (label.NullOrEmpty()) return;
        var mem = (Thought_Memory_FlavorDairy)ThoughtMaker.MakeThought(MilkCumDefOf.MilkCum_FungoidFlavorSipped);
        if (mem == null) return;
        mem.flavorDisplayLabel = label;
        ingester.needs.mood.thoughts.memories.TryGainMemory(mem);
    }

    /// <summary>婴儿/幼体不可食用已盖章的劣质奶制品。</summary>
    public static bool IsBabyBlockedByPoorMilk(Pawn consumer, Thing food)
    {
        if (!MilkCumSettings.enableMilkQuality || consumer == null || food == null) return false;
        if (!consumer.RaceProps.Humanlike) return false;
        if (!consumer.DevelopmentalStage.Baby() && !consumer.DevelopmentalStage.Child()) return false;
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
