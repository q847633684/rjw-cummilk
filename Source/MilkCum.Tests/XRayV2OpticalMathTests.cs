using System.Collections.Generic;
using MilkCum.Milk.Data;
using UnityEngine;
using Xunit;

namespace MilkCum.Tests;

public class XRayV2OpticalMathTests
{
    [Theory]
    [InlineData(false, 0.00f, 0.00f, 0.00f, false, XRayV2PelvisState.F_Base)]
    [InlineData(false, 0.30f, 0.00f, 0.00f, false, XRayV2PelvisState.F_Blad1)]
    [InlineData(false, 0.45f, 0.00f, 0.00f, false, XRayV2PelvisState.F_Blad2)]
    [InlineData(false, 0.60f, 0.00f, 0.00f, false, XRayV2PelvisState.F_Blad3)]
    [InlineData(false, 0.75f, 0.00f, 0.00f, false, XRayV2PelvisState.F_Blad4)]
    [InlineData(false, 0.92f, 0.00f, 0.00f, false, XRayV2PelvisState.F_Blad5)]
    [InlineData(false, 0.10f, 0.35f, 0.00f, false, XRayV2PelvisState.F_Womb1)]
    [InlineData(false, 0.10f, 0.62f, 0.00f, false, XRayV2PelvisState.F_Womb2)]
    [InlineData(false, 0.10f, 0.88f, 0.00f, false, XRayV2PelvisState.F_Womb3)]
    [InlineData(false, 0.10f, 0.00f, 0.42f, false, XRayV2PelvisState.F_Rect1)]
    [InlineData(false, 0.10f, 0.00f, 0.68f, false, XRayV2PelvisState.F_Rect2)]
    [InlineData(false, 0.10f, 0.00f, 0.90f, false, XRayV2PelvisState.F_Rect3)]
    [InlineData(false, 0.60f, 0.50f, 0.10f, false, XRayV2PelvisState.F_BladWomb)]
    [InlineData(false, 0.60f, 0.50f, 0.60f, false, XRayV2PelvisState.F_All3)]
    [InlineData(false, 0.85f, 0.80f, 0.60f, true,  XRayV2PelvisState.F_All3Belly)]
    [InlineData(true,  0.00f, 0.00f, 0.00f, false, XRayV2PelvisState.M_Base)]
    [InlineData(true,  0.30f, 0.00f, 0.00f, false, XRayV2PelvisState.M_Blad1)]
    [InlineData(true,  0.48f, 0.00f, 0.00f, false, XRayV2PelvisState.M_Blad2)]
    [InlineData(true,  0.60f, 0.00f, 0.00f, false, XRayV2PelvisState.M_Blad3)]
    [InlineData(true,  0.75f, 0.00f, 0.00f, false, XRayV2PelvisState.M_Blad4)]
    [InlineData(true,  0.90f, 0.00f, 0.00f, false, XRayV2PelvisState.M_Blad5)]
    [InlineData(true,  0.10f, 0.00f, 0.45f, false, XRayV2PelvisState.M_Rect1)]
    [InlineData(true,  0.10f, 0.00f, 0.65f, false, XRayV2PelvisState.M_Rect2)]
    [InlineData(true,  0.10f, 0.00f, 0.88f, false, XRayV2PelvisState.M_Rect3)]
    [InlineData(true,  0.70f, 0.00f, 0.70f, false, XRayV2PelvisState.M_All3)]
    public void SelectPelvisState_CoversAll25ExpansionStates(
        bool isMale, float b, float w, float r, bool belly, XRayV2PelvisState expected)
    {
        Assert.Equal(expected, XRayV2StateSelector.SelectPelvisState(isMale, b, w, r, belly));
    }

    [Fact]
    public void SelectThrustFrameIndex_IsValidAndBounded()
    {
        for (int i = 0; i < 40; i++)
        {
            float p = i * 0.07f;
            int idxNormal = XRayV2StateSelector.SelectThrustFrameIndex(p, ejaculating: false, frameCount: 24);
            int idxEjac = XRayV2StateSelector.SelectThrustFrameIndex(p, ejaculating: true, frameCount: 24);
            Assert.InRange(idxNormal, 0, 23);
            Assert.InRange(idxEjac, 9, 14); // stays in peak cervical contact dwell during ejaculation
        }
    }

