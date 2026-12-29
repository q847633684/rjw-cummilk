using System;
using System.Collections.Generic;
using System.Linq;
using BodyFluid.Core;
using BodyFluid.RJW;
using RimWorld;
using rjw;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>健康页乳房悬停：对总览 / 单侧明细 / DevMode 乘数。</summary>
public static class BreastPoolTooltipHelper
{
    private const string Tab = "  ";
    private const float ModEps = 0.02f;
    /// <summary>悬停复用，避免同一次提示多次新建池条目列表。</summary>
    static readonly List<BreastPoolEntry> TooltipPoolScratch = new();
    // OPT-01：按 (Pawn, 键, tick) 快照缓存，悬停帧内复用（侧/对两条独立缓存）。
    static Pawn _sideCachePawn;
    static string _sideCacheKey;
    static int _sideCacheTick = -1;
    static string _sideCacheResult;
    static Pawn _pairCachePawn;
    static string _pairCacheKey;
    static int _pairCacheTick = -1;
    static string _pairCacheResult;

    public static void ClearTransientCaches()
    {
        _sideCachePawn = null;
        _sideCacheKey = null;
        _sideCacheTick = -1;
        _sideCacheResult = null;
        _pairCachePawn = null;
        _pairCacheKey = null;
        _pairCacheTick = -1;
        _pairCacheResult = null;
        TooltipPoolScratch.Clear();
    }

    /// <summary>侧状态 Hediff 悬停：仅本侧奶量/流速/修正（不含对侧与对总览）。</summary>
    public static string BuildBreastSideTip(Pawn pawn, Hediff_BodyFluidBreastSide side)
    {
        int now = Find.TickManager != null ? Find.TickManager.TicksGame : -1;
        string key = side?.sideKey;
        if (pawn == _sideCachePawn && key == _sideCacheKey && now == _sideCacheTick)
            return _sideCacheResult;
        _sideCachePawn = pawn;
        _sideCacheKey = key;
        _sideCacheTick = now;
        _sideCacheResult = BuildBreastSideTipInner(pawn, side);
        return _sideCacheResult;
    }

