using System;
using System.Collections.Generic;
using MilkCum.Milk.Data;
using MilkCum.Milk.Helpers;
using rjw;
using UnityEngine;
using Verse;

namespace MilkCum.RJW;

/// <summary>
/// RJW 胸型特性表：defName 精确映射 + 关键字回退；可选 <see cref="MilkCumBreastTraitExtension"/> 覆盖。
/// 不依赖 XML Patch 强绑 RJW Def，避免第三方胸型变体 / 加载顺序漏扩展。
/// </summary>
public static class RJWBreastTypeProfile
{
    static readonly Dictionary<string, BreastTraitProfile> Exact = new()
    {
        ["FeaturelessChest"] = BreastTraitProfile.Excluded,
        ["PegBreasts"] = BreastTraitProfile.Excluded,
        ["UdderBreasts"] = new BreastTraitProfile(
            clogGainMult: 0.55f,
            gatherSpeedMult: 1.2f),
        ["HydraulicBreasts"] = BreastTraitProfile.Excluded,
        ["BionicBreasts"] = new BreastTraitProfile(
            immuneToMastitis: true,
            allowEngorgedHediff: false,
            autoStopWithoutOverflow: true,
            clogGainMult: 0.4f,
            minQualityFloor: 0.65f,
            maxQualityCap: 0.85f),
        ["ArchotechBreasts"] = new BreastTraitProfile(
            immuneToMastitis: true,
            immuneToClog: true,
            allowEngorgedHediff: false,
            autoStopWithoutOverflow: true,
            reabsorbEfficiencyOverride: 1f,
            minQualityFloor: 1f,
            maxQualityCap: 1f),
        ["SlimeBreasts"] = new BreastTraitProfile(
            immuneToClog: true,
            stretchCapFactor: 1.5f),
        ["DemonBreasts"] = new BreastTraitProfile(
            lustCatalystMult: 1.6f),
        ["MechBreasts"] = BreastTraitProfile.Excluded,
        ["ResinBreasts"] = new BreastTraitProfile(
            stretchCapFactor: 1.35f,
            clogGainMult: 0.75f),
    };

    static readonly Dictionary<HediffDef, BreastTraitProfile> ByDef = new();
    static readonly Dictionary<string, BreastTraitProfile> ByName = new(StringComparer.Ordinal);

    /// <summary>严格继承 RJW 原版产奶资格判定。</summary>
    public static bool CanRjwBreastLactate(Hediff breastHediff)
    {
        if (breastHediff?.def is not HediffDef_SexPart sexDef) return false;
        if (sexDef.genitalFamily != GenitalFamily.Breasts && sexDef.genitalFamily != GenitalFamily.Udders) return false;
        if (sexDef.genitalTags == null || !sexDef.genitalTags.Contains(GenitalTag.CanLactate)) return false;
        if (sexDef.fluidMultiplier <= 0f) return false;
        SexFluidDef fluid = (breastHediff is ISexPartHediff isp ? isp.GetPartComp()?.Fluid : null) ?? sexDef.fluid;
        return fluid != null;
    }

    public static BreastTraitProfile Get(HediffDef def)
    {
        if (def == null) return BreastTraitProfile.Natural;
        if (ByDef.TryGetValue(def, out var cached)) return cached;
        BreastTraitProfile profile = GetByDefName(def.defName);
        if (def is HediffDef_SexPart sexDef)
            profile = ApplyNativeRjwProperties(profile, sexDef);
        // OPT-07：扩展按字段可空覆盖内建/关键字结果（未写字段继承）。
        var ext = def.GetModExtension<MilkCumBreastTraitExtension>();
        if (ext != null)
            profile = ext.ApplyTo(profile);
        ByDef[def] = profile;
        return profile;
    }

