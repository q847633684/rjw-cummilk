using MilkCum.Milk.Comps;
using MilkCum.Milk.Data;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Helpers;

/// <summary>溢奶湿衣：按侧洇湿，排空/换垫后风干。</summary>
public static class RealisticOverflowWetHelper
{
    const float DryPerTick = 0.00035f;
    const float WetPerOverflow = 0.08f;

    public static void OnOverflow(CompMilkCumMilkable milk, float overflowTotal)
    {
        if (milk?.parent is not Pawn pawn || overflowTotal <= 0f || !pawn.IsAdult()) return;
        var entries = pawn.GetBreastPoolEntries();
        if (entries == null || entries.Count == 0)
        {
            milk.ShirtWetLeft = Mathf.Clamp01(milk.ShirtWetLeft + overflowTotal * WetPerOverflow);
            milk.ShirtWetRight = milk.ShirtWetLeft;
            return;
        }
        float baseMax = 0f;
        for (int i = 0; i < entries.Count; i++)
            baseMax += entries[i].Capacity;
        float adapt = milk.GetAdaptationCapacityMultiplier(baseMax);
        float wLeft = 0f;
        float wRight = 0f;
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            float stretch = e.Capacity * adapt * e.StretchCapFactor;
            float fill = milk.GetFullnessForKey(e.Key);
            float leak = Mathf.Clamp01(fill / Mathf.Max(0.01f, stretch));
            if (e.IsLeft) wLeft = Mathf.Max(wLeft, leak);
            else wRight = Mathf.Max(wRight, leak);
        }
        float add = overflowTotal * WetPerOverflow;
        milk.ShirtWetLeft = Mathf.Clamp01(milk.ShirtWetLeft + add * Mathf.Max(0.35f, wLeft));
        milk.ShirtWetRight = Mathf.Clamp01(milk.ShirtWetRight + add * Mathf.Max(0.35f, wRight));
    }

    public static void TickDry(CompMilkCumMilkable milk, int deltaTicks)
    {
        if (milk == null) return;
        float rate = DryPerTick * deltaTicks;
        if (milk.ShirtWetLeft <= 0f && milk.ShirtWetRight <= 0f) return;
        bool pad = HasFreshPad(milk.parent as Pawn);
        float mult = pad ? 1.6f : 1f;
        if (milk.TotalPoolEquivalent() < milk.maxFullness * 0.55f)
            mult *= 1.4f;
        milk.ShirtWetLeft = Mathf.Max(0f, milk.ShirtWetLeft - rate * mult);
        milk.ShirtWetRight = Mathf.Max(0f, milk.ShirtWetRight - rate * mult);
    }

    static bool HasFreshPad(Pawn pawn)
    {
        var worn = pawn?.apparel?.WornApparel;
        if (worn == null) return false;
        for (int i = 0; i < worn.Count; i++)
        {
            var a = worn[i]?.TryGetComp<Comp_ApparelFluidAbsorb>();
            if (a != null && a.AbsorbsMilk && a.FillRatio < 0.35f) return true;
        }
        return false;
    }

    public static float MaxWet01(CompMilkCumMilkable milk)
    {
        if (milk == null) return 0f;
        float stored = Mathf.Max(milk.ShirtWetLeft, milk.ShirtWetRight);
        return Mathf.Max(stored, PassiveLeakWet01(milk) * 0.4f);
    }

    static float PassiveLeakWet01(CompMilkCumMilkable milk)
    {
        var pawn = milk.parent as Pawn;
        if (pawn == null || !pawn.IsLactating()) return 0f;
        var entries = pawn.GetBreastPoolEntries();
        if (entries == null || entries.Count == 0) return 0f;
        float adapt = milk.GetAdaptationCapacityMultiplier();
        float peak = 0f;
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            float stretch = e.Capacity * adapt * e.StretchCapFactor;
            if (stretch <= 1e-4f) continue;
            float fill = milk.GetFullnessForKey(e.Key);
            peak = Mathf.Max(peak, fill / stretch);
        }
        float leak = Mathf.Clamp01(milk.OverflowAccumulator / PoolModelConstants.OverflowFilthThreshold);
        return Mathf.Clamp01(peak * 0.55f + leak * 0.45f);
    }

    public static void OnPadSwap(Pawn pawn)
    {
        var milk = pawn?.CompMilkCumMilkable();
        if (milk == null) return;
        milk.ShirtWetLeft *= 0.12f;
        milk.ShirtWetRight *= 0.12f;
    }
}