    static string BuildBreastSideTipInner(Pawn pawn, Hediff_BodyFluidBreastSide side)
    {
        if (pawn == null || side == null || string.IsNullOrEmpty(side.sideKey)) return null;
        if (!pawn.IsLactating()) return "BodyFluid.BreastSideTipNotLactating".Translate();
        string poolKey = BreastPoolExtensions.GetPoolKeyFromSideKey(side.sideKey);
        if (string.IsNullOrEmpty(poolKey)) return null;
        var entries = pawn.GetPoolEntriesForPoolKey(poolKey);
        if (entries == null || entries.Count == 0) return null;

        var target = entries.FirstOrDefault(e => e.key == side.sideKey);
        if (string.IsNullOrEmpty(target.key))
            return null;

        var comp = pawn.LactatingHediffComp();
        if (comp == null) return null;

        float full = target.capacity >= 0.001f ? target.fullness : 0f;
        float cap = Mathf.Max(0.001f, target.capacity);
        pawn.GetBreastPoolEntries(TooltipPoolScratch);
        float stretchFactor = ResolveStretchCapFactor(TooltipPoolScratch, target.key);
        float stretchCap = cap * stretchFactor;
        string percent = (full / cap).ToStringPercent();

        var breakdown = comp.GetFlowPerDayBreakdown();
        ResolveSideFlow(breakdown, side.sideKey, out float flow, out float mult);
        bool sideIsLeft = side.sideKey.EndsWith("_L");

        float letdown = comp.GetLetdownReflexFlowMultiplier(side.sideKey);
        float pressure = Comp_BodyFluidMilkable.SidePressureFactor(SideAutoStops(TooltipPoolScratch, side.sideKey), full, stretchCap);
        float conditions = pawn.GetConditionsForSide(side.sideKey);

        var sb = new System.Text.StringBuilder();
        sb.AppendLine("BodyFluid.PoolBreastCompactMilk".Translate(
            BreastVolumeMath.PoolUnitsToMl(full).ToString("0"),
            BreastVolumeMath.PoolUnitsToMl(cap).ToString("0"),
            percent,
            BreastVolumeMath.PoolUnitsToMl(stretchCap).ToString("0")));
        sb.AppendLine("BodyFluid.PoolBreastCompactFlow".Translate(
            BreastVolumeMath.PoolUnitsToMl(flow).ToString("0")));
        AppendPhysicalTipLines(sb, pawn, poolKey, BreastVolumeMath.PoolUnitsToMl(full));
        float weaning = MilkWeaningRatio(pawn, side.sideKey);
        string note = BuildSideModNote(letdown, pressure, conditions, weaning);
        if (!string.IsNullOrEmpty(note))
            sb.AppendLine("BodyFluid.PoolEfficiencyFactorsBracket".Translate(note));

        var milk = pawn.Comp_BodyFluidMilkable();
        if (milk?.MastitisInflamedSides != null && milk.MastitisInflamedSides.Contains(side.sideKey))
            sb.AppendLine("BodyFluid.BreastSideTipMastitisHere".Translate());

        for (int i = 0; i < TooltipPoolScratch.Count; i++)
        {
            if (TooltipPoolScratch[i].Key != side.sideKey) continue;
            string traitLine = BodyFluid.RJW.RJWBreastTypeProfile.BuildTraitSummaryFromEntry(TooltipPoolScratch[i]);
            if (!string.IsNullOrEmpty(traitLine))
                sb.AppendLine(traitLine);
            break;
        }

        if (Prefs.DevMode)
        {
            var factorLines = HediffComp_BodyFluidLactating.BuildBreastEfficiencyFactorLinesForDevMode(
                breakdown, mult, sideIsLeft, letdown, pressure, conditions);
            sb.AppendLine("BodyFluid.PoolBreastDevModeOnly".Translate());
            foreach (string line in factorLines)
                sb.Append(Tab).AppendLine(line);
        }

        return sb.ToString().TrimEnd();
    }

    /// <summary>构建一对乳房的 tooltip 块；非空 sectionLabel 时作为首行标题输出（多对乳房区分奶种/归属）。</summary>
    public static string BuildBreastPairBlock(string sectionLabel, List<(string key, float fullness, float capacity, bool isLeft)> entries, string poolKey, Pawn pawn)
    {
        int now = Find.TickManager != null ? Find.TickManager.TicksGame : -1;
        if (pawn == _pairCachePawn && poolKey == _pairCacheKey && now == _pairCacheTick)
            return _pairCacheResult;
        _pairCachePawn = pawn;
        _pairCacheKey = poolKey;
        _pairCacheTick = now;
        _pairCacheResult = BuildBreastPairBlockInner(sectionLabel, entries, poolKey, pawn);
        return _pairCacheResult;
    }

