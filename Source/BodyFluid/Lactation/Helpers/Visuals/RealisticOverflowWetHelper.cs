using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>溢奶湿衣：按侧洇湿，排空/换垫后风干。</summary>
public static class RealisticOverflowWetHelper
{
    static readonly List<BreastPoolEntry> OverflowWetPoolScratch = new(8);

    const float DryPerTick = 0.00035f;
    const float WetPerOverflow = 0.08f;
    const float LightSideFloor = 0.14f;
    static readonly Color DampTint = new(0.42f, 0.44f, 0.52f);

    public static void OnOverflow(Comp_BodyFluidMilkable milk, float overflowTotal)
    {
        if (milk?.parent is not Pawn pawn || overflowTotal <= 0f) return;
        float add = overflowTotal * WetPerOverflow;
        if (milk.lastTickOverflowLeakBySide != null && milk.lastTickOverflowLeakBySide.Count > 0)
        {
            float sum = 0f;
            foreach (var kv in milk.lastTickOverflowLeakBySide)
                if (kv.Value > 0f) sum += kv.Value;
            if (sum > 1e-6f)
            {
                var map = milk.EnsureShirtWetBySide();
                foreach (var kv in milk.lastTickOverflowLeakBySide)
                {
                    if (kv.Value <= 0f || string.IsNullOrEmpty(kv.Key)) continue;
                    float cur = map.TryGetValue(kv.Key, out float prev) ? prev : 0f;
                    map[kv.Key] = Mathf.Clamp01(cur + add * (kv.Value / sum));
                }
                milk.SyncShirtWetLeftRight();
                return;
            }
        }
        float wLeft = milk.lastTickOverflowLeakLeft;
        float wRight = milk.lastTickOverflowLeakRight;
        if (wLeft <= 0f && wRight <= 0f)
        {
            float bump = Mathf.Clamp01(add);
            milk.ShirtWetLeft = Mathf.Clamp01(milk.ShirtWetLeft + bump);
            milk.ShirtWetRight = milk.ShirtWetLeft;
            return;
        }
        float leakSum = wLeft + wRight;
        if (leakSum > 1e-6f)
        {
            milk.ShirtWetLeft = Mathf.Clamp01(milk.ShirtWetLeft + add * (wLeft / leakSum));
            milk.ShirtWetRight = Mathf.Clamp01(milk.ShirtWetRight + add * (wRight / leakSum));
            return;
        }
        float mulL = SideWetMultiplier(wLeft, wRight);
        float mulR = SideWetMultiplier(wRight, wLeft);
        milk.ShirtWetLeft = Mathf.Clamp01(milk.ShirtWetLeft + add * mulL);
        milk.ShirtWetRight = Mathf.Clamp01(milk.ShirtWetRight + add * mulR);
    }

    static float SideWetMultiplier(float sideLeak, float otherLeak)
    {
        float peak = Mathf.Max(sideLeak, otherLeak, 0.06f);
        float ratio = Mathf.Clamp01(sideLeak / peak);
        return Mathf.Lerp(LightSideFloor, 1f, ratio);
    }

