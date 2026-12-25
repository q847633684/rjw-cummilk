using MilkCum.Milk.Data;
using Xunit;

namespace MilkCum.Tests;

public class BreastVolumeMathTests
{
    [Fact]
    public void ComputeSingleSideStorageMl_LinearSoftCapAndGuards()
    {
        Assert.Equal(0f, BreastVolumeMath.ComputeSingleSideStorageMl(0f, 0.55f), precision: 4);
        Assert.Equal(0f, BreastVolumeMath.ComputeSingleSideStorageMl(-100f, 0.55f), precision: 4);
        Assert.Equal(0f, BreastVolumeMath.ComputeSingleSideStorageMl(float.NaN, 0.55f), precision: 4);

        // 线性段：535 * 0.55 = 294.25 mL
        Assert.Equal(294.25f, BreastVolumeMath.ComputeSingleSideStorageMl(535f, 0.55f), precision: 2);
        // 比例钳制
        Assert.Equal(250f, BreastVolumeMath.ComputeSingleSideStorageMl(1000f, 0.10f), precision: 2);
        Assert.Equal(1200f, BreastVolumeMath.ComputeSingleSideStorageMl(1000f, 2.0f), precision: 2);

        // 软收敛段：raw = 4000 * 0.80 = 3200 -> 2500 + sqrt(700 * 500) ≈ 3091.61
        float soft = BreastVolumeMath.ComputeSingleSideStorageMl(4000f, 0.80f);
        Assert.Equal(3091.61f, soft, precision: 2);
        Assert.True(soft < 3200f);

        // 安全上限 5000 mL
        Assert.Equal(5000f, BreastVolumeMath.ComputeSingleSideStorageMl(100000f, 1.20f), precision: 2);
    }

    [Fact]
    public void MlAndPoolUnits_RoundTrip()
    {
        Assert.Equal(0f, BreastVolumeMath.MlToPoolUnits(-5f), precision: 4);
        Assert.Equal(0f, BreastVolumeMath.PoolUnitsToMl(-1f), precision: 4);
        Assert.Equal(1f, BreastVolumeMath.MlToPoolUnits(500f), precision: 4);
        Assert.Equal(294.25f, BreastVolumeMath.PoolUnitsToMl(BreastVolumeMath.MlToPoolUnits(294.25f)), precision: 3);
    }

    [Fact]
    public void ComputeSingleSideWeightGrams_UsesLactationDensityAndMilk()
    {
        Assert.Equal(258.5f, BreastVolumeMath.ComputeSingleSideWeightGrams(275f, 0f, lactating: false), precision: 2);
        Assert.Equal(264f, BreastVolumeMath.ComputeSingleSideWeightGrams(275f, 0f, lactating: true), precision: 2);
        Assert.Equal(470f, BreastVolumeMath.ComputeSingleSideWeightGrams(275f, 200f, lactating: true), precision: 2);
        Assert.Equal(0f, BreastVolumeMath.ComputeSingleSideWeightGrams(-10f, -5f, lactating: true), precision: 2);
    }

    [Fact]
    public void ComputeRjwAgeFactor_MatchesRjwCurveAndImmunity()
    {
        Assert.Equal(1f, BreastVolumeMath.ComputeRjwAgeFactor(25f, immuneToAging: false), precision: 4);
        Assert.Equal(1f, BreastVolumeMath.ComputeRjwAgeFactor(50f, immuneToAging: false), precision: 4);
        Assert.Equal(0.5f, BreastVolumeMath.ComputeRjwAgeFactor(100f, immuneToAging: false), precision: 4);
        Assert.Equal(1f, BreastVolumeMath.ComputeRjwAgeFactor(100f, immuneToAging: true), precision: 4);
        Assert.Equal(1f, BreastVolumeMath.ComputeRjwAgeFactor(0f, immuneToAging: false), precision: 4);
    }

    [Fact]
    public void TransplantAdaptationCurves_InterpolateOverThreeDays()
    {
        Assert.Equal(1f, BreastVolumeMath.ComputeTransplantProgress01(false, 0), precision: 4);
        Assert.Equal(1f, BreastVolumeMath.ComputeTransplantFlowMult(false, 0), precision: 4);
        Assert.Equal(1f, BreastVolumeMath.ComputeTransplantClogMult(false, 0), precision: 4);

        Assert.Equal(0f, BreastVolumeMath.ComputeTransplantProgress01(true, 0), precision: 4);
        Assert.Equal(0.60f, BreastVolumeMath.ComputeTransplantFlowMult(true, 0), precision: 4);
        Assert.Equal(1.35f, BreastVolumeMath.ComputeTransplantClogMult(true, 0), precision: 4);

        Assert.Equal(0.5f, BreastVolumeMath.ComputeTransplantProgress01(true, 90000), precision: 4);
        Assert.Equal(0.80f, BreastVolumeMath.ComputeTransplantFlowMult(true, 90000), precision: 4);
        Assert.Equal(1.175f, BreastVolumeMath.ComputeTransplantClogMult(true, 90000), precision: 4);

        Assert.Equal(1f, BreastVolumeMath.ComputeTransplantProgress01(true, 180000), precision: 4);
        Assert.Equal(1f, BreastVolumeMath.ComputeTransplantFlowMult(true, 250000), precision: 4);
        Assert.Equal(1f, BreastVolumeMath.ComputeTransplantClogMult(true, 250000), precision: 4);
    }

    [Fact]
    public void PartEfficiencyAndTalentTier_ClampAndClassify()
    {
        Assert.Equal(1f, BreastVolumeMath.ComputePartEfficiencyFlowMult(0f), precision: 4);
        Assert.Equal(1f, BreastVolumeMath.ComputePartEfficiencyFlowMult(float.NaN), precision: 4);
        Assert.Equal(0.5f, BreastVolumeMath.ComputePartEfficiencyFlowMult(0.2f), precision: 4);
        Assert.Equal(1.25f, BreastVolumeMath.ComputePartEfficiencyFlowMult(1.25f), precision: 4);
        Assert.Equal(2.0f, BreastVolumeMath.ComputePartEfficiencyFlowMult(3.5f), precision: 4);

        Assert.Equal(-1, BreastVolumeMath.ClassifyFluidTalentTier(0.80f));
        Assert.Equal(0, BreastVolumeMath.ClassifyFluidTalentTier(1.00f));
        Assert.Equal(0, BreastVolumeMath.ClassifyFluidTalentTier(-1f));
        Assert.Equal(1, BreastVolumeMath.ClassifyFluidTalentTier(1.20f));
    }
}