    static string BuildBreastPairBlockInner(string sectionLabel, List<(string key, float fullness, float capacity, bool isLeft)> entries, string poolKey, Pawn pawn)
    {
        if ((entries?.Count ?? 0) == 0 || string.IsNullOrEmpty(poolKey) || pawn == null) return "";
        var comp = pawn.LactatingHediffComp();
        if (comp == null) return "";
        var left = entries.FirstOrDefault(e => e.isLeft);
        var right = entries.FirstOrDefault(e => !e.isLeft);
        float leftFull = left.capacity >= 0.001f ? left.fullness : 0f;
        // entries.capacity 已是适应后基础容量（AggregatePoolPair）
        float leftCap = Mathf.Max(0.001f, left.capacity);
        float rightFull = right.capacity >= 0.001f ? right.fullness : 0f;
        float rightCap = Mathf.Max(0.001f, right.capacity);
        float totalMilk = leftFull + rightFull;
        float totalBaseCap = leftCap + rightCap;

        pawn.GetBreastPoolEntries(TooltipPoolScratch);
        float stretchL = ResolveStretchCapFactor(TooltipPoolScratch, left.key);
        float stretchR = ResolveStretchCapFactor(TooltipPoolScratch, right.key);
        float leftStretch = leftCap * stretchL;
        float rightStretch = rightCap * stretchR;
        float totalStretchCap = leftStretch + rightStretch;

        var breakdown = comp.GetFlowPerDayBreakdown();
        string keyL = !string.IsNullOrEmpty(left.key) ? left.key : poolKey + "_L";
        string keyR = !string.IsNullOrEmpty(right.key) ? right.key : poolKey + "_R";
        ResolveSideFlow(breakdown, keyL, out float flowL, out float multL);
        ResolveSideFlow(breakdown, keyR, out float flowR, out float multR);
        float flowPair = flowL + flowR;

        float letdownL = comp.GetLetdownReflexFlowMultiplier(keyL);
        float letdownR = comp.GetLetdownReflexFlowMultiplier(keyR);
        float pressureL = Comp_BodyFluidMilkable.SidePressureFactor(SideAutoStops(TooltipPoolScratch, keyL), leftFull, leftStretch);
        float pressureR = Comp_BodyFluidMilkable.SidePressureFactor(SideAutoStops(TooltipPoolScratch, keyR), rightFull, rightStretch);
        float conditionsL = pawn.GetConditionsForSide(keyL);
        float conditionsR = pawn.GetConditionsForSide(keyR);
        string leftPercent = leftCap >= 0.001f ? (leftFull / leftCap).ToStringPercent() : "0%";
        string rightPercent = rightCap >= 0.001f ? (rightFull / rightCap).ToStringPercent() : "0%";
        string totalPercent = totalBaseCap >= 0.001f ? (totalMilk / totalBaseCap).ToStringPercent() : "0%";

        var sb = new System.Text.StringBuilder();
        if (!string.IsNullOrEmpty(sectionLabel))
            sb.AppendLine(sectionLabel);
        sb.AppendLine("BodyFluid.PoolBreastCompactMilk".Translate(
            BreastVolumeMath.PoolUnitsToMl(totalMilk).ToString("0"),
            BreastVolumeMath.PoolUnitsToMl(totalBaseCap).ToString("0"),
            totalPercent,
            BreastVolumeMath.PoolUnitsToMl(totalStretchCap).ToString("0")));
        sb.AppendLine("BodyFluid.PoolBreastCompactFlow".Translate(
            BreastVolumeMath.PoolUnitsToMl(flowPair).ToString("0")));
        AppendPhysicalTipLines(sb, pawn, poolKey, BreastVolumeMath.PoolUnitsToMl(totalMilk) * 0.5f);
        sb.AppendLine(Tab + BuildSideLine(
            "BodyFluid.PoolLeftBreast".Translate(),
            leftFull, leftCap, leftPercent, flowL,
            letdownL, pressureL, conditionsL, MilkWeaningRatio(pawn, keyL)));
        sb.AppendLine(Tab + BuildSideLine(
            "BodyFluid.PoolRightBreast".Translate(),
            rightFull, rightCap, rightPercent, flowR,
            letdownR, pressureR, conditionsR, MilkWeaningRatio(pawn, keyR)));

        BreastPoolEntry traitEntry = default;
        bool foundTrait = false;
        for (int i = 0; i < TooltipPoolScratch.Count; i++)
        {
            var e = TooltipPoolScratch[i];
            if ((!string.IsNullOrEmpty(left.key) && e.Key == left.key)
                || (!string.IsNullOrEmpty(right.key) && e.Key == right.key))
            {
                traitEntry = e;
                foundTrait = true;
                break;
            }
        }
        if (foundTrait)
        {
            string traitLine = BodyFluid.RJW.RJWBreastTypeProfile.BuildTraitSummaryFromEntry(traitEntry);
            if (!string.IsNullOrEmpty(traitLine))
                sb.AppendLine(traitLine);
        }

        if (Prefs.DevMode)
        {
            var factorLinesL = HediffComp_BodyFluidLactating.BuildBreastEfficiencyFactorLinesForDevMode(breakdown, multL, true, letdownL, pressureL, conditionsL);
            var factorLinesR = HediffComp_BodyFluidLactating.BuildBreastEfficiencyFactorLinesForDevMode(breakdown, multR, false, letdownR, pressureR, conditionsR);
            sb.AppendLine("BodyFluid.PoolBreastDevModeOnly".Translate());
            sb.AppendLine("BodyFluid.PoolBreastSideLabel".Translate("BodyFluid.PoolLeftBreast".Translate(), "BodyFluid.PoolBreastLabelSuffix".Translate()));
            foreach (string line in factorLinesL)
                sb.Append(Tab).AppendLine(line);
            sb.AppendLine("BodyFluid.PoolBreastSideLabel".Translate("BodyFluid.PoolRightBreast".Translate(), "BodyFluid.PoolBreastLabelSuffix".Translate()));
            foreach (string line in factorLinesR)
                sb.Append(Tab).AppendLine(line);
        }

        return sb.ToString().TrimEnd();
    }

