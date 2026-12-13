using System.Collections.Generic;
using MilkCum.Milk.Data;
using MilkCum.Milk.Helpers;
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
        ["HydraulicBreasts"] = new BreastTraitProfile(
            immuneToMastitis: true,
            allowEngorgedHediff: false,
            overflowSensitivity: 1.6f,
            maxQualityCap: 0.55f),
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
    };

    public static BreastTraitProfile Get(HediffDef def)
    {
        if (def == null) return BreastTraitProfile.Natural;
        var ext = def.GetModExtension<MilkCumBreastTraitExtension>();
        if (ext != null) return ext.ToProfile();
        return GetByDefName(def.defName);
    }

    public static BreastTraitProfile Get(Hediff hediff) => Get(hediff?.def);

    public static BreastTraitProfile GetByDefName(string defName)
    {
        if (string.IsNullOrEmpty(defName)) return BreastTraitProfile.Natural;
        if (Exact.TryGetValue(defName, out var exact)) return exact;
        return ResolveByKeyword(defName);
    }

    static BreastTraitProfile ResolveByKeyword(string defName)
    {
        // 第三方变体：含关键字即命中（先排除，再特殊材质）
        if (Contains(defName, "Featureless") || Contains(defName, "PegBreast"))
            return BreastTraitProfile.Excluded;
        if (Contains(defName, "Archotech"))
            return Exact["ArchotechBreasts"];
        if (Contains(defName, "Bionic"))
            return Exact["BionicBreasts"];
        if (Contains(defName, "Hydraulic"))
            return Exact["HydraulicBreasts"];
        if (Contains(defName, "Udder") || Contains(defName, "CowBreast"))
            return Exact["UdderBreasts"];
        if (Contains(defName, "Slime"))
            return Exact["SlimeBreasts"];
        if (Contains(defName, "Demon"))
            return Exact["DemonBreasts"];
        return BreastTraitProfile.Natural;
    }

    static bool Contains(string haystack, string needle)
        => haystack.IndexOf(needle, System.StringComparison.OrdinalIgnoreCase) >= 0;

    /// <summary>只要存在至少一对非免疫乳房才允许挂胀痛。</summary>
    public static bool AggregateAllowEngorgedHediff(IReadOnlyList<BreastPoolEntry> entries)
    {
        if (entries == null || entries.Count == 0) return true;
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i].AllowEngorgedHediff) return true;
        }
        return false;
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
        float sumW = 0f, sum = 0f;
        for (int i = 0; i < entries.Count; i++)
        {
            float w = Mathf.Max(0f, entries[i].Capacity);
            if (w <= 0f) continue;
            sumW += w;
            sum += w * entries[i].EffectiveClogGainMult;
        }
        return sumW > 1e-5f ? sum / sumW : 1f;
    }

    /// <summary>容量加权 GatherSpeedMult。</summary>
    public static float AggregateGatherSpeedMult(IReadOnlyList<BreastPoolEntry> entries)
        => CapacityWeightedNoAlloc(entries, e => e.GatherSpeedMult, 1f);

    /// <summary>容量加权 LustCatalystMult。</summary>
    public static float AggregateLustCatalystMult(IReadOnlyList<BreastPoolEntry> entries)
        => CapacityWeightedNoAlloc(entries, e => e.LustCatalystMult, 1f);

    /// <summary>容量加权回吸收覆盖；全 &lt;0 返回 -1（读设置）。</summary>
    public static float AggregateReabsorbEfficiencyOverride(IReadOnlyList<BreastPoolEntry> entries)
    {
        if (entries == null || entries.Count == 0) return -1f;
        float sumW = 0f, sum = 0f;
        bool any = false;
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (e.ReabsorbEfficiencyOverride < 0f) continue;
            float w = Mathf.Max(0f, e.Capacity);
            if (w <= 0f) continue;
            any = true;
            sumW += w;
            sum += w * e.ReabsorbEfficiencyOverride;
        }
        return any && sumW > 1e-5f ? sum / sumW : -1f;
    }

    public static float AggregateMinQualityFloor(IReadOnlyList<BreastPoolEntry> entries)
        => CapacityWeightedNoAlloc(entries, e => e.MinQualityFloor, 0f);

    public static float AggregateMaxQualityCap(IReadOnlyList<BreastPoolEntry> entries)
        => CapacityWeightedNoAlloc(entries, e => e.MaxQualityCap, 1f);

    static float CapacityWeightedNoAlloc(IReadOnlyList<BreastPoolEntry> entries, System.Func<BreastPoolEntry, float> pick, float fallback)
    {
        if (entries == null || entries.Count == 0) return fallback;
        float sumW = 0f, sum = 0f;
        for (int i = 0; i < entries.Count; i++)
        {
            float w = Mathf.Max(0f, entries[i].Capacity);
            if (w <= 0f) continue;
            sumW += w;
            sum += w * pick(entries[i]);
        }
        return sumW > 1e-5f ? sum / sumW : fallback;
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
        return false;
    }

    /// <summary>单对胸型短摘要；无非默认特性时返回 null。</summary>
    public static string BuildTraitSummaryLine(BreastTraitProfile p)
    {
        if (!HasNonDefaultTraits(p)) return null;
        var parts = new System.Collections.Generic.List<string>(6);
        if (p.ImmuneToMastitis) parts.Add("MilkCum.BreastTrait.ImmuneMastitis".Translate());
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
            lustCatalystMult: e.LustCatalystMult);
        return BuildTraitSummaryLine(p);
    }
}
