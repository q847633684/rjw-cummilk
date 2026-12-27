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
    public void SelectThrustKind_AndFrameIndex_AreValidAndBounded()
    {
        Assert.Equal(XRayV2ThrustKind.Penis, XRayV2StateSelector.SelectThrustKind(true, false, false, false));
        Assert.Equal(XRayV2ThrustKind.Vibrator, XRayV2StateSelector.SelectThrustKind(true, true, false, false));
        Assert.Equal(XRayV2ThrustKind.Vibrator, XRayV2StateSelector.SelectThrustKind(false, false, true, false));
        Assert.Equal(XRayV2ThrustKind.Dilator, XRayV2StateSelector.SelectThrustKind(false, false, false, true));
        Assert.Equal(XRayV2ThrustKind.None, XRayV2StateSelector.SelectThrustKind(false, false, false, false));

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
}
