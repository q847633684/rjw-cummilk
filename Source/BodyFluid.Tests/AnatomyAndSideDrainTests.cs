using Xunit;
using BodyFluid.Data;

namespace BodyFluid.Tests;

public class AnatomyAndSideDrainTests
{
    [Fact]
    public void SideDrainPriorityTier_OrdersPriorityBeforeHealthyBeforeInflamed()
    {
        Assert.Equal(-1, BreastDrainMath.SideDrainPriorityTier(isPriority: true, isInflamed: true, preferHealthy: true));
        Assert.Equal(0, BreastDrainMath.SideDrainPriorityTier(isPriority: false, isInflamed: false, preferHealthy: true));
        Assert.Equal(1, BreastDrainMath.SideDrainPriorityTier(isPriority: false, isInflamed: true, preferHealthy: true));
        Assert.Equal(0, BreastDrainMath.SideDrainPriorityTier(isPriority: false, isInflamed: true, preferHealthy: false));
    }

    [Fact]
    public void CompareSidesForDrain_HealthyOppositeSideNotDraggedBehindByInflamedMate()
    {
        // Pair 0 left inflamed (full 1.0), Pair 0 right healthy (full 0.9), Pair 1 left healthy (full 0.8)
        int rVsP1 = BreastDrainMath.CompareSidesForDrain(
            false, false, 0.9f, false,
            false, false, 0.8f, true,
            BreastSidePreference.Auto, preferHealthy: true);
        Assert.True(rVsP1 < 0);

        int lInfVsP1 = BreastDrainMath.CompareSidesForDrain(
            false, true, 1.0f, true,
            false, false, 0.8f, true,
            BreastSidePreference.Auto, preferHealthy: true);
        Assert.True(lInfVsP1 > 0);
    }

    [Fact]
    public void CompareSidesForDrain_RespectsSidePreferenceOnTie()
    {
        int autoCmp = BreastDrainMath.CompareSidesForDrain(
            false, false, 0.5f, true,
            false, false, 0.5f, false,
            BreastSidePreference.Auto, preferHealthy: true);
        Assert.True(autoCmp < 0);

        int rightCmp = BreastDrainMath.CompareSidesForDrain(
            false, false, 0.5f, true,
            false, false, 0.5f, false,
            BreastSidePreference.Right, preferHealthy: true);
        Assert.True(rightCmp > 0);
    }

    [Fact]
    public void AnatomyRouting_DualSexUsesSingleMaleUrethraAndFallsBackWhenPenisRemoved()
    {
        Assert.True(AnatomyRoutingMath.ShouldActivateNode(true, true, hasPenis: false));
        Assert.False(AnatomyRoutingMath.ShouldActivateNode(true, true, hasPenis: true));
        Assert.False(AnatomyRoutingMath.ShouldActivateNode(false, false, hasPenis: false));

        Assert.Equal(0.8f, AnatomyRoutingMath.ResolveActiveUrethraFlowCoeff(hasPenis: true, hasVagina: false), 4);
        Assert.Equal(1.0f, AnatomyRoutingMath.ResolveActiveUrethraFlowCoeff(hasPenis: false, hasVagina: true), 4);
        Assert.Equal(0.8f, AnatomyRoutingMath.ResolveActiveUrethraFlowCoeff(hasPenis: true, hasVagina: true), 4);
        Assert.Equal(0.0f, AnatomyRoutingMath.ResolveActiveUrethraFlowCoeff(hasPenis: false, hasVagina: false), 4);
    }

    [Fact]
    public void AnatomyRouting_TestisVitalityScaleAndFluidMlBaseline()
    {
        Assert.Equal(1.0f, AnatomyRoutingMath.ComputeTestisVitalityScale(true, true, false), 4);
        Assert.Equal(0.65f, AnatomyRoutingMath.ComputeTestisVitalityScale(true, false, false), 4);
        Assert.Equal(0.65f, AnatomyRoutingMath.ComputeTestisVitalityScale(false, true, false), 4);
        Assert.Equal(0.0f, AnatomyRoutingMath.ComputeTestisVitalityScale(false, false, false), 4);
        Assert.Equal(0.0f, AnatomyRoutingMath.ComputeTestisVitalityScale(true, true, true), 4);

        Assert.Equal(10f, AnatomyRoutingMath.RjwFluidPerUnit * AnatomyRoutingMath.RjwFluidToCumMlFactor, 4);
        Assert.Equal(5f, AnatomyRoutingMath.RjwFluidPerUnit * AnatomyRoutingMath.RjwFluidToGirlCumMlFactor, 4);
        Assert.Equal(500f, AnatomyRoutingMath.MilkBottleMl, 4);
    }

