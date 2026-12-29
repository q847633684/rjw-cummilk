using System.Collections.Generic;
using BodyFluid.RJW;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>任一侧撑大满度达走路溢奶档时，加法移速惩罚；挤空或降到阈下即消失（StatPart 每帧重算）。</summary>
public static class BreastFullWalkHelper
{
    static readonly List<BreastPoolEntry> WalkPoolScratch = new(8);

    public static float MoveSpeedOffset(Pawn pawn)
    {
        if (pawn == null || !pawn.IsAdult() || !pawn.RaceProps.Humanlike || !pawn.IsLactating()) return 0f;
        if (pawn.TryGetComp<Comp_BodyFluidMilkable>() is not Comp_BodyFluidMilkable milk) return 0f;
        if (!AnySideAtWalkHeavyStretch(milk, pawn, out _)) return 0f;
        float offset = PoolModelConstants.BreastFullWalkMoveSpeedOffset * BodyFluid.Compat.RjwGenesCompat.InflationMoveFactor(pawn);
        if (BreastPoolExtensions.HasNanoBreastSupport(pawn))
        {
            if (BodyFluid.Fluids.FluidInfusionUtility.GetPartAssimilation(pawn, UnifiedBodyPort.Breasts) >= 0.999f)
                return 0f;
            offset *= 0.30f;
        }
        return offset;
    }

    public static bool AnySideAtWalkHeavyStretch(Comp_BodyFluidMilkable milk, Pawn pawn, out float peakStretchRatio)
    {
        peakStretchRatio = 0f;
        if (milk == null || pawn == null) return false;

        pawn.GetBreastPoolEntries(WalkPoolScratch);
        List<BreastPoolEntry> entries = WalkPoolScratch;
        if (entries == null || entries.Count == 0 || !RJWBreastTypeProfile.AggregateAllowEngorgedHediff(entries)) return false;

        float adapt = milk.GetAdaptationCapacityMultiplier();
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (string.IsNullOrEmpty(e.Key)) continue;
            float stretch = e.Capacity * adapt * e.StretchCapFactor;
            if (stretch <= 1e-4f) continue;
            float ratio = milk.GetFullnessForKey(e.Key) / stretch;
            if (ratio > peakStretchRatio) peakStretchRatio = ratio;
        }

        return peakStretchRatio + 1e-4f >= PoolModelConstants.StretchWalkHeavyStart;
    }
}