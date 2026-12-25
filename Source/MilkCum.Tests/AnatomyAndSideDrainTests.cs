using MilkCum.Milk.Data;
using Xunit;

namespace MilkCum.Tests;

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
}
