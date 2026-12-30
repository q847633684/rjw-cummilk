using BodyFluid.Data;
using Xunit;

namespace BodyFluid.Tests;

public class BreastPoolSideMetricsTests
{
    [Fact]
    public void SideComfortRatio_HandlesZeroAndNonFinite()
    {
        Assert.Equal(0f, BreastPoolSideMetrics.SideComfortRatio(1f, 0f));
        Assert.Equal(0f, BreastPoolSideMetrics.SideComfortRatio(float.NaN, 1f));
        Assert.Equal(0f, BreastPoolSideMetrics.SideComfortRatio(1f, float.PositiveInfinity));
        Assert.Equal(0.5f, BreastPoolSideMetrics.SideComfortRatio(1f, 2f), 4);
    }

    [Fact]
    public void PeakSideComfortRatio_ReturnsHigherSide()
    {
        Assert.Equal(0.95f, BreastPoolSideMetrics.PeakSideComfortRatio(0.5f, 0.95f, 1f, 1f), 4);
        Assert.True(BreastPoolSideMetrics.AnySideAtOrAboveComfortLine(0.5f, 0.96f, 1f, 1f));
        Assert.False(BreastPoolSideMetrics.AnySideAtOrAboveComfortLine(0.5f, 0.90f, 1f, 1f));
    }

    [Fact]
    public void NextTicksFullPoolPeakSide_AccumulatesAndResets()
    {
        int t1 = BreastPoolSideMetrics.NextTicksFullPoolPeakSide(1f, 0.2f, 1f, 1f, 100, 60);
        Assert.Equal(160, t1);
        int t2 = BreastPoolSideMetrics.NextTicksFullPoolPeakSide(0.5f, 0.5f, 1f, 1f, 160, 60);
        Assert.Equal(0, t2);
    }

    [Fact]
    public void SingleBreastTickGrowth_GuardsNegativeAndInvalidInputs()
    {
        var (valNeg, ovNeg) = LactationPoolState.SingleBreastTickGrowth(0.5f, -1f, 1f, 1.2f);
        Assert.Equal(0.5f, valNeg, 4);
        Assert.Equal(0f, ovNeg, 4);

        var (valStretch, ovStretch) = LactationPoolState.SingleBreastTickGrowth(0.5f, 1f, 1f, 0.5f);
        Assert.Equal(1f, valStretch, 4);
        Assert.Equal(0.5f, ovStretch, 4);

        var (valNan, ovNan) = LactationPoolState.SingleBreastTickGrowth(float.NaN, float.NaN, 1f, 1.2f);
        Assert.Equal(0f, valNan, 4);
        Assert.Equal(0f, ovNan, 4);
    }

    [Fact]
    public void TickShrink_ClampsShrinkFactor()
    {
        var s = new LactationPoolState();
        s.SetFrom(1.5f, 1.5f, 0);
        s.TickShrink(1f, 1f, -0.5f);
        Assert.Equal(1f, s.LeftFullness, 4);
        s.SetFrom(1.5f, 1.5f, 0);
        s.TickShrink(1f, 1f, 2f);
        Assert.Equal(1.5f, s.LeftFullness, 4);
    }

    [Fact]
    public void ForemilkHindmilkMath_DepthAndValueFactorWork()
    {
        Assert.Equal(0f, ForemilkHindmilkMath.Depth01(0f, 0));
        Assert.Equal(0.25f, ForemilkHindmilkMath.Depth01(2f, 0), 4);
        Assert.Equal(1f, ForemilkHindmilkMath.NutritionAndValueFactor(-1f), 4);
        Assert.Equal(0.75f, ForemilkHindmilkMath.NutritionAndValueFactor(0.5f), 4);
    }

    [Fact]
    public void LactationHormoneMath_InsideMaintenanceWindow_AvoidsIntOverflow()
    {
        Assert.True(LactationHormoneMath.InsideMaintenanceWindow(100000, 1000, 40000f));
        Assert.False(LactationHormoneMath.InsideMaintenanceWindow(100000, 1000, float.NaN));
        Assert.Equal(1f, LactationHormoneMath.MaintenanceWindowDays(false, 5f));
        Assert.Equal(5f, LactationHormoneMath.MaintenanceWindowDays(true, 5f));
    }
}
