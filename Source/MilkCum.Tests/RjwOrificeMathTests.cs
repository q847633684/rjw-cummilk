using MilkCum.Milk.Data;
using Xunit;

namespace MilkCum.Tests;

public class RjwOrificeMathTests
{
    [Fact]
    public void CylinderVolumeAndPenisWeight_ValidateInputs()
    {
        Assert.Equal(0f, RjwOrificeMath.ComputeCylinderVolumeMl(0f, 12f), precision: 4);
        Assert.Equal(0f, RjwOrificeMath.ComputeCylinderVolumeMl(14f, -1f), precision: 4);
        // 14 × 11 cm ≈ 134.80 mL
        float vol = RjwOrificeMath.ComputeCylinderVolumeMl(14f, 11f);
        Assert.InRange(vol, 134.0f, 135.5f);
        Assert.Equal(vol * 1.05f, RjwOrificeMath.ComputePenisWeightGrams(14f, 11f), precision: 2);
    }

    [Fact]
    public void WombCapacity_ScalesWithVaginaSizeBodyAndPregnancy()
    {
        float std = RjwOrificeMath.ComputeWombCapacityMl(14f, 11f, 1f, 0f, false);
        Assert.InRange(std, 99f, 101f);

        float tight = RjwOrificeMath.ComputeWombCapacityMl(10f, 9f, 1f, 0f, false);
        float deep = RjwOrificeMath.ComputeWombCapacityMl(18f, 13f, 1f, 0f, true);
        Assert.True(tight < std);
        Assert.True(deep > std);
        Assert.True(deep <= RjwOrificeMath.MaxWombNonPregResizableMl);

        float preg = RjwOrificeMath.ComputeWombCapacityMl(14f, 11f, 1f, 1f, false);
        Assert.Equal(5000f, preg, precision: 1);

        // 回退无尺寸时按 BodySize 缩放
        Assert.Equal(200f, RjwOrificeMath.ComputeWombCapacityMl(0f, 0f, 2f, 0f, false), precision: 1);
    }

    [Fact]
    public void RectumAndBladderCapacity_ScaleWithGirthAndBodySize()
    {
        Assert.Equal(500f, RjwOrificeMath.ComputeRectumCapacityMl(11f, 1f, false), precision: 1);
        Assert.True(RjwOrificeMath.ComputeRectumCapacityMl(8f, 1f, false) < 500f);
        Assert.Equal(675f, RjwOrificeMath.ComputeRectumCapacityMl(11f, 1f, true), precision: 1);
        Assert.Equal(200f, RjwOrificeMath.ComputeRectumCapacityMl(2f, 1f, false), precision: 1);
        Assert.Equal(1000f, RjwOrificeMath.ComputeRectumCapacityMl(0f, 2f, false), precision: 1);

        Assert.Equal(300f, RjwOrificeMath.ComputeBladderCapacityMl(0.1f), precision: 1);
        Assert.Equal(1000f, RjwOrificeMath.ComputeBladderCapacityMl(1f), precision: 1);
        Assert.Equal(3000f, RjwOrificeMath.ComputeBladderCapacityMl(5f), precision: 1);
    }

