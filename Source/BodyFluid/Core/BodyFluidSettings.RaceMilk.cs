using System.Collections.Generic;
using System.Linq;
using BodyFluid.UI;
using RimWorld;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Core;

internal partial class BodyFluidSettings : ModSettings
{
    internal void UpdateBodyFluidSettings()
    {
        if (Current.Game != null && Find.Maps != null)
        {
            foreach (Pawn p in PawnsFinder.AllMaps)
            {
                if (p?.Comp_BodyFluidMilkable() is Comp_BodyFluidMilkable comp)
                    comp.EnsureAllowedLists();
            }
        }
        EventHelper.TriggerSettingsChanged();
        pawnDefs ??= GetMilkablePawns();
        defaultMilkProducts ??= GetDefaultMilkProducts();
        HediffDefOf.Lactating.maxSeverity = 100f; // 允许 severity 自由叠加
        humanlikeBreastfeed ??= new HumanlikeBreastfeed();
        animalBreastfeed ??= new AnimalBreastfeed();
        mechanoidBreastfeed ??= new MechanoidBreastfeed();
        foreach (ThingDef pawnDef in pawnDefs)
        {
            UpdateBodyFluidMilkableComp(pawnDef);
        }
        productDefs = GetProductDefs();
        foreach (ThingDef milkDef in productDefs)
        {
            AddOrSetShowProducerComp(milkDef);
        }
        // Recipe products from human milk (e.g. vanilla Milk) can show producer
        ThingDef vanillaMilk = DefDatabase<ThingDef>.GetNamedSilentFail("Milk");
        if (vanillaMilk != null)
            AddOrSetShowProducerComp(vanillaMilk);
        EnsureDefaultPawnTags();
        if (Current.Game != null && Find.Maps != null)
        {
            foreach (Pawn pawn in PawnsFinder.AllMaps)
                pawn.LactatingHediffWithComps()?.SetDirty();
        }
    }
    private void UpdateBodyFluidMilkableComp(ThingDef pawnDef)
    {
        // 设计原则 3：不重复定义「种族是否产奶」底层规则；仅用 namesToProducts 与设置做开关，默认值来自 GetDefaultMilkProduct(Def)。
        CompProperties_Milkable compProperties = pawnDef.GetCompProperties<CompProperties_Milkable>();
        if (compProperties == null)
        {
            compProperties = new CompProperties_Milkable();
            pawnDef.comps.Add(compProperties);
        }
        if (!namesToProducts.ContainsKey(pawnDef.defName))
        {
            namesToProducts.Add(pawnDef.defName, GetDefaultMilkProduct(pawnDef));
        }
        compProperties.Set(namesToProducts[pawnDef.defName], pawnDef.race.Humanlike);
    }

    /// <summary>设计原则 3/4：默认产奶开关与奶量来自 Def（Humanlike/体型），不手写底层规则；实际开关由 namesToProducts + 设置决定。</summary>
    internal static RaceMilkType GetDefaultMilkProduct(ThingDef def)
    {
        if (defaultMilkProducts == null)
            defaultMilkProducts = new Dictionary<ThingDef, RaceMilkType>();
        if (defaultMilkProducts.TryGetValue(def, out RaceMilkType stored))
            return stored.Clone();

        RaceMilkType milkProduct = new();
        if (def.race.Humanlike)
        {
            milkProduct.milkAmount = Mathf.Max(1, Mathf.FloorToInt(3f * def.race.baseBodySize / ThingDefOf.Human.race.baseBodySize));
            milkProduct.isMilkable = true;
            milkProduct.milkTypeDefName = BodyFluidDefOf.BodyFluid_HumanMilk.defName;
        }
        else
        {
            milkProduct.isMilkable = false;
            milkProduct.milkAmount = Mathf.Max(1, Mathf.FloorToInt(14f * def.race.baseBodySize / ThingDefOf.Cow.race.baseBodySize));
        }
        defaultMilkProducts[def] = milkProduct.Clone();
        return milkProduct;
    }
    private void AddOrSetShowProducerComp(ThingDef milkDef)
    {
        CompProperties_ShowProducer compProperties = milkDef.GetCompProperties<CompProperties_ShowProducer>();
        if (compProperties == null)
        {
            compProperties = new CompProperties_ShowProducer();
            milkDef.comps.Add(compProperties);
        }
    }
    #region Internal setting getters
    internal static bool IsMilkable(string name)
    {
        if (string.IsNullOrEmpty(name)) return false;
        if (raceCannotLactate != null && raceCannotLactate.Contains(name))
            return false;
        if (raceCanAlwaysLactate != null && raceCanAlwaysLactate.Contains(name))
            return true;
        if (namesToProducts.ContainsKey(name))
        {
            return namesToProducts[name].isMilkable;
        }
        return false;
    }
    internal static bool IsMilkable(Pawn pawn)
    {
        if (pawn?.def?.defName == null) return false;
        return IsMilkable(pawn.def.defName);
    }
    /// <summary>这些产物默认在名字上标产主。已有存档里玩家关掉的标记不会被改回来。</summary>
    static readonly string[] DefaultTaggedProductDefs =
    {
        "Milk", "Cumpilation_Cum", "BodyFluid_GirlCum", "BodyFluid_GirlCumScent", "BodyFluid_HumanMilk", "BodyFluid_HumanMilkYogurt", "BodyFluid_HumanMilkCheese", "BodyFluid_HumanMilkMash"
    };