    [Fact]
    public void CavityIndex_TwoChamberSigmoidOverflow_FillsLowerBeforeUpper()
    {
        // Unity coords: y=0 is bottom, y=H-1 is top!
        // Lower rectum box: y in [10..49] (40 rows x 20 cols = 800px = 80% of total area)
        // Upper sigmoid box: y in [60..69] (10 rows x 20 cols = 200px = 20% of total area)
        const int W = 40, H = 80;
        var basePx = new Color32[W * H];
        var maskPx = new Color32[W * H];
        for (int i = 0; i < basePx.Length; i++) basePx[i] = new Color32(45, 62, 80, 255);

        for (int y = 10; y < 50; y++)
            for (int x = 10; x < 30; x++)
                maskPx[y * W + x] = new Color32(0, 0, 255, 255); // lower rectum (B channel)
        for (int y = 60; y < 70; y++)
            for (int x = 10; x < 30; x++)
                maskPx[y * W + x] = new Color32(0, 0, 255, 255); // upper sigmoid (B channel)

        XRayV2CavityIndex cav = XRayV2CavityIndex.Build(basePx, maskPx, W, H, channel: 2);
        Assert.True(cav.IsValid);
        Assert.Equal(1000f, cav.TotalArea, 1);

        // At 60% fill: ONLY lower rectum is tinted, upper sigmoid (y=65) stays untouched!
        var dst60 = (Color32[])basePx.Clone();
        XRayV2OpticalBlender.BlendCavity(dst60, cav, new[] { new XRayV2FluidLayer(XRayV2FluidKind.Latex, 0.60f) }, phase: 0f);
        Color32 lower60 = dst60[20 * W + 20];
        Color32 upper60 = dst60[65 * W + 20];
        Assert.True(lower60.b > basePx[20 * W + 20].b + 20, "Lower rectum must be tinted purple at 60% fill");
        Assert.Equal(basePx[65 * W + 20], upper60); // Upper sigmoid strictly untouched!

        // At 92% fill: lower rectum is 100% full AND fluid overflows into upper sigmoid (y=62)!
        var dst92 = (Color32[])basePx.Clone();
        XRayV2OpticalBlender.BlendCavity(dst92, cav, new[] { new XRayV2FluidLayer(XRayV2FluidKind.Latex, 0.92f) }, phase: 0f);
        Color32 upper92 = dst92[62 * W + 20];
        Assert.True(upper92.b > basePx[62 * W + 20].b + 20, "Upper sigmoid must overflow when fill exceeds lower rectum capacity");
    }

    [Fact]
    public void BottomFluidColor_MatchesHeaviestDensityStratum()
    {
        var layers = new List<XRayV2FluidLayer>
        {
            new(XRayV2FluidKind.Urine, 0.35f),
            new(XRayV2FluidKind.Cum, 0.25f),
            new(XRayV2FluidKind.Latex, 0.20f),
        };
        Assert.True(XRayV2OpticalBlender.TryGetBottomFluidColor(layers, out float r, out float g, out float b));
        XRayV2FluidOpticalSpec latex = XRayV2OpticalBlender.GetSpec(XRayV2FluidKind.Latex);
        Assert.Equal(latex.R, r, 1);
        Assert.Equal(latex.G, g, 1);
        Assert.Equal(latex.B, b, 1);
    }

    [Fact]
    public void CatheterDrainPulse_NeverPaintsExcludedBalloonOrStopcockPixels()
    {
        const int W = 20, H = 20;
        var dst = new Color32[W * H];
        var cath = new Color32[W * H];
        var drainCore = new byte[W * H];
        for (int i = 0; i < dst.Length; i++)
        {
            dst[i] = new Color32(40, 55, 70, 255);
            cath[i] = new Color32(180, 190, 200, 255);
        }
        // Only pixel (5,5) is inside drainCore; (10,10) represents excluded saline balloon / opaque stopcock!
        drainCore[5 * W + 5] = 255;
        drainCore[10 * W + 10] = 0;

        XRayV2OpticalBlender.CompositeSingleCatheterAndPulse(
            dst, W, H, cath, drainCore, null,
            fluidR: 234f, fluidG: 194f, fluidB: 68f,
            hasFluidPulse: true, reverseInfuse: false, phase: 0.5f);

        // Excluded balloon/stopcock pixel keeps exact catheter silver-grey (zero yellow stain!)
        Assert.Equal(new Color32(180, 190, 200, 255), dst[10 * W + 10]);
        // Active drainage stem pixel receives golden urine pulse!
        Assert.True(dst[5 * W + 5].r > dst[5 * W + 5].b + 10, "Active stem pixel should receive fluid pulse tint");
    }