    static bool SideAutoStops(List<BreastPoolEntry> poolEntries, string entryKey)
    {
        if (poolEntries == null || string.IsNullOrEmpty(entryKey)) return false;
        for (int i = 0; i < poolEntries.Count; i++)
        {
            if (poolEntries[i].Key == entryKey) return poolEntries[i].AutoStopWithoutOverflow;
        }
        return false;
    }

    private static float ResolveStretchCapFactor(List<BreastPoolEntry> poolEntries, string entryKey)
    {
        float stretch = PoolModelConstants.StretchCapFactor;
        if (poolEntries == null || string.IsNullOrEmpty(entryKey)) return stretch;
        for (int i = 0; i < poolEntries.Count; i++)
        {
            var e = poolEntries[i];
            if (e.Key == entryKey) return e.StretchCapFactor;
        }
        return stretch;
    }

    private static void ResolveSideFlow(HediffComp_BodyFluidLactating.FlowBreakdown b, string sideKey, out float flow, out float mult)
    {
        flow = mult = 0f;
        if (string.IsNullOrEmpty(sideKey) || b.SideWeights == null || b.SideWeights.Count == 0 || b.TotalFlow <= 0f) return;
        float sumW = 0f, wSide = 0f;
        for (int i = 0; i < b.SideWeights.Count; i++)
        {
            var sw = b.SideWeights[i];
            sumW += sw.weight;
            if (sw.key == sideKey) { wSide = sw.weight; mult = sw.flowMult; }
        }
        if (sumW < 1E-5f) return;
        flow = b.TotalFlow * wSide / sumW;
    }

    static float MilkWeaningRatio(Pawn pawn, string sideKey)
    {
        var milk = pawn?.Comp_BodyFluidMilkable();
        return milk == null ? 1f : milk.GetSideWeaningFlowRatio(sideKey);
    }

    private static string BuildSideLine(TaggedString sideLabel, float full, float cap, string percent, float flow,
        float letdown, float pressure, float conditions, float weaning)
    {
        string line = "BodyFluid.PoolBreastCompactSide".Translate(
            sideLabel,
            BreastVolumeMath.PoolUnitsToMl(full).ToString("0"),
            BreastVolumeMath.PoolUnitsToMl(cap).ToString("0"),
            percent,
            BreastVolumeMath.PoolUnitsToMl(flow).ToString("0"));
        string note = BuildSideModNote(letdown, pressure, conditions, weaning);
        if (!string.IsNullOrEmpty(note))
            line += "BodyFluid.PoolEfficiencyFactorsBracket".Translate(note);
        return line;
    }

