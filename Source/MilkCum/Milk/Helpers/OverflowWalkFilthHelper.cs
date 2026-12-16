using System.Collections.Generic;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Data;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Helpers;

/// <summary>走路时仍溢奶：换格滴现有溢奶污物；走乳垫/密封/吸收管线，不叠湿衣层。</summary>
public static class OverflowWalkFilthHelper
{
    const float DripPerCellFactor = 0.14f;

    public static void Tick(Pawn pawn, CompMilkCumMilkable milk)
    {
        if (milk == null || pawn == null || !pawn.IsAdult() || !pawn.Spawned || pawn.Map == null) return;
        if (!pawn.IsLactating() || !IsWalking(pawn)) return;

        IntVec3 cell = pawn.Position;
        if (cell == milk.lastOverflowWalkCell) return;
        milk.lastOverflowWalkCell = cell;

        if (!TryLeakIntensity(milk, pawn, out float intensity)) return;
        float drip = PoolModelConstants.OverflowFilthThreshold * DripPerCellFactor * intensity;
        if (milk.OverflowAccumulator > 0.02f)
            drip += Mathf.Min(milk.OverflowAccumulator * 0.1f, PoolModelConstants.OverflowFilthThreshold * 0.25f);
        if (drip <= 1e-5f) return;

        milk.DepositOverflowFilth(drip, applyWetShirt: false);
    }

    static bool IsWalking(Pawn pawn)
    {
        var pather = pawn.pather;
        return pather != null && pather.Moving;
    }

    static bool TryLeakIntensity(CompMilkCumMilkable milk, Pawn pawn, out float intensity)
    {
        intensity = 0f;
        if (milk.OverflowAccumulator >= PoolModelConstants.OverflowFilthThreshold * 0.35f)
        {
            intensity = Mathf.Clamp01(milk.OverflowAccumulator / PoolModelConstants.OverflowFilthThreshold);
            return true;
        }

        List<BreastPoolEntry> entries = pawn.GetBreastPoolEntries();
        if (entries == null || entries.Count == 0) return false;

        float adapt = milk.GetAdaptationCapacityMultiplier();
        float peakRatio = 0f;
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            float stretch = e.Capacity * adapt * e.StretchCapFactor;
            if (stretch <= 1e-4f) continue;
            float fill = milk.GetFullnessForKey(e.Key);
            peakRatio = Mathf.Max(peakRatio, fill / stretch);
        }

        if (peakRatio < PoolModelConstants.StretchWalkHeavyStart) return false;
        intensity = Mathf.Clamp01((peakRatio - PoolModelConstants.StretchWalkHeavyStart) / (1f - PoolModelConstants.StretchWalkHeavyStart));
        intensity = Mathf.Max(intensity, 0.35f);
        return true;
    }
}