    [Fact]
    public void ExtendedFluidSpecs_HaveExpectedDensityOrder()
    {
        var hind = XRayV2OpticalBlender.GetSpec(XRayV2FluidKind.Hindmilk);
        var fore = XRayV2OpticalBlender.GetSpec(XRayV2FluidKind.Foremilk);
        var amnio = XRayV2OpticalBlender.GetSpec(XRayV2FluidKind.Amniotic);

        Assert.True(hind.Density > fore.Density);
        Assert.True(fore.Density > amnio.Density);
        Assert.True(amnio.Clarity > hind.Clarity);
    }

    [Fact]
    public void BuildFromAlphaCutout_ExtractsOpeningAndBuildsMucosalBackdrop()
    {
        const int W = 32, H = 32;
        var cutout = new Color32[W * H];
        var outBase = new Color32[W * H];
        for (int i = 0; i < cutout.Length; i++) cutout[i] = new Color32(180, 140, 140, 255);
        for (int y = 8; y < 24; y++)
            for (int x = 8; x < 24; x++)
                cutout[y * W + x] = new Color32(0, 0, 0, 0);

        XRayV2CavityIndex cav = XRayV2CavityIndex.BuildFromAlphaCutout(cutout, outBase, W, H, 0.2f, 0.2f, 0.8f, 0.8f);
        Assert.True(cav.IsValid);
        Assert.Equal(256f, cav.TotalArea, 1);
        Assert.Equal(255, outBase[16 * W + 16].a);
        Assert.True(outBase[16 * W + 16].r > 40);
    }

    [Fact]
    public void MaskHitTester_ResolvesPelvisAndMammaryChannels()
    {
        const int W = 16, H = 16;
        var mask = new Color32[W * H];
        // Top-down v=0.25 -> Unity y around 12; set R=200 at (4, 12)
        mask[12 * W + 4] = new Color32(200, 0, 0, 255);
        mask[8 * W + 8] = new Color32(0, 220, 0, 255);
        mask[4 * W + 12] = new Color32(0, 0, 210, 255);

        Assert.True(XRayV2MaskHitTester.SampleRgbAtUv(mask, W, H, 0.25f, 0.25f, 1, out byte r1, out byte g1, out byte b1));
        Assert.Equal(XRayMaskHitKind.Bladder, XRayV2MaskHitTester.ResolvePelvisHit(r1, g1, b1, showMale: false));
        Assert.Equal(XRayMaskHitKind.LeftBreast, XRayV2MaskHitTester.ResolveMammaryFrontHit(r1, g1));

        Assert.True(XRayV2MaskHitTester.SampleRgbAtUv(mask, W, H, 0.50f, 0.50f, 1, out byte r2, out byte g2, out byte b2));
        Assert.Equal(XRayMaskHitKind.Womb, XRayV2MaskHitTester.ResolvePelvisHit(r2, g2, b2, showMale: false));
        Assert.Equal(XRayMaskHitKind.None, XRayV2MaskHitTester.ResolvePelvisHit(r2, g2, b2, showMale: true));
        Assert.Equal(XRayMaskHitKind.RightBreast, XRayV2MaskHitTester.ResolveMammaryFrontHit(r2, g2));
        Assert.Equal(XRayMaskHitKind.MammaryAlveoli, XRayV2MaskHitTester.ResolveMammarySideHit(r2, g2, b2));

        Assert.True(XRayV2MaskHitTester.SampleRgbAtUv(mask, W, H, 0.75f, 0.75f, 1, out byte r3, out byte g3, out byte b3));
        Assert.Equal(XRayMaskHitKind.Rectum, XRayV2MaskHitTester.ResolvePelvisHit(r3, g3, b3, showMale: true));
        Assert.Equal(XRayMaskHitKind.MammaryDuct, XRayV2MaskHitTester.ResolveMammarySideHit(r3, g3, b3));
        Assert.Equal(XRayMaskHitKind.None, XRayV2MaskHitTester.ResolvePelvisHit(5, 5, 5, showMale: false));
    }

