using System;
using RimWorld;
using MilkCum.Fluids.Cum.Common;
using static MilkCum.Core.Constants.Constants;
using UnityEngine;
using Verse;

namespace MilkCum.RJW;

/// <summary>
/// RJW 扩展耦合中与「猜测 defName / 包名」相关的纯判定与计数，便于单点维护与测试。
/// </summary>
internal static class RjwCouplingInflowHeuristics
{
    public static float PhaseBandTilt(float severity01, float extent)
    {
        float phase = Mathf.Clamp01(severity01);
        float band = Mathf.Abs(phase - 0.4f);
        return Mathf.Clamp(1f + extent * (0.35f - band), 1f - extent, 1f + extent);
    }

    public static bool TryMenstruationFactorFromComp(HediffSet set, float extent, out float factor)
    {
        factor = 1f;
        if (set == null) return false;
        for (int i = 0; i < set.hediffs.Count; i++)
        {
            var h = set.hediffs[i];
            if (RjwMenstruationCoreReflection.TryGetMenstruationComp(h) == null) continue;
            factor = PhaseBandTilt(h.Severity, extent);
            return true;
        }

        return false;
    }

    public static bool TryMenstruationFactorFromLooseCycleHediffs(HediffSet set, float extent, out float factor, out string matchedDefName)
    {
        factor = 1f;
        matchedDefName = null;
        if (set == null) return false;
        for (int i = 0; i < set.hediffs.Count; i++)
        {
            var h = set.hediffs[i];
            var def = h?.def;
            if (def == null || !IsLooseCycleHediff(def)) continue;
            matchedDefName = def.defName;
            factor = PhaseBandTilt(h.Severity, extent);
            return true;
        }

        return false;
    }

    public static bool IsLooseCycleHediff(HediffDef def)
    {
        bool pack = def.modContentPack?.PackageIdPlayerFacing?.IndexOf("menstruation", StringComparison.OrdinalIgnoreCase) >= 0;
        string dn = def.defName ?? "";
        bool nameHit = dn.IndexOf("Menstru", StringComparison.OrdinalIgnoreCase) >= 0
            || dn.IndexOf("Cycle", StringComparison.OrdinalIgnoreCase) >= 0
            || dn.IndexOf("Womb", StringComparison.OrdinalIgnoreCase) >= 0;
        return pack || nameHit;
    }

    public static void CountMilkRelatedActiveGenes(Pawn pawn, out int milkTypePrefixHits, out int keywordFallbackHits)
    {
        milkTypePrefixHits = 0;
        keywordFallbackHits = 0;
        if (pawn?.genes?.GenesListForReading == null) return;
        foreach (var g in pawn.genes.GenesListForReading)
        {
            if (g?.Active != true || g.def == null) continue;
            if ((g.def.defName ?? "").StartsWith(MILK_TYPE_PREFIX, StringComparison.OrdinalIgnoreCase))
            {
                milkTypePrefixHits++;
                if (milkTypePrefixHits >= 5) break;
                continue;
            }

            string n = g.def.defName ?? "";
            if (n.Length == 0) continue;
            if (n.IndexOf("milk", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("lact", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("breast", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                keywordFallbackHits++;
                if (keywordFallbackHits >= 5) break;
            }
        }
    }
}
