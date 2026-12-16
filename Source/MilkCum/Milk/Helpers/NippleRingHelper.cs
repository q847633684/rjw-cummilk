using System.Collections.Generic;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Data;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Helpers;

public static class NippleRingHelper
{
    const float FullThreshold = 0.88f;

    /// <summary>满侧沿环额外污物（不扣池、不改进水）；走现有溢奶污物管线。</summary>
    public static void TryDepositAlongRingLeaks(
        Pawn pawn, CompMilkCumMilkable milk, IReadOnlyList<BreastPoolEntry> entries, float adaptMult)
    {
        if (pawn == null || milk == null || entries == null || entries.Count == 0) return;
        if (!pawn.IsAdult() || !pawn.Spawned || pawn.Map == null) return;
        if (adaptMult <= 0f) adaptMult = milk.GetAdaptationCapacityMultiplier();

        var worn = pawn.apparel?.WornApparel;
        if (worn == null || worn.Count == 0) return;

        for (int i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            if (entry.Capacity <= 1e-4f || string.IsNullOrEmpty(entry.Key)) continue;

            float stretch = entry.Capacity * adaptMult * entry.StretchCapFactor;
            if (stretch <= 1e-4f) continue;
            float fill = milk.GetFullnessForKey(entry.Key);
            if (fill < stretch * FullThreshold) continue;

            float bonus = 0f;
            for (int w = 0; w < worn.Count; w++)
            {
                var ring = worn[w]?.TryGetComp<Comp_ApparelNippleRing>();
                if (ring == null) continue;
                if (entry.IsLeft && !ring.CoversLeft) continue;
                if (!entry.IsLeft && !ring.CoversRight) continue;
                bonus = Mathf.Max(bonus, ring.FullSideLeakBonus);
            }

            if (bonus <= 0f) continue;
            float drip = PoolModelConstants.OverflowFilthThreshold * bonus;
            if (drip <= 1e-6f) continue;
            milk.DepositOverflowFilth(drip, applyWetShirt: false);
        }
    }
}