    internal static bool DefaultTagPawn(string defName)
    {
        if (string.IsNullOrEmpty(defName)) return false;
        for (int i = 0; i < DefaultTaggedProductDefs.Length; i++)
        {
            if (DefaultTaggedProductDefs[i] == defName) return true;
        }
        return false;
    }

    private static void EnsureDefaultPawnTags()
    {
        productsToTags ??= new Dictionary<string, MilkTag>();
        foreach (string defName in DefaultTaggedProductDefs)
        {
            if (DefDatabase<ThingDef>.GetNamedSilentFail(defName) == null) continue;
            if (!productsToTags.ContainsKey(defName))
                productsToTags.Add(defName, new MilkTag(defName, true, false));
        }
    }

    internal static bool HasPawnTag(Thing thing)
    {
        if (thing == null) { return false; }
        if (productsToTags == null) return false;
        if (productsToTags.ContainsKey(thing.def.defName))
        {
            MilkTag tag = productsToTags[thing.def.defName];
            if (tag.TagPawn && thing is ThingWithComps)
            {
                return true;
            }
        }
        return false;
    }
    internal static bool HasRaceTag(Thing thing)
    {
        if (thing == null) { return false; }
        if (productsToTags == null) return false;
        if (productsToTags.ContainsKey(thing.def.defName))
        {
            MilkTag tag = productsToTags[thing.def.defName];
            if (tag.TagRace && thing is ThingWithComps)
            {
                return true;
            }
        }
        return false;
    }
    internal static bool MilkTypeCanBreastfeed(Pawn mom)
    {
        ThingDef milkDef = mom.MilkDef();
        if (milkDef?.ingestible == null) { return false; }
        if (milkDef.IsNutritionGivingIngestible) { return true; }
        if (milkDef.ingestible.drugCategory == DrugCategory.None && milkDef.ingestible.outcomeDoers.NullOrEmpty()) { return false; }
        return true;
    }
    internal static bool CanBreastfeedEver(Pawn mom, Pawn baby)
    {
        if (mom == null || baby == null || mom == baby || mom.RaceProps == null || baby.RaceProps == null) { return false; }
        if (mom.RaceProps.Humanlike && !mom.IsAdult()) { return false; }
        if (mom.RaceProps.Humanlike && humanlikeBreastfeed.AllowBreastfeeding)
        {
            if (baby.RaceProps.Humanlike && humanlikeBreastfeed.BreastfeedHumanlike)
            {
                return true;
            }
            if (baby.RaceProps.Animal && humanlikeBreastfeed.BreastfeedAnimal)
            {
                return true;
            }
            if (baby.RaceProps.IsMechanoid)
            {
                if (humanlikeBreastfeed.BreastfeedMechanoid) { return true; }
                if (MechanitorUtility.IsMechanitor(mom) && MechanitorUtility.GetOverseer(baby) == mom && humanlikeBreastfeed.OverseerBreastfeed) { return true; }
            }
            return false;
        }
        if (mom.RaceProps.Animal && animalBreastfeed.AllowBreastfeeding)
        {
            if (baby.RaceProps.Humanlike && animalBreastfeed.BreastfeedHumanlike)
            {
                return true;
            }
            if (baby.RaceProps.Animal && animalBreastfeed.BreastfeedAnimal)
            {
                return true;
            }
            if (baby.RaceProps.IsMechanoid && animalBreastfeed.BreastfeedMechanoid)
            {
                return true;
            }
            return false;
        }
        if (mom.RaceProps.IsMechanoid && mechanoidBreastfeed.AllowBreastfeeding)
        {
            if (baby.RaceProps.Humanlike && mechanoidBreastfeed.BreastfeedHumanlike)
            {
                return true;
            }
            if (baby.RaceProps.Animal && mechanoidBreastfeed.BreastfeedAnimal)
            {
                return true;
            }
            if (baby.RaceProps.IsMechanoid && mechanoidBreastfeed.BreastfeedMechanoid)
            {
                return true;
            }
            return false;
        }
        return false;
    }
    internal static List<Pawn> GetAutoBreastfeedablePawnsList(Pawn mom)
    {
        if (mom?.MilkTypeCanBreastfeed() != true) return new List<Pawn>();
        if (mom.MapHeld?.mapPawns == null) return new List<Pawn>();
        return mom.MapHeld.mapPawns.AllPawns.Where(baby => mom.AllowedToAutoBreastFeed(baby)).ToList();
    }
    internal static ThingDef GetMilkProductDef(Pawn pawn)
    {
        if (pawn == null) return null;
        // Anomaly：羁押实体产异形奶（有 Def 时）
        if (ModsConfig.AnomalyActive && pawn.IsEntity && BodyFluidDefOf.BodyFluid_AlienMilk != null)
            return BodyFluidDefOf.BodyFluid_AlienMilk;
        // OPT-05：热路径去 LINQ 闭包分配，手写循环找活动奶型基因。
        if (pawn.genes?.GenesListForReading != null)
        {
            var genes = pawn.genes.GenesListForReading;
            for (int i = 0; i < genes.Count; i++)
            {
                var g = genes[i];
                if (g == null || !g.Active || g.def?.defName == null) continue;
                if (!g.def.defName.StartsWith(Constants.MILK_TYPE_PREFIX)) continue;
                ThingDef thingDef = DefDatabase<ThingDef>.GetNamedSilentFail(g.def.defName.Replace(Constants.MILK_TYPE_PREFIX, ""));
                if (thingDef != null)
                    return thingDef;
            }
        }
        var xenoMilk = BodyFluid.Lactation.RaceMilkDefaultsBootstrap.TryGetXenotypeMilk(pawn);
        if (xenoMilk != null) return xenoMilk;
        return namesToProducts.GetWithFallback(pawn.def.defName, new RaceMilkType()).MilkTypeDef;
    }

