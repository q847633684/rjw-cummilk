using System;
using System.Collections.Generic;
using MilkCum.Core;
using MilkCum.Core.Settings;
using MilkCum.Integration;
using MilkCum.Fluids.Lactation.Comps;
using MilkCum.Fluids.Lactation.Helpers;
using RimWorld;
using rjw;
using UnityEngine;
using Verse;

namespace MilkCum.RJW;

/// <summary>
/// 额外 RJW 生态耦合：妊娠严重度、月经类 Hediff 启发式、Biotech/基因 defName、乳房部位健康、可选催乳类 Hediff 白名单、高池心情。
/// 进水乘数在 <see cref="MilkCum.Fluids.Lactation.Helpers.MilkPoolInflowSimulator.ApplyPawnWideInflowMultipliers"/> 中应用；心情在奶 Comp 的 Tick 中间隔触发。
/// </summary>
public static class RjwExtendedCouplings
{
    private static readonly Dictionary<int, int> LastHighPoolThoughtTick = new();

    private struct InflowSnapshot
    {
        public RjwAdditionalInflowFactors Factors;
        public float Clamped;
        public int Tick;
    }

    private static readonly Dictionary<int, InflowSnapshot> LastInflowSnapshotByPawnId = new();

    /// <summary>Dev/UI：当前设置下各子乘数与「总闸开启时」的 clamp 结果；不写入 fallback 日志。</summary>
    public static void GetAdditionalInflowDebugSnapshot(Pawn pawn, out RjwAdditionalInflowFactors factors, out float clampedIfMasterOn, out bool rjwActive, out bool masterEnabled)
    {
        rjwActive = ModIntegrationGates.RjwModActive;
        masterEnabled = MilkCumSettings.rjwCouplingInflowMasterEnabled;
        if (pawn == null || !rjwActive)
        {
            factors = new RjwAdditionalInflowFactors(1f, 1f, 1f, 1f, 1f);
            clampedIfMasterOn = 1f;
            return;
        }

        factors = ComputeAdditionalInflowFactors(pawn, logFallbackHeuristicHits: false);
        clampedIfMasterOn = Mathf.Clamp(factors.Product, 0.2f, 2.5f);
    }

    /// <summary>最近一次在进水子步中为本小人计算的 RJW 扩展乘数（无记录时 tick 为 -1）。</summary>
    public static bool TryGetLastInflowSnapshotFromTick(Pawn pawn, out RjwAdditionalInflowFactors factors, out float clamped, out int recordedTick)
    {
        factors = new RjwAdditionalInflowFactors(1f, 1f, 1f, 1f, 1f);
        clamped = 1f;
        recordedTick = -1;
        if (pawn == null) return false;
        if (!LastInflowSnapshotByPawnId.TryGetValue(pawn.thingIDNumber, out var snap)) return false;
        factors = snap.Factors;
        clamped = snap.Clamped;
        recordedTick = snap.Tick;
        return true;
    }

    /// <summary>泌乳进水在昼夜/代谢等之后的额外乘数（1 = 不变）。</summary>
    public static float GetAdditionalLactationInflowMultiplier(Pawn pawn)
    {
        if (!ModIntegrationGates.RjwModActive || pawn == null || !MilkCumSettings.rjwCouplingInflowMasterEnabled)
            return 1f;

        var factors = ComputeAdditionalInflowFactors(pawn, logFallbackHeuristicHits: true);
        float clamped = Mathf.Clamp(factors.Product, 0.2f, 2.5f);
        RjwCouplingFallbackLog.InflowMultiplierBreakdown(pawn, in factors, clamped);
        int tick = Find.TickManager?.TicksGame ?? 0;
        LastInflowSnapshotByPawnId[pawn.thingIDNumber] = new InflowSnapshot { Factors = factors, Clamped = clamped, Tick = tick };
        return clamped;
    }

    private static RjwAdditionalInflowFactors ComputeAdditionalInflowFactors(Pawn pawn, bool logFallbackHeuristicHits)
    {
        float preg = MilkCumSettings.rjwCouplingPregnancyInflowEnabled ? GetPregnancyInflowFactor(pawn) : 1f;
        float men = MilkCumSettings.rjwCouplingMenstruationInflowEnabled
            ? GetMenstruationHeuristicInflowFactor(pawn, logFallbackHeuristicHits)
            : 1f;
        float gene = MilkCumSettings.rjwCouplingGeneMilkInflowEnabled
            ? GetGeneKeywordInflowFactor(pawn, logFallbackHeuristicHits)
            : 1f;
        float breast = MilkCumSettings.rjwCouplingBreastDamageInflowEnabled ? GetBreastPartHealthInflowFactor(pawn) : 1f;
        float hediff = MilkCumSettings.rjwCouplingHediffFlowBoostEnabled ? GetListedHediffBoostFactor(pawn) : 1f;
        return new RjwAdditionalInflowFactors(preg, men, gene, breast, hediff);
    }

    /// <summary>RJW 分娩后触发与房事突发同机制的进水子步窗口（设置项）。</summary>
    public static void TryPostBirthInflowBurst(Pawn mother)
    {
        if (!ModIntegrationGates.RjwModActive || mother == null || !MilkCumSettings.rjwPostBirthInflowBurstEnabled)
            return;
        mother.CompEquallyMilkable()?.TriggerInflowEventBurst();
    }

