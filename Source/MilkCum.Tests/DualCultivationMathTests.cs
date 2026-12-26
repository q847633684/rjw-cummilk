using MilkCum.Milk.Data;
using Xunit;

namespace MilkCum.Tests;

public class DualCultivationMathTests
{
    [Theory]
    [InlineData(-90f, YinYangZone.YinStasis)]
    [InlineData(-65f, YinYangZone.YinStasis)]
    [InlineData(-40f, YinYangZone.MildYin)]
    [InlineData(-25f, YinYangZone.Equilibrium)]
    [InlineData(0f, YinYangZone.Equilibrium)]
    [InlineData(25f, YinYangZone.Equilibrium)]
    [InlineData(40f, YinYangZone.MildYang)]
    [InlineData(65f, YinYangZone.YangOverload)]
    [InlineData(95f, YinYangZone.YangOverload)]
    public void ClassifyZone_MapsBoundariesCorrectly(float value, YinYangZone expected)
    {
        Assert.Equal(expected, DualCultivationMath.ClassifyZone(value));
    }

    [Fact]
    public void PullTowardZero_DoesNotOvershoot()
    {
        Assert.Equal(0f, DualCultivationMath.PullTowardZero(5f, 10f), precision: 5);
        Assert.Equal(0f, DualCultivationMath.PullTowardZero(-5f, 10f), precision: 5);
        Assert.Equal(10f, DualCultivationMath.PullTowardZero(15f, 5f), precision: 5);
        Assert.Equal(-10f, DualCultivationMath.PullTowardZero(-15f, 5f), precision: 5);
    }

    [Fact]
    public void ComputeFluidYinYangDelta_TwinPartnerDoublesHarmonizingPull()
    {
        float normal = DualCultivationMath.ComputeFluidYinYangDelta(50f, fluidKindCode: 2, absorbedMl: 50f, qualityFactor: 1f, isTwinPartnerSource: false);
        float twin = DualCultivationMath.ComputeFluidYinYangDelta(50f, fluidKindCode: 2, absorbedMl: 50f, qualityFactor: 1f, isTwinPartnerSource: true);
        Assert.True(normal < 0f);
        Assert.Equal(normal * 2f, twin, precision: 4);
    }

    [Fact]
    public void ComputeFluidYinYangDelta_CumPushesYang_MilkPushesYin()
    {
        Assert.True(DualCultivationMath.ComputeFluidYinYangDelta(0f, 1, 10f) > 0f);
        Assert.True(DualCultivationMath.ComputeFluidYinYangDelta(0f, 2, 10f) < 0f);
        Assert.True(DualCultivationMath.ComputeFluidYinYangDelta(0f, 3, 10f) < 0f);
    }

    [Fact]
    public void ComputeResonanceRateMult_CombinesModifiersAndClamps()
    {
        float peak = DualCultivationMath.ComputeResonanceRateMult(
            YinYangZone.Equilibrium, isTwinContract: true, inNursingSuite: true, healedPiercings: 5, hasUnhealedPiercing: false);
        Assert.Equal(1.85f, peak, precision: 4);

        float low = DualCultivationMath.ComputeResonanceRateMult(
            YinYangZone.YangOverload, isTwinContract: false, inNursingSuite: false, healedPiercings: 0, hasUnhealedPiercing: true);
        Assert.Equal(0.60f, low, precision: 4);
    }

    [Fact]
    public void NextTierXpRequired_ScalesAndTerminatesAtFullUnion()
    {
        Assert.Equal(500f, DualCultivationMath.NextTierXpRequired(ResonanceTier.InitialLink));
        Assert.Equal(1200f, DualCultivationMath.NextTierXpRequired(ResonanceTier.MeridianSync));
        Assert.Equal(2500f, DualCultivationMath.NextTierXpRequired(ResonanceTier.Equilibrium));
        Assert.Equal(4500f, DualCultivationMath.NextTierXpRequired(ResonanceTier.BioUnity));
        Assert.Equal(0f, DualCultivationMath.NextTierXpRequired(ResonanceTier.FullUnion));
    }

    [Fact]
    public void OverloadAndAutoHarmonizeBias_BehaveAsExpected()
    {
        Assert.False(DualCultivationMath.ShouldTriggerOverload(84.9f));
        Assert.True(DualCultivationMath.ShouldTriggerOverload(85f));
        Assert.True(DualCultivationMath.ShouldTriggerOverload(-85f));

        Assert.Equal(0, DualCultivationMath.ComputeAutoHarmonizeBias(10f, 5f));
        Assert.Equal(1, DualCultivationMath.ComputeAutoHarmonizeBias(40f, -10f));
        Assert.Equal(-1, DualCultivationMath.ComputeAutoHarmonizeBias(-30f, 10f));
    }

    [Fact]
    public void RealMlAndNutrition_StrictOneToOne()
    {
        Assert.Equal(500f, AnatomyRoutingMath.MlPerBottledItem(2));
        Assert.Equal(10f, AnatomyRoutingMath.MlPerBottledItem(1));
        Assert.Equal(5f, AnatomyRoutingMath.MlPerBottledItem(3));
        Assert.Equal(0.85f, AnatomyRoutingMath.ComputeNutritionForMl(500f, 500f, 0.85f), precision: 5);
        Assert.Equal(0.002f, AnatomyRoutingMath.ComputeNutritionForMl(10f, 10f, 0.002f), precision: 5);
        Assert.Equal(0.002f, AnatomyRoutingMath.ComputeNutritionForMl(5f, 5f, 0.002f), precision: 5);
        Assert.Equal(-24f, DualCultivationMath.ComputeFluidYinYangDelta(0f, 2, 500f), precision: 4);
    }

    [Fact]
    public void ComputeHoseBalanceTransfer_ConservesAndRespectsDeadzone()
    {
        DualCultivationMath.ComputeHoseBalanceTransfer(10f, 0f, out float d0A, out float d0B);
        Assert.Equal(0f, d0A);
        Assert.Equal(0f, d0B);

        DualCultivationMath.ComputeHoseBalanceTransfer(40f, -20f, out float dA, out float dB);
        Assert.True(dA < 0f && dB > 0f);
        Assert.Equal(0f, dA + dB, precision: 5);
        Assert.InRange(dB, 0.5f, 3.5f);
    }
}
