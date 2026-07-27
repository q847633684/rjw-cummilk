using System.Collections.Generic;
using MilkCum.Core.Settings;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.RJW;

/// <summary>
/// Throttled DevMode logging when RJW 扩展耦合走「启发式兜底」而非显式机制（避免刷屏）。
/// </summary>
internal static class RjwCouplingFallbackLog
{
    private const int ThrottleTicks = GenDate.TicksPerDay;

    private const uint CatMenstruationHeuristic = 1u;
    private const uint CatGeneKeyword = 2u;
    private const uint CatInflowBreakdown = 3u;

    private static readonly Dictionary<ulong, int> LastLoggedTick = new();

    private static ulong MakeKey(int pawnId, uint category) => ((ulong)(uint)pawnId << 32) | category;

    public static void MenstruationHeuristic(Pawn pawn, string hediffDefName)
    {
        if (!TryBeginLog(pawn, CatMenstruationHeuristic)) return;
        Log.Message($"[MilkCum.RjwCouplingFallback] menstruation heuristic: pawn={pawn?.Name?.ToStringShort ?? "?"}, hediff={hediffDefName ?? "?"}");
    }

    public static void GeneKeyword(Pawn pawn, int keywordGeneHits)
    {
        if (!TryBeginLog(pawn, CatGeneKeyword)) return;
        Log.Message($"[MilkCum.RjwCouplingFallback] gene keyword fallback: pawn={pawn?.Name?.ToStringShort ?? "?"}, keywordGeneHits={keywordGeneHits}");
    }

    /// <summary>各子乘数与 clamp 后结果；与启发式命中日志独立节流（同开关）。</summary>
    public static void InflowMultiplierBreakdown(Pawn pawn, in RjwAdditionalInflowFactors f, float clamped)
    {
        if (Mathf.Abs(f.Product - 1f) < 1e-4f && Mathf.Abs(clamped - 1f) < 1e-4f) return;
        if (!TryBeginLog(pawn, CatInflowBreakdown)) return;
        Log.Message(
            $"[MilkCum.RjwCouplingFallback] inflow mult: pawn={pawn?.Name?.ToStringShort ?? "?"} " +
            $"preg={f.Pregnancy:F3} men={f.Menstruation:F3} gene={f.Gene:F3} breast={f.BreastDamage:F3} hediff={f.HediffBoost:F3} " +
            $"prod={f.Product:F3} clamped={clamped:F3}");
    }

    private static bool TryBeginLog(Pawn pawn, uint category)
    {
        if (pawn == null || !Prefs.DevMode || !MilkCumSettings.logRjwCouplingFallback) return false;
        ulong key = MakeKey(pawn.thingIDNumber, category);
        int now = Find.TickManager.TicksGame;
        if (LastLoggedTick.TryGetValue(key, out int last) && now - last < ThrottleTicks) return false;
        LastLoggedTick[key] = now;
        return true;
    }
}