    [Fact]
    public void StretchInfectionAndLeakMultipliers_MatchDesign()
    {
        Assert.Equal(1f, RjwOrificeMath.ComputeOrificeStretchGirthMultiplier(0.20f, false), precision: 4);
        Assert.Equal(1f, RjwOrificeMath.ComputeOrificeStretchGirthMultiplier(0.35f, true), precision: 4);
        Assert.Equal(1.30f, RjwOrificeMath.ComputeOrificeStretchGirthMultiplier(1f, false), precision: 4);
        Assert.Equal(1.40f, RjwOrificeMath.ComputeOrificeStretchGirthMultiplier(1f, true), precision: 4);

        Assert.Equal(0f, RjwOrificeMath.ComputeInfectionRiskMult(isHighTechArtificial: true, hasStdImmune: false), precision: 4);
        Assert.Equal(0.70f, RjwOrificeMath.ComputeInfectionRiskMult(isHighTechArtificial: false, hasStdImmune: true), precision: 4);
        Assert.Equal(1f, RjwOrificeMath.ComputeInfectionRiskMult(isHighTechArtificial: false, hasStdImmune: false), precision: 4);

        Assert.Equal(0.70f, RjwOrificeMath.ComputeLeakRateMult(true, false, false), precision: 4);
        Assert.Equal(0.70f, RjwOrificeMath.ComputeLeakRateMult(false, true, true), precision: 4);
        Assert.Equal(0.85f, RjwOrificeMath.ComputeLeakRateMult(false, false, true), precision: 4);
        Assert.Equal(1.25f, RjwOrificeMath.ComputeLeakRateMult(false, false, false, hasLoose: true), precision: 4);
        Assert.Equal(1f, RjwOrificeMath.ComputeLeakRateMult(false, false, false), precision: 4);
    }

    [Fact]
    public void ExtendedRjwHooks_ClampAndScaleProperly()
    {
        Assert.Equal(1.20f, RjwOrificeMath.ComputeChamberFlowSpeedMult(true), precision: 4);
        Assert.Equal(1f, RjwOrificeMath.ComputeChamberFlowSpeedMult(false), precision: 4);

        Assert.Equal(0.70f, RjwOrificeMath.ComputeRaceSexDriveMult(0.2f), precision: 4);
        Assert.Equal(1.50f, RjwOrificeMath.ComputeRaceSexDriveMult(3.0f), precision: 4);
        Assert.Equal(1f, RjwOrificeMath.ComputeRaceSexDriveMult(0f), precision: 4);

        Assert.Equal(1.25f * 1.15f, RjwOrificeMath.ComputeGenitalPumpStimMult(1f, true, 0.10f), precision: 4);
        Assert.Equal(1f, RjwOrificeMath.ComputeGenitalPumpStimMult(1f, false, 0.60f), precision: 4);

        Assert.Equal(1.35f, RjwOrificeMath.ComputeFeelingBrokenAssimMult(1f), precision: 4);
        Assert.Equal(0.50f, RjwOrificeMath.ComputeFeelingBrokenResistMult(1f), precision: 4);
        Assert.Equal(1f, RjwOrificeMath.ComputeFeelingBrokenResistMult(-0.2f), precision: 4);

        Assert.Equal(0.60f, RjwOrificeMath.ComputeMetabolismScale(0.2f), precision: 4);
        Assert.Equal(1.40f, RjwOrificeMath.ComputeMetabolismScale(2.0f), precision: 4);
        Assert.Equal(0.50f, RjwOrificeMath.ComputeBloodFiltrationScale(0.1f), precision: 4);
        Assert.Equal(1.50f, RjwOrificeMath.ComputeBloodFiltrationScale(3.0f), precision: 4);
        Assert.Equal(1.50f, RjwOrificeMath.ComputeSlimeChamberCapacityMult(true), precision: 4);
        Assert.Equal(1f, RjwOrificeMath.ComputeSlimeChamberCapacityMult(false), precision: 4);
    }

    [Fact]
    public void ComputeExternalStretchCapacityMult_ClampsCleanly()
    {
        Assert.Equal(1.0f, RjwOrificeMath.ComputeExternalStretchCapacityMult(0f), precision: 4);
        Assert.Equal(1.0f, RjwOrificeMath.ComputeExternalStretchCapacityMult(-0.5f), precision: 4);
        Assert.Equal(1.125f, RjwOrificeMath.ComputeExternalStretchCapacityMult(0.5f), precision: 4);
        Assert.Equal(1.25f, RjwOrificeMath.ComputeExternalStretchCapacityMult(1.5f), precision: 4);
    }
}