    /// <summary>极高池满度时偶尔施加 <see cref="MilkCumDefOf.EM_MilkPoolFull"/>（若 Def 存在），避免每 tick 刷记忆。</summary>
    public static void ApplyHighPoolThoughtIfNeeded(Pawn pawn, CompEquallyMilkable comp)
    {
        if (!ModIntegrationGates.RjwModActive || pawn == null || comp == null
            || !MilkCumSettings.rjwCouplingHighPoolThoughtEnabled
            || MilkCumDefOf.EM_MilkPoolFull == null)
            return;

        float denom = Mathf.Max(0.01f, comp.GetPoolStretchCapacityTotal());
        float ratio = comp.Fullness / denom;
        if (ratio < MilkCumSettings.rjwCouplingHighPoolThoughtThreshold)
            return;

        int now = Find.TickManager.TicksGame;
        int id = pawn.thingIDNumber;
        int interval = Mathf.Max(500, MilkCumSettings.rjwCouplingHighPoolThoughtMinIntervalTicks);
        if (LastHighPoolThoughtTick.TryGetValue(id, out int last) && now - last < interval)
            return;

        LastHighPoolThoughtTick[id] = now;
        pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(MilkCumDefOf.EM_MilkPoolFull);
    }

    private static float GetPregnancyInflowFactor(Pawn pawn)
    {
        float extent = Mathf.Clamp(MilkCumSettings.rjwCouplingPregnancyInflowExtent, 0f, 0.35f);
        if (extent <= 0f) return 1f;

        var set = pawn.health?.hediffSet;
        if (set == null) return 1f;

        // 取「进展最深」的一条妊娠算严重度，避免多条时重复乘算；早期 sev 低则因子低于 1，晚期高则高于 1（游戏抽象，非临床产程曲线）。
        float maxSev = -1f;
        for (int i = 0; i < set.hediffs.Count; i++)
        {
            if (set.hediffs[i] is not Hediff_BasePregnancy bp) continue;
            float sev = Mathf.Clamp01(bp.Severity);
            if (sev > maxSev) maxSev = sev;
        }

        if (maxSev < 0f) return 1f;
        return Mathf.Lerp(1f - extent, 1f + extent, maxSev);
    }

    private static float GetMenstruationHeuristicInflowFactor(Pawn pawn, bool logFallbackHeuristicHits)
    {
        if (!ModIntegrationGates.RjwMenstruationPackActive) return 1f;

        float extent = Mathf.Clamp(MilkCumSettings.rjwCouplingMenstruationInflowExtent, 0f, 0.2f);
        if (extent <= 0f) return 1f;

        var set = pawn.health?.hediffSet;
        if (set == null) return 1f;

        if (RjwCouplingInflowHeuristics.TryMenstruationFactorFromComp(set, extent, out float f))
            return f;

        if (RjwCouplingInflowHeuristics.TryMenstruationFactorFromLooseCycleHediffs(set, extent, out f, out string matchedDef))
        {
            if (logFallbackHeuristicHits)
                RjwCouplingFallbackLog.MenstruationHeuristic(pawn, matchedDef);
            return f;
        }

        return 1f;
    }

    private static float GetGeneKeywordInflowFactor(Pawn pawn, bool logFallbackHeuristicHits)
    {
        if (pawn.genes == null) return 1f;

        float per = Mathf.Clamp(MilkCumSettings.rjwCouplingGeneMilkPerGenePct, 0f, 0.15f);
        if (per <= 0f) return 1f;

        RjwCouplingInflowHeuristics.CountMilkRelatedActiveGenes(
            pawn, out int milkTypeHits, out int rjwGenesHits, out int fallbackHits);

        // milkType_* 与 rjw-genes 白名单可叠加；仅当两者皆无时才用关键词兜底
        int hits = milkTypeHits + rjwGenesHits;
        if (hits <= 0) hits = fallbackHits;
        if (hits <= 0) return 1f;
        if (logFallbackHeuristicHits && milkTypeHits <= 0 && rjwGenesHits <= 0 && fallbackHits > 0)
            RjwCouplingFallbackLog.GeneKeyword(pawn, fallbackHits);
        return Mathf.Pow(1f + per, Mathf.Min(hits, 5));
    }

    private static float GetBreastPartHealthInflowFactor(Pawn pawn)
    {
        float minMult = Mathf.Clamp(MilkCumSettings.rjwCouplingBreastDamageMinInflowMult, 0.3f, 1f);
        float worst = 1f;
        var hset = pawn.health?.hediffSet;
        if (hset == null) return 1f;

        foreach (var sp in pawn.GetBreasts())
        {
            var h = sp?.AsHediff;
            var part = h?.Part;
            if (part == null) continue;

            float cur = hset.GetPartHealth(part);
            float max = part.def.GetMaxHealth(pawn);
            if (max < 0.01f) continue;

            float ratio = Mathf.Clamp01(cur / max);
            if (ratio >= 0.92f) continue;

            float f = Mathf.Lerp(minMult, 1f, ratio / 0.92f);
            if (f < worst) worst = f;
        }

        return worst;
    }

    private static float GetListedHediffBoostFactor(Pawn pawn)
    {
        string raw = MilkCumSettings.rjwCouplingHediffFlowBoostDefNames;
        if (string.IsNullOrWhiteSpace(raw)) return 1f;

        var parts = raw.Split(new[] { ',', ';', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return 1f;

        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in parts)
        {
            string t = p.Trim();
            if (t.Length > 0) names.Add(t);
        }

        if (names.Count == 0) return 1f;

        float add = Mathf.Clamp(MilkCumSettings.rjwCouplingHediffFlowBoostPerMatch, 0f, 0.5f);
        if (add <= 0f) return 1f;

        var set = pawn.health?.hediffSet;
        if (set == null) return 1f;

        int matches = 0;
        for (int i = 0; i < set.hediffs.Count; i++)
        {
            var dn = set.hediffs[i]?.def?.defName;
            if (dn != null && names.Contains(dn))
                matches++;
        }

        if (matches <= 0) return 1f;
        return 1f + add * Mathf.Min(matches, 3);
    }
}
