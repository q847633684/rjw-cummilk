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

/// <summary>胸前洇湿/填充分侧叠层（不改 ShirtWet 存量）。</summary>
[StaticConstructorOnStartup]
public static class BreastWetVisualHelper
{
    static readonly List<BreastPoolEntry> WetVisualPoolScratch = new(8);
    static Texture2D _cachedBedWetStainTex;
    static bool _bedWetStainTexLoaded;

    const float PairZStep = 0.065f;
    const float BaseChestZ = 0.12f;

    /// <summary>侧卧且朝向可靠时加深贴床侧湿斑；不明则不改。</summary>
    public static void ApplySleepSideWetBias(Pawn pawn, ref float wetLeft, ref float wetRight)
    {
        if (pawn == null || !pawn.InBed() || pawn.Awake()) return;
        if (!PawnRenderPoseVisualHelper.TryGetDrawParms(pawn, out PawnDrawParms parms, out _)) return;
        if (!parms.facing.IsValid) return;
        if (parms.facing == Rot4.East)
            wetRight = Mathf.Clamp01(wetRight * 1.38f);
        else if (parms.facing == Rot4.West)
            wetLeft = Mathf.Clamp01(wetLeft * 1.38f);
    }

    public static void DrawChestWetLayers(Pawn pawn, Comp_BodyFluidMilkable milk, float altitude)
    {
        if (pawn == null || milk == null) return;
        RealisticOverflowWetHelper.GetDisplayWet(milk, out float wetL, out float wetR);
        ApplySleepSideWetBias(pawn, ref wetL, ref wetR);
        BodyFluidMapVisualHelper.DrawWetStain(pawn, wetL, wetR, altitude);
        DrawLowerPairStains(pawn, milk, altitude);
        DrawFillAsymmetryBulge(pawn, milk, altitude);
        DrawBedSheetWetIfSleeping(pawn, wetL, wetR, altitude);
    }

    static void DrawLowerPairStains(Pawn pawn, Comp_BodyFluidMilkable milk, float altitude)
    {
        pawn.GetBreastPoolEntries(WetVisualPoolScratch);
        var entries = WetVisualPoolScratch;
        if (entries == null || entries.Count < 3) return;
        float adapt = milk.GetAdaptationCapacityMultiplier();
        int maxPair = 0;
        for (int i = 0; i < entries.Count; i++)
            if (entries[i].PairIndex > maxPair) maxPair = entries[i].PairIndex;
        if (maxPair < 1) return;

        for (int pair = 1; pair <= maxPair; pair++)
        {
            float leakL = 0f, leakR = 0f;
            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                if (e.PairIndex != pair) continue;
                float stretch = e.Capacity * adapt * e.StretchCapFactor;
                if (stretch <= 1e-4f) continue;
                float leak = Mathf.Clamp01(milk.GetFullnessForKey(e.Key) / stretch);
                if (e.IsLeft) leakL = Mathf.Max(leakL, leak);
                else leakR = Mathf.Max(leakR, leak);
            }
            leakL = Mathf.Clamp01(leakL * 0.85f + milk.ShirtWetLeft * 0.15f);
            leakR = Mathf.Clamp01(leakR * 0.85f + milk.ShirtWetRight * 0.15f);
            if (Mathf.Max(leakL, leakR) < 0.08f) continue;
            float zDrop = PairZStep * pair;
            Vector3 offset = new Vector3(0f, 0f, -zDrop);
            BodyFluidMapVisualHelper.DrawWetStain(pawn, leakL, leakR, altitude, offset);
        }
    }

    static void DrawFillAsymmetryBulge(Pawn pawn, Comp_BodyFluidMilkable milk, float altitude)
    {
        pawn.GetBreastPoolEntries(WetVisualPoolScratch);
        var entries = WetVisualPoolScratch;
        if (entries == null || entries.Count < 2) return;
        float adapt = milk.GetAdaptationCapacityMultiplier();
        int pair = -1;
        float fillL = 0f, fillR = 0f, capL = 0f, capR = 0f;
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (pair >= 0 && e.PairIndex != pair) continue;
            if (pair < 0) pair = e.PairIndex;
            float baseCap = e.Capacity * adapt;
            if (baseCap < 1e-4f) continue;
            float r = milk.GetFullnessForKey(e.Key) / baseCap;
            if (e.IsLeft) { fillL = r; capL = baseCap; }
            else { fillR = r; capR = baseCap; }
        }
        float diff = Mathf.Abs(fillL - fillR);
        if (diff < 0.12f) return;
        if (Mathf.Max(fillL, fillR) < 0.88f) return;
        RealisticOverflowWetHelper.GetDisplayWet(milk, out float wetL, out float wetR);
        float bump = Mathf.Clamp01(diff - 0.08f) * 0.55f;
        if (fillL > fillR) wetL = Mathf.Clamp01(wetL + bump);
        else wetR = Mathf.Clamp01(wetR + bump);
        BodyFluidMapVisualHelper.DrawWetStain(pawn, wetL, wetR, altitude + 0.006f);
    }

    static void DrawBedSheetWetIfSleeping(Pawn pawn, float wetLeft, float wetRight, float altitude)
    {
        if (pawn == null || !pawn.InBed() || pawn.Awake()) return;
        float peak = Mathf.Max(wetLeft, wetRight);
        if (peak < 0.14f) return;
        if (!PawnRenderPoseVisualHelper.TryGetDrawParms(pawn, out PawnDrawParms parms, out _)) return;
        if (!parms.facing.IsValid || parms.facing == Rot4.North || parms.facing == Rot4.South) return;
        Building_Bed bed = pawn.CurrentBed();
        if (bed == null || !bed.Spawned) return;
        if (!_bedWetStainTexLoaded)
        {
            _cachedBedWetStainTex = ContentFinder<Texture2D>.Get("Things/Pawn/Humanlike/Apparel/WetStain/WetStain_south", reportFailure: false);
            _bedWetStainTexLoaded = true;
        }
        Texture2D tex = _cachedBedWetStainTex;
        if (tex == null) return;
        Vector3 pos = bed.DrawPos;
        pos.y = altitude - 0.012f;
        float alpha = Mathf.Clamp01(peak * 0.65f);
        float xBias = parms.facing == Rot4.East ? 0.14f : -0.14f;
        pos.x += xBias;
        BodyFluidMapVisualHelper.DrawBillboardPublic(tex, pos, new Vector2(0.28f, 0.22f), 0f, new Color(1f, 1f, 1f, alpha), altitude - 0.012f);
    }
}