    static BreastTraitProfile ApplyNativeRjwProperties(BreastTraitProfile profile, HediffDef_SexPart sexDef)
    {
        if (sexDef.addedPartProps is { solid: true })
        {
            if (!sexDef.addedPartProps.betterThanNatural)
                return BreastTraitProfile.Excluded;

            if (!profile.ExcludeFromMilkPool
                && !profile.ImmuneToMastitis
                && profile.AllowEngorgedHediff
                && !profile.AutoStopWithoutOverflow)
            {
                profile = new BreastTraitProfile(
                    excludeFromMilkPool: false,
                    immuneToMastitis: true,
                    immuneToClog: profile.ImmuneToClog,
                    allowEngorgedHediff: false,
                    autoStopWithoutOverflow: true,
                    stretchCapFactor: profile.StretchCapFactor,
                    clogGainMult: profile.ClogGainMult,
                    gatherSpeedMult: profile.GatherSpeedMult,
                    overflowSensitivity: profile.OverflowSensitivity,
                    reabsorbEfficiencyOverride: profile.ReabsorbEfficiencyOverride,
                    minQualityFloor: profile.MinQualityFloor,
                    maxQualityCap: profile.MaxQualityCap,
                    lustCatalystMult: profile.LustCatalystMult,
                    mastitisRiskMult: profile.MastitisRiskMult);
            }
        }

        if (profile.ExcludeFromMilkPool || sexDef.partTags == null || sexDef.partTags.Count == 0)
            return profile;

        bool resizable = false;
        bool stdImmune = false;
        for (int i = 0; i < sexDef.partTags.Count; i++)
        {
            string tag = sexDef.partTags[i];
            if (string.Equals(tag, "Resizable", StringComparison.OrdinalIgnoreCase))
                resizable = true;
            else if (string.Equals(tag, "STDImmune", StringComparison.OrdinalIgnoreCase))
                stdImmune = true;
        }
        if (!resizable && !stdImmune)
            return profile;

        return new BreastTraitProfile(
            excludeFromMilkPool: false,
            immuneToMastitis: profile.ImmuneToMastitis,
            immuneToClog: profile.ImmuneToClog,
            allowEngorgedHediff: profile.AllowEngorgedHediff,
            autoStopWithoutOverflow: profile.AutoStopWithoutOverflow,
            stretchCapFactor: resizable ? Mathf.Max(profile.StretchCapFactor, 1.5f) : profile.StretchCapFactor,
            clogGainMult: resizable ? Mathf.Min(profile.ClogGainMult, 0.75f) : profile.ClogGainMult,
            gatherSpeedMult: profile.GatherSpeedMult,
            overflowSensitivity: profile.OverflowSensitivity,
            reabsorbEfficiencyOverride: profile.ReabsorbEfficiencyOverride,
            minQualityFloor: profile.MinQualityFloor,
            maxQualityCap: profile.MaxQualityCap,
            lustCatalystMult: profile.LustCatalystMult,
            mastitisRiskMult: stdImmune
                ? Mathf.Min(profile.MastitisRiskMult, BreastVolumeMath.StdImmuneMastitisRiskMult)
                : profile.MastitisRiskMult);
    }

    public static BreastTraitProfile Get(Hediff hediff) => Get(hediff?.def);

    public static BreastTraitProfile GetByDefName(string defName)
    {
        if (string.IsNullOrEmpty(defName)) return BreastTraitProfile.Natural;
        if (ByName.TryGetValue(defName, out var cached)) return cached;
        BreastTraitProfile profile = Exact.TryGetValue(defName, out var exact) ? exact : ResolveByKeyword(defName);
        ByName[defName] = profile;
        return profile;
    }

    static BreastTraitProfile ResolveByKeyword(string defName)
    {
        // 第三方变体：含关键字即命中（先排除，再特殊材质）
        if (BreastTraitKeywordMath.Matches(defName, "Featureless") || BreastTraitKeywordMath.Matches(defName, "PegBreast"))
            return BreastTraitProfile.Excluded;
        if (BreastTraitKeywordMath.Matches(defName, "Archotech"))
            return Exact["ArchotechBreasts"];
        if (BreastTraitKeywordMath.Matches(defName, "Bionic"))
            return Exact["BionicBreasts"];
        if (BreastTraitKeywordMath.Matches(defName, "Hydraulic"))
            return Exact["HydraulicBreasts"];
        if (BreastTraitKeywordMath.Matches(defName, "Udder") || BreastTraitKeywordMath.Matches(defName, "CowBreast"))
            return Exact["UdderBreasts"];
        if (BreastTraitKeywordMath.Matches(defName, "Slime"))
            return Exact["SlimeBreasts"];
        if (BreastTraitKeywordMath.Matches(defName, "Demon"))
            return Exact["DemonBreasts"];
        if (BreastTraitKeywordMath.Matches(defName, "MechBreast")
            || BreastTraitKeywordMath.Matches(defName, "MechanoidBreast")
            || BreastTraitKeywordMath.Matches(defName, "MechanicalBreast"))
            return Exact["MechBreasts"];
        if (BreastTraitKeywordMath.Matches(defName, "ResinBreast")
            || BreastTraitKeywordMath.Matches(defName, "ResinousBreast"))
            return Exact["ResinBreasts"];
        return BreastTraitProfile.Natural;
    }

    /// <summary>允许胀痛的容量占比达到一半时才挂全身胀满。</summary>
    public static bool AggregateAllowEngorgedHediff(IReadOnlyList<BreastPoolEntry> entries)
    {
        if (entries == null || entries.Count == 0) return true;
        var allow = new BreastTraitAggregateMath.WeightedAcc();
        var total = new BreastTraitAggregateMath.WeightedAcc();
        for (int i = 0; i < entries.Count; i++)
        {
            float w = Mathf.Max(0f, entries[i].Capacity);
            total.Add(w, 1f);
            allow.Add(w, entries[i].AllowEngorgedHediff ? 1f : 0f);
        }
        if (total.SumW <= 1e-5f) return true;
        return allow.Sum / total.SumW >= 0.5f;
    }