    public static void TickDry(Comp_BodyFluidMilkable milk, int deltaTicks)
    {
        if (milk == null) return;
        float rate = DryPerTick * deltaTicks;
        GetDisplayWet(milk, out float wetL, out float wetR);
        if (wetL <= 0f && wetR <= 0f) return;
        bool pad = HasFreshPad(milk.parent as Pawn);
        float mult = pad ? 1.6f : 1f;
        if (milk.TotalPoolEquivalent() < milk.maxFullness * 0.55f)
            mult *= 1.4f;
        if (milk.HasShirtWetBySide)
        {
            milk.DecayShirtWetBySide(rate * mult);
            return;
        }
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

    public static float MaxWet01(Comp_BodyFluidMilkable milk)
    {
        if (milk == null) return 0f;
        GetDisplayWet(milk, out float wetL, out float wetR);
        return Mathf.Max(wetL, wetR);
    }

    public static void GetDisplayWet(Comp_BodyFluidMilkable milk, out float wetLeft, out float wetRight)
    {
        wetLeft = milk?.ShirtWetLeft ?? 0f;
        wetRight = milk?.ShirtWetRight ?? 0f;
        if (milk?.parent is not Pawn pawn) return;
        GetPassiveLeakSides(pawn, milk, out float leakL, out float leakR);
        wetLeft = Mathf.Clamp01(Mathf.Max(wetLeft, leakL * 0.4f));
        wetRight = Mathf.Clamp01(Mathf.Max(wetRight, leakR * 0.4f));
    }

    public static Color DampenApparelColor(Color baseColor, float wet01)
    {
        if (wet01 < 0.08f) return baseColor;
        return Color.Lerp(baseColor, DampTint, wet01 * 0.22f);
    }

    /// <summary>无朝向的躯干衣染色：更满侧权重更高，但仍保留浅侧提示。</summary>
    public static float TorsoUniformWet01(float wetLeft, float wetRight)
    {
        float hi = Mathf.Max(wetLeft, wetRight);
        float lo = Mathf.Min(wetLeft, wetRight);
        return Mathf.Clamp01(Mathf.Lerp(lo, hi, 0.78f));
    }

    public static float Wet01ForSizedRenderPart(float wetLeft, float wetRight, string renderPartName)
    {
        if (renderPartName.NullOrEmpty())
            return TorsoUniformWet01(wetLeft, wetRight);
        if (IsLeftBreastRenderPart(renderPartName))
            return wetLeft;
        if (IsRightBreastRenderPart(renderPartName))
            return wetRight;
        if (renderPartName.StartsWith("Breasts", System.StringComparison.OrdinalIgnoreCase))
            return TorsoUniformWet01(wetLeft, wetRight);
        if (renderPartName.Equals("Torso", System.StringComparison.OrdinalIgnoreCase))
            return TorsoUniformWet01(wetLeft, wetRight);
        return 0f;
    }

    internal static bool IsLeftBreastRenderPart(string name)
    {
        if (name.NullOrEmpty()) return false;
        if (name.IndexOf("Left", System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
        if (name.EndsWith("_L", System.StringComparison.OrdinalIgnoreCase)) return true;
        if (name.IndexOf("BreastL", System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
        return false;
    }

    internal static bool IsRightBreastRenderPart(string name)
    {
        if (name.NullOrEmpty()) return false;
        if (name.IndexOf("Right", System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
        if (name.EndsWith("_R", System.StringComparison.OrdinalIgnoreCase)) return true;
        if (name.IndexOf("BreastR", System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
        return false;
    }

    static void GetSideLeak01(Pawn pawn, Comp_BodyFluidMilkable milk, out float leakLeft, out float leakRight)
    {
        leakLeft = 0f;
        leakRight = 0f;
        pawn.GetBreastPoolEntries(OverflowWetPoolScratch);
        var entries = OverflowWetPoolScratch;
        if (entries == null || entries.Count == 0) return;
        float baseMax = 0f;
        for (int i = 0; i < entries.Count; i++)
            baseMax += entries[i].Capacity;
        float adapt = milk.GetAdaptationCapacityMultiplier(baseMax);
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            float stretch = e.Capacity * adapt * e.StretchCapFactor;
            float fill = milk.GetFullnessForKey(e.Key);
            float leak = Mathf.Clamp01(fill / Mathf.Max(0.01f, stretch));
            if (e.IsLeft) leakLeft = Mathf.Max(leakLeft, leak);
            else leakRight = Mathf.Max(leakRight, leak);
        }
    }

    static void GetPassiveLeakSides(Pawn pawn, Comp_BodyFluidMilkable milk, out float leakLeft, out float leakRight)
    {
        leakLeft = 0f;
        leakRight = 0f;
        if (!pawn.IsLactating()) return;
        if (ApparelFluidHelper.HasMilkAbsorbWithRoom(pawn)) return;
        GetSideLeak01(pawn, milk, out leakLeft, out leakRight);
        float spill = Mathf.Clamp01(milk.OverflowAccumulator / PoolModelConstants.OverflowFilthThreshold);
        if (spill > 0f)
        {
            leakLeft = Mathf.Clamp01(leakLeft * 0.75f + spill * 0.25f);
            leakRight = Mathf.Clamp01(leakRight * 0.75f + spill * 0.25f);
        }
        leakLeft *= 0.55f;
        leakRight *= 0.55f;
    }

    public static void OnPadSwap(Pawn pawn)
    {
        var milk = pawn?.Comp_BodyFluidMilkable();
        if (milk == null) return;
        if (milk.HasShirtWetBySide)
        {
            milk.ScaleShirtWetBySide(0.12f);
            return;
        }
        milk.ShirtWetLeft *= 0.12f;
        milk.ShirtWetRight *= 0.12f;
    }

    internal static bool IsTorsoOverflowApparel(Apparel apparel)
    {
        if (apparel?.def?.apparel?.bodyPartGroups == null
            || !apparel.def.apparel.bodyPartGroups.Contains(BodyPartGroupDefOf.Torso))
            return false;
        var layers = apparel.def.apparel.layers;
        if (layers == null) return false;
        for (int i = 0; i < layers.Count; i++)
        {
            var layer = layers[i];
            if (layer == ApparelLayerDefOf.OnSkin || layer == ApparelLayerDefOf.Middle || layer == ApparelLayerDefOf.Shell)
                return true;
        }
        return false;
    }
}