    static void AppendPhysicalTipLines(System.Text.StringBuilder sb, Pawn pawn, string poolKey, float avgSideMilkMl)
    {
        if (sb == null || pawn == null || string.IsNullOrEmpty(poolKey)) return;
        if (BreastPoolExtensions.AreBreastsHiddenByRjwPrivacy(pawn))
        {
            sb.AppendLine("BodyFluid.UiBreastPrivacyHidden".Translate());
            return;
        }
        Hediff breast = pawn.FindBreastHediffBySideKey(poolKey + "_L");
        if (breast == null) return;
        var list = pawn.GetBreastsCached();
        int idx = -1;
        if (list != null)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] == breast) { idx = i; break; }
            }
        }
        if (!BreastPoolExtensions.TryGetSingleBreastCurrentMetrics(pawn, breast, idx, avgSideMilkMl, out _, out float restG, out float curG, out var restBs, out var curBs))
            return;
        string rCup = restBs.ToString();
        string cCup = curBs.ToString();
        string cupText = rCup == cCup
            ? "BodyFluid.UiBreastCupSingle".Translate(rCup)
            : "BodyFluid.UiBreastCupRange".Translate(rCup, cCup);
        string rWt = FormatWeight(restG * 2f);
        string cWt = FormatWeight(curG * 2f);
        string wtText = Mathf.Abs(curG - restG) < 5f
            ? "BodyFluid.UiBreastWeightSingle".Translate(rWt)
            : "BodyFluid.UiBreastWeightRange".Translate(rWt, cWt);
        sb.AppendLine($"{cupText} · {wtText}");

        if (breast is rjw.ISexPartHediff isp && isp.GetPartComp() is { } sc && sc.isTransplant)
        {
            string raceLab = !string.IsNullOrEmpty(sc.originalOwnerRace)
                ? (DefDatabase<ThingDef>.GetNamedSilentFail(sc.originalOwnerRace)?.LabelCap.ToString() ?? sc.originalOwnerRace)
                : "BodyFluid.FluidAccessUnknownKeyholder".Translate().ToString();
            string origin = !string.IsNullOrEmpty(sc.previousOwner)
                ? "BodyFluid.UiBreastTransplantFrom".Translate(raceLab, sc.previousOwner)
                : "BodyFluid.UiBreastTransplantRaceOnly".Translate(raceLab);
            float prog = BreastVolumeMath.ComputeTransplantProgress01(true, breast.ageTicks);
            if (prog < 0.999f)
                origin += " " + "BodyFluid.UiBreastTransplantAdapting".Translate(prog.ToStringPercent());
            sb.AppendLine(origin);
        }
    }

    static string FormatWeight(float grams)
        => grams >= 1000f ? $"{grams / 1000f:F2} kg" : $"{grams:0} g";

    /// <summary>侧向非 1.0 短注：喷乳 / 压迫 / 状态 / 断奶（|x-1|≥0.02）。</summary>
    private static string BuildSideModNote(float letdown, float pressure, float conditions, float weaning)
    {
        var parts = new List<string>();
        void AddIf(string key, float v)
        {
            if (Mathf.Abs(v - 1f) < ModEps) return;
            parts.Add("BodyFluid.TipModItem".Translate(key.Translate(), FormatFactor(v)));
        }
        AddIf("BodyFluid.TipModLetdown", letdown);
        AddIf("BodyFluid.TipModPressure", pressure);
        AddIf("BodyFluid.TipModConditions", conditions);
        AddIf("BodyFluid.TipModWeaning", weaning);
        return parts.Count == 0 ? null : string.Join(" · ", parts);
    }

    private static string FormatFactor(float v)
    {
        if (float.IsNaN(v) || float.IsInfinity(v)) return "0";
        if (Mathf.Approximately(v, Mathf.Floor(v))) return ((int)v).ToString();
        return v <= 10f ? v.ToString("F2").TrimEnd('0').TrimEnd('.') : v.ToString("F1");
    }
}