    /// <summary>存在至少一对非免疫乳腺炎的乳房。</summary>
    public static bool AggregateAnyMastitisSusceptible(IReadOnlyList<BreastPoolEntry> entries)
    {
        if (entries == null || entries.Count == 0) return true;
        for (int i = 0; i < entries.Count; i++)
        {
            if (!entries[i].ImmuneToMastitis) return true;
        }
        return false;
    }

    /// <summary>容量加权堵塞增长倍率；ImmuneToClog 按 0。炎症热路径专用，无委托分配。</summary>
    public static float AggregateClogGainMult(IReadOnlyList<BreastPoolEntry> entries)
    {
        if (entries == null || entries.Count == 0) return 1f;
        var acc = new BreastTraitAggregateMath.WeightedAcc();
        for (int i = 0; i < entries.Count; i++)
            acc.Add(Mathf.Max(0f, entries[i].Capacity), entries[i].EffectiveClogGainMult);
        return acc.Average(1f);
    }

    /// <summary>按侧满度计算堵塞压力：每侧用自身满度平方 × 该侧堵塞倍率，再按容量加权。ImmuneToClog 的侧贡献 0。</summary>
    public static float AggregateClogPressure(IReadOnlyList<BreastPoolEntry> entries, System.Func<string, float> fullnessOf, float adaptMult)
    {
        if (entries == null || entries.Count == 0 || fullnessOf == null) return 0f;
        float adapt = Mathf.Max(0.001f, adaptMult);
        float sumW = 0f, sum = 0f;
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            float w = Mathf.Max(0f, e.Capacity);
            if (w <= 0f) continue;
            float stretchCap = e.Capacity * adapt * Mathf.Max(0.01f, e.StretchCapFactor);
            float p = Mathf.Clamp01(fullnessOf(e.Key) / Mathf.Max(0.001f, stretchCap));
            sumW += w;
            sum += w * p * p * e.EffectiveClogGainMult;
        }
        return sumW > 1e-5f ? sum / sumW : 0f;
    }

    /// <summary>容量加权 GatherSpeedMult。</summary>
    public static float AggregateGatherSpeedMult(IReadOnlyList<BreastPoolEntry> entries)
        => CapacityWeightedNoAlloc(entries, e => e.GatherSpeedMult, 1f);

    /// <summary>容量加权 LustCatalystMult。</summary>
    public static float AggregateLustCatalystMult(IReadOnlyList<BreastPoolEntry> entries)
        => CapacityWeightedNoAlloc(entries, e => e.LustCatalystMult, 1f);

    /// <summary>容量加权回吸收覆盖；无覆盖项的一侧按 fallback 计入。全 &lt;0 返回 -1（读设置）。</summary>
    public static float AggregateReabsorbEfficiencyOverride(IReadOnlyList<BreastPoolEntry> entries, float fallback)
    {
        if (entries == null || entries.Count == 0) return -1f;
        var acc = new BreastTraitAggregateMath.WeightedAcc();
        bool any = false;
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            float w = Mathf.Max(0f, e.Capacity);
            float v = e.ReabsorbEfficiencyOverride;
            if (v >= 0f) any = true;
            else v = fallback;
            acc.Add(w, v);
        }
        return any && acc.SumW > 1e-5f ? acc.Average(-1f) : -1f;
    }

    public static float AggregateMinQualityFloor(IReadOnlyList<BreastPoolEntry> entries)
        => CapacityWeightedNoAlloc(entries, e => e.MinQualityFloor, 0f);

    public static float AggregateMaxQualityCap(IReadOnlyList<BreastPoolEntry> entries)
        => CapacityWeightedNoAlloc(entries, e => e.MaxQualityCap, 1f);

    /// <summary>容量加权乳腺炎风险倍率（如 STDImmune = 0.70）。</summary>
    public static float AggregateMastitisRiskMult(IReadOnlyList<BreastPoolEntry> entries)
        => CapacityWeightedNoAlloc(entries, e => e.MastitisRiskMult, 1f);

    static float CapacityWeightedNoAlloc(IReadOnlyList<BreastPoolEntry> entries, System.Func<BreastPoolEntry, float> pick, float fallback)
    {
        if (entries == null || entries.Count == 0) return fallback;
        var acc = new BreastTraitAggregateMath.WeightedAcc();
        for (int i = 0; i < entries.Count; i++)
            acc.Add(Mathf.Max(0f, entries[i].Capacity), pick(entries[i]));
        return acc.Average(fallback);
    }

    /// <summary>相对自然胸是否有任何非默认特性（悬停摘要门控）。</summary>
    public static bool HasNonDefaultTraits(BreastTraitProfile p)
    {
        if (p.ExcludeFromMilkPool) return true;
        if (p.ImmuneToMastitis || p.ImmuneToClog) return true;
        if (!p.AllowEngorgedHediff || p.AutoStopWithoutOverflow) return true;
        if (Mathf.Abs(p.StretchCapFactor - PoolModelConstants.StretchCapFactor) >= 0.01f) return true;
        if (Mathf.Abs(p.ClogGainMult - 1f) >= 0.01f) return true;
        if (Mathf.Abs(p.GatherSpeedMult - 1f) >= 0.01f) return true;
        if (Mathf.Abs(p.OverflowSensitivity - 1f) >= 0.01f) return true;
        if (p.ReabsorbEfficiencyOverride >= 0f) return true;
        if (p.MinQualityFloor > 0.01f || p.MaxQualityCap < 0.99f) return true;
        if (Mathf.Abs(p.LustCatalystMult - 1f) >= 0.01f) return true;
        if (p.MastitisRiskMult < 0.99f) return true;
        return false;
    }

    /// <summary>单对胸型短摘要；无非默认特性时返回 null。</summary>
    public static string BuildTraitSummaryLine(BreastTraitProfile p)
    {
        if (!HasNonDefaultTraits(p)) return null;
        var parts = new System.Collections.Generic.List<string>(6);
        if (p.ImmuneToMastitis) parts.Add("MilkCum.BreastTrait.ImmuneMastitis".Translate());
        else if (p.MastitisRiskMult < 0.99f)
            parts.Add("MilkCum.BreastTrait.StdImmune".Translate(p.MastitisRiskMult.ToStringPercent()));
        if (p.ImmuneToClog) parts.Add("MilkCum.BreastTrait.ImmuneClog".Translate());
        else if (Mathf.Abs(p.ClogGainMult - 1f) >= 0.01f)
            parts.Add("MilkCum.BreastTrait.ClogMult".Translate(p.ClogGainMult.ToStringPercent()));
        if (!p.AllowEngorgedHediff) parts.Add("MilkCum.BreastTrait.NoEngorged".Translate());
        if (p.AutoStopWithoutOverflow) parts.Add("MilkCum.BreastTrait.AutoStop".Translate());
        if (Mathf.Abs(p.StretchCapFactor - PoolModelConstants.StretchCapFactor) >= 0.01f)
            parts.Add("MilkCum.BreastTrait.Stretch".Translate(p.StretchCapFactor.ToStringPercent()));
        if (Mathf.Abs(p.OverflowSensitivity - 1f) >= 0.01f)
            parts.Add("MilkCum.BreastTrait.OverflowSens".Translate(p.OverflowSensitivity.ToString("F1")));
        if (p.ReabsorbEfficiencyOverride >= 0.99f)
            parts.Add("MilkCum.BreastTrait.ReabsorbFull".Translate());
        if (p.MinQualityFloor > 0.01f || p.MaxQualityCap < 0.99f)
            parts.Add("MilkCum.BreastTrait.QualityRange".Translate(
                p.MinQualityFloor.ToStringPercent(), p.MaxQualityCap.ToStringPercent()));
        if (Mathf.Abs(p.GatherSpeedMult - 1f) >= 0.01f)
            parts.Add("MilkCum.BreastTrait.GatherSpeed".Translate(p.GatherSpeedMult.ToStringPercent()));
        if (Mathf.Abs(p.LustCatalystMult - 1f) >= 0.01f)
            parts.Add("MilkCum.BreastTrait.LustCatalyst".Translate(p.LustCatalystMult.ToStringPercent()));
        if (parts.Count == 0) return null;
        return "MilkCum.BreastTraitSummary".Translate(string.Join(" · ", parts));
    }

    /// <summary>从池条目快照重建摘要（悬停用）。</summary>
    public static string BuildTraitSummaryFromEntry(BreastPoolEntry e)
    {
        var p = new BreastTraitProfile(
            immuneToMastitis: e.ImmuneToMastitis,
            immuneToClog: e.ImmuneToClog,
            allowEngorgedHediff: e.AllowEngorgedHediff,
            autoStopWithoutOverflow: e.AutoStopWithoutOverflow,
            stretchCapFactor: e.StretchCapFactor,
            clogGainMult: e.ClogGainMult,
            gatherSpeedMult: e.GatherSpeedMult,
            overflowSensitivity: e.OverflowSensitivity,
            reabsorbEfficiencyOverride: e.ReabsorbEfficiencyOverride,
            minQualityFloor: e.MinQualityFloor,
            maxQualityCap: e.MaxQualityCap,
            lustCatalystMult: e.LustCatalystMult,
            mastitisRiskMult: e.MastitisRiskMult);
        return BuildTraitSummaryLine(p);
    }
}
