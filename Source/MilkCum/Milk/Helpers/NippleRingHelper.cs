using MilkCum.Milk.Comps;
using MilkCum.Milk.Data;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Helpers;

public static class NippleRingHelper
{
    const float FullThreshold = 0.88f;

    public static float OverflowSensMult(Pawn pawn, BreastPoolEntry entry, CompMilkCumMilkable milk)
    {
        if (pawn == null || milk == null || entry.Capacity <= 1e-4f) return 1f;
        float adapt = milk.GetAdaptationCapacityMultiplier();
        float stretch = entry.Capacity * adapt * entry.StretchCapFactor;
        float fill = milk.GetFullnessForKey(entry.Key);
        if (fill < stretch * FullThreshold) return 1f;
        var worn = pawn.apparel?.WornApparel;
        if (worn == null) return 1f;
        for (int i = 0; i < worn.Count; i++)
        {
            var ring = worn[i]?.TryGetComp<Comp_ApparelNippleRing>();
            if (ring == null) continue;
            if (entry.IsLeft && !ring.CoversLeft) continue;
            if (!entry.IsLeft && !ring.CoversRight) continue;
            return 1f + Mathf.Max(0f, ring.FullSideLeakBonus);
        }
        return 1f;
    }
}