    [Fact]
    public void ResampleAndFlip_PreserveExpectedDimensionsAndMirroring()
    {
        var src = new Color32[4]
        {
            new(10, 0, 0, 255), new(200, 0, 0, 255),
            new(50, 0, 0, 255), new(250, 0, 0, 255),
        };
        Color32[] up = XRayV2OpticalBlender.ResamplePixelsBilinear(src, 2, 2, 4, 4);
        Assert.Equal(16, up.Length);
        Assert.Equal(10, up[0].r);
        Assert.Equal(200, up[3].r);
        Assert.Equal(250, up[15].r);

        Color32[] flipped = XRayV2OpticalBlender.FlipPixelsHorizontal(src, 2, 2);
        Assert.Equal(200, flipped[0].r);
        Assert.Equal(10, flipped[1].r);
        Assert.Equal(250, flipped[2].r);
        Assert.Equal(50, flipped[3].r);
    }

    [Fact]
    public void ClipOverlayToMask_ZeroesAlphaOutsideChamber()
    {
        const int W = 16, H = 16;
        var basePx = new Color32[W * H];
        var maskPx = new Color32[W * H];
        for (int y = 4; y < 12; y++)
            for (int x = 4; x < 12; x++)
                maskPx[y * W + x] = new Color32(0, 255, 0, 255);
        XRayV2CavityIndex womb = XRayV2CavityIndex.Build(basePx, maskPx, W, H, channel: 1);
        Assert.True(womb.IsValid);

        var overlay = new Color32[W * H];
        var dst = new Color32[W * H];
        for (int i = 0; i < overlay.Length; i++) overlay[i] = new Color32(255, 255, 255, 255);

        XRayV2OpticalBlender.ClipOverlayToMask(overlay, W, H, 0.5f, 0.5f, 1f, 1f, womb, dst);
        Assert.Equal(255, dst[8 * W + 8].a);
        Assert.Equal(0, dst[0].a);
        Assert.Equal(0, dst[15 * W + 15].a);
    }