    [Fact]
    public void AnatomyRouting_ReservedGonadMeasuresPreferInstanceThenDefDefault()
    {
        Assert.Equal(4.5f, AnatomyRoutingMath.DefaultTestisDiameterCm, 4);
        Assert.Equal(3.0f, AnatomyRoutingMath.DefaultOvaryDiameterCm, 4);
        Assert.Equal(1.3f, AnatomyRoutingMath.DefaultScrotumSlack, 4);
        Assert.Equal(5.2f, AnatomyRoutingMath.ResolveReservedMeasure(5.2f, 4.5f), 4);
        Assert.Equal(4.5f, AnatomyRoutingMath.ResolveReservedMeasure(0f, 4.5f), 4);
        Assert.Equal(3.0f, AnatomyRoutingMath.ResolveReservedMeasure(float.NaN, 3.0f), 4);
        Assert.Equal(0f, AnatomyRoutingMath.ResolveReservedMeasure(0f, 0f), 4);
        Assert.Equal(1.3f, AnatomyRoutingMath.ResolveReservedMeasure(-1f, 1.3f), 4);
    }

    [Fact]
    public void AnatomyRouting_GonadSizeYieldFertilityAndScrotumVolume()
    {
        Assert.Equal(1.0f, AnatomyRoutingMath.MapTestisDiameterToYield(4.5f), 4);
        Assert.Equal(0.5f, AnatomyRoutingMath.MapTestisDiameterToYield(1.5f), 4);
        Assert.Equal(3.0f, AnatomyRoutingMath.MapTestisDiameterToYield(12.0f), 4);
        Assert.Equal(1.0f, AnatomyRoutingMath.ComputeTestisYieldMultiplier(true, 4.5f, true, 4.5f), 4);
        Assert.Equal(0.65f, AnatomyRoutingMath.ComputeTestisYieldMultiplier(true, 4.5f, false, 4.5f), 4);
        Assert.Equal(0f, AnatomyRoutingMath.ComputeTestisYieldMultiplier(false, 4.5f, false, 4.5f), 4);
        Assert.Equal(1.0f, AnatomyRoutingMath.ComputeTestisFertilityScale(true, 4.5f, true, 4.5f), 4);
        Assert.Equal(1.0f, AnatomyRoutingMath.ComputeOvaryFertilityScale(true, 3.0f, true, 3.0f), 4);
        Assert.Equal(0.65f, AnatomyRoutingMath.ComputeOvaryFertilityScale(true, 3.0f, false, 3.0f), 4);
        Assert.True(AnatomyRoutingMath.ComputeScrotumVolumeMl(true, 4.5f, true, 4.5f, 1.3f) > 100f);
        Assert.Equal(1.0f, AnatomyRoutingMath.ComputeScrotumCongestionMult(1.3f), 4);
        Assert.True(AnatomyRoutingMath.ComputeScrotumCongestionMult(1.15f) > 1f);

        int seed = AnatomyRoutingMath.StableGonadSeed(42, 7, "BodyFluid_Node_LeftTestis");
        Assert.Equal(AnatomyRoutingMath.RollTestisDiameterCm(seed), AnatomyRoutingMath.RollTestisDiameterCm(seed), 4);
        Assert.Contains(AnatomyRoutingMath.RollTestisDiameterCm(seed), new[] { 1.5f, 3.0f, 4.5f, 6.5f, 9.0f, 12.0f });
        Assert.InRange(AnatomyRoutingMath.RollScrotumSlack(seed), 1.15f, 1.45f);
    }

    [Fact]
    public void Batch4A_ChamberCaps_UterusCurve_HourlyRates_And_OneToOneToOne()
    {
        Assert.Equal(40f, AnatomyRoutingMath.ComputeSharedChamberRemainingMl(100f, 40f, 20f), 4);
        Assert.Equal(0f, AnatomyRoutingMath.ComputeSharedChamberRemainingMl(100f, 80f, 50f), 4);

        AnatomyRoutingMath.ResolveHourlyRates(false, false, out float t0, out float a0);
        Assert.Equal(100f, t0, 4);
        Assert.Equal(80f, a0, 4);
        AnatomyRoutingMath.ResolveHourlyRates(true, false, out float t1, out float a1);
        Assert.Equal(300f, t1, 4);
        Assert.Equal(280f, a1, 4);
        AnatomyRoutingMath.ResolveHourlyRates(true, true, out float t2, out float a2);
        Assert.Equal(400f, t2, 4);
        Assert.Equal(480f, a2, 4);

        Assert.Equal(0.85f, AnatomyRoutingMath.FluidMlToAssimilationHp(500f, 500f, 0.85f), 4);
        Assert.Equal(0.002f, AnatomyRoutingMath.FluidMlToAssimilationHp(10f, 10f, 0.002f), 5);
        Assert.Equal(1000f, AnatomyRoutingMath.SterileBagCapacityMl, 4);
        Assert.Equal(200f, AnatomyRoutingMath.BagMlPerBottledShare, 4);
        Assert.Equal(0.85f, AnatomyRoutingMath.ComputeNutritionForMl(200f, AnatomyRoutingMath.BagMlPerBottledShare, 0.85f), 4);
        Assert.Equal(0.002f, AnatomyRoutingMath.ComputeNutritionForMl(200f, AnatomyRoutingMath.BagMlPerBottledShare, 0.002f), 5);
    }
}