    /// <summary>供 VRE/虫女等启动时写入 defaultMilkProducts（仅当尚未有条目时）。</summary>
    public static void RegisterDefaultMilkProduct(ThingDef race, ThingDef milk)
    {
        if (race == null || milk == null) return;
        defaultMilkProducts ??= new Dictionary<ThingDef, RaceMilkType>();
        if (defaultMilkProducts.ContainsKey(race)) return;
        defaultMilkProducts[race] = new RaceMilkType
        {
            isMilkable = true,
            milkTypeDefName = milk.defName,
            milkAmount = Mathf.Max(1, Mathf.FloorToInt(3f * (race.race?.baseBodySize ?? 1f) / (ThingDefOf.Human.race?.baseBodySize ?? 1f)))
        };
    }
    internal static float GetMilkAmount(Pawn pawn)
    {
        if (pawn?.def?.defName == null) return 0f;
        return namesToProducts.GetWithFallback(pawn.def.defName, new RaceMilkType()).milkAmount;
    }
    /// <summary>当前催乳素耐受严重度 t ∈ [0,1]；完全由游戏内 Hediff/Comp 决定。</summary>
    /// <summary>3.3 动物差异化：种族对催乳药物进水倍率，未配置则 1。</summary>
    internal static float GetRaceDrugDeltaSMultiplier(Pawn pawn)
    {
        if (pawn?.def?.defName == null || raceDrugDeltaSMultiplierByDefName == null) return 1f;
        if (!raceDrugDeltaSMultiplierByDefName.TryGetValue(pawn.def.defName, out float value)) return 1f;
        return Mathf.Clamp(value, 0.1f, 3f);
    }

    internal static float GetProlactinTolerance(Pawn pawn)
        => pawn?.health?.hediffSet?.GetFirstHediffOfDef(BodyFluidDefOf.BodyFluid_Prolactin_Tolerance)?.Severity ?? 0f;

    /// <summary>统一耐受系数：E_tol(t) = max(1 − t, 0.05)。启用耐受动态时由 comp 的 E 计算。</summary>
    internal static float GetProlactinToleranceFactor(Pawn pawn)
    {
        if (!allowToleranceAffectMilk) return 1f;
        if (enableToleranceDynamic && pawn != null)
        {
            var lactating = pawn.LactatingHediffWithComps();
            var comp = lactating?.TryGetComp<HediffComp_BodyFluidLactating>();
            if (comp != null)
                return GetProlactinToleranceFactorFromE(comp.GetEffectiveToleranceE());
        }
        float t = GetProlactinTolerance(pawn);
        return GetProlactinToleranceFactor(t);
    }

    /// <summary>耐受动态：由 mod 维护的 E 得到 E_tol = [max(1−E, 0.05)]^exponent。</summary>
    internal static float GetProlactinToleranceFactorFromE(float E)
    {
        if (!allowToleranceAffectMilk) return 1f;
        float e = Mathf.Max(1f - Mathf.Clamp01(E), PoolModelConstants.EffectiveDrugFactorMin);
        return Mathf.Pow(e, Mathf.Clamp(toleranceFlowImpactExponent, 0.1f, 3f));
    }

    /// <summary>统一耐受系数（按严重度 t）：E_tol(t) = [max(1 − t, 0.05)]^exponent；allowToleranceAffectMilk 关闭时恒为 1。</summary>
    internal static float GetProlactinToleranceFactor(float toleranceSeverity)
    {
        if (!allowToleranceAffectMilk) return 1f;
        float e = Mathf.Max(1f - toleranceSeverity, PoolModelConstants.EffectiveDrugFactorMin);
        return Mathf.Pow(e, Mathf.Clamp(toleranceFlowImpactExponent, 0.1f, 3f));
    }
    #endregion
}