    [Fact]
    public void NippleAnchorParser_ParsesJsonWithoutReflection()
    {
        const string json = @"{
          ""version"": 1,
          ""anchors"": {
            ""CupD_Teardrop_L"": {
              ""cupTag"": ""D"",
              ""shapeTag"": ""Teardrop"",
              ""nippleUvX"": 0.745,
              ""nippleUvY"": 0.549,
              ""angleDeg"": -3.5
            }
          }
        }";
        var map = XRayV2NippleAnchorParser.ParseJson(json);
        Assert.True(map.TryGetValue("CupD_Teardrop_L", out XRayV2NippleAnchor anchor));
        Assert.Equal("D", anchor.CupTag);
        Assert.Equal("Teardrop", anchor.ShapeTag);
        Assert.Equal(0.745f, anchor.NippleUvX, 3);
        Assert.Equal(0.549f, anchor.NippleUvY, 3);
        Assert.Equal(-3.5f, anchor.AngleDeg, 2);
    }

    [Fact]
    public void SlotLruMath_HitsAndEvictsOldestEntry()
    {
        const int cap = 3;
        var keys = new int[cap];
        var widths = new int[cap];
        var heights = new int[cap];
        var lastUsed = new float[cap];
        var occ = new bool[cap];

        for (int i = 0; i < cap; i++)
        {
            int idx = XRayV2SlotLruMath.SelectSlotIndex(keys, widths, heights, lastUsed, occ, cap, 100 + i, 512, 512, out bool hit);
            Assert.False(hit);
            Assert.Equal(i, idx);
            keys[idx] = 100 + i;
            widths[idx] = 512;
            heights[idx] = 512;
            lastUsed[idx] = 10f + i; // slot 0 oldest (10f)
            occ[idx] = true;
        }

        // Touch slot 0 -> now slot 1 (11f) becomes oldest
        int hitIdx = XRayV2SlotLruMath.SelectSlotIndex(keys, widths, heights, lastUsed, occ, cap, 100, 512, 512, out bool isHit);
        Assert.True(isHit);
        Assert.Equal(0, hitIdx);
        lastUsed[0] = 50f;

        int evictIdx = XRayV2SlotLruMath.SelectSlotIndex(keys, widths, heights, lastUsed, occ, cap, 999, 512, 512, out bool evictHit);
        Assert.False(evictHit);
        Assert.Equal(1, evictIdx);
    }

    [Fact]
    public void ColorFilters_PreserveDarkBackgroundAndDifferentiateHues()
    {
        var dark = new Color32[] { new(16, 20, 27, 255) };
        XRayV2OpticalBlender.ApplyColorFilter(dark, XRayColorFilterPreset.WarmPinkSoft);
        Assert.Equal(new Color32(16, 20, 27, 255), dark[0]);

        var cyan = new Color32[] { new(180, 180, 180, 255) };
        var scan = new Color32[] { new(180, 180, 180, 255) };
        var pink = new Color32[] { new(180, 180, 180, 255) };
        XRayV2OpticalBlender.ApplyColorFilter(cyan, XRayColorFilterPreset.ColdCyanMedical);
        XRayV2OpticalBlender.ApplyColorFilter(scan, XRayColorFilterPreset.DarkBioScan);
        XRayV2OpticalBlender.ApplyColorFilter(pink, XRayColorFilterPreset.WarmPinkSoft);

        Assert.True(cyan[0].b > cyan[0].r);
        Assert.True(scan[0].g > scan[0].r);
        Assert.True(pink[0].r > pink[0].g);
    }

    [Fact]
    public void OrganMaterials_DifferentiatePresets()
    {
        var latex = new Color32[] { new(180, 180, 180, 255) };
        var bionic = new Color32[] { new(180, 180, 180, 255) };
        var slime = new Color32[] { new(180, 180, 180, 255) };
        XRayV2OpticalBlender.ApplyOrganMaterial(latex, XRayOrganMaterialKind.LivingLatex);
        XRayV2OpticalBlender.ApplyOrganMaterial(bionic, XRayOrganMaterialKind.BionicMetal);
        XRayV2OpticalBlender.ApplyOrganMaterial(slime, XRayOrganMaterialKind.SlimeExotic);

        Assert.True(latex[0].b > latex[0].g);
        Assert.True(bionic[0].b > bionic[0].r);
        Assert.True(slime[0].g > slime[0].r);
    }

    [Fact]
    public void GrowthOverlay_SpreadsMonotonicallyWithAssimProgress()
    {
        var growth = new Color32[] { new(20, 20, 20, 255), new(180, 180, 180, 255) };
        var dstLow = new Color32[] { new(100, 100, 100, 255), new(100, 100, 100, 255) };
        var dstHigh = new Color32[] { new(100, 100, 100, 255), new(100, 100, 100, 255) };

        XRayV2OpticalBlender.BlendGrowthOverlay(dstLow, growth, 2, 1, 2, 1, 0.20f, 0f);
        XRayV2OpticalBlender.BlendGrowthOverlay(dstHigh, growth, 2, 1, 2, 1, 0.90f, 0f);

        Assert.True(dstLow[0].b > 110);   // opening already covered at 0.20
        Assert.Equal(100, dstLow[1].b);   // deep region untouched at 0.20
        Assert.True(dstHigh[1].b > 110);  // deep region covered at 0.90
    }

    [Fact]
    public void FlowOverlay_AndRegenScanline_AndHeadHit_WorkCleanly()
    {
        var dst = new Color32[16];
        var flow = new Color32[16];
        for (int i = 0; i < 16; i++)
        {
            dst[i] = new Color32(40, 40, 40, 255);
            flow[i] = new Color32((byte)(i * 16), 255, 0, 255);
        }
        XRayV2OpticalBlender.BlendFlowOverlay(dst, flow, 4, 4, 4, 4, 0.5f, new Color(0.9f, 0.9f, 1f, 1f), 1f);
        bool anyBrightened = false;
        for (int i = 0; i < 16; i++)
            if (dst[i].b > 45) anyBrightened = true;
        Assert.True(anyBrightened);

        XRayV2OpticalBlender.BlendRegenScanline(dst, 4, 4, 0.5f, 0.0f);
        Assert.Equal(XRayMaskHitKind.OralCavity, XRayV2MaskHitTester.ResolveHeadHit(200, 10, 10));
        Assert.Equal(XRayMaskHitKind.Pharynx, XRayV2MaskHitTester.ResolveHeadHit(10, 200, 10));
        Assert.Equal(XRayMaskHitKind.Airway, XRayV2MaskHitTester.ResolveHeadHit(10, 10, 200));
        Assert.Equal(XRayMaskHitKind.None, XRayV2MaskHitTester.ResolveHeadHit(5, 5, 5));
    }
}
