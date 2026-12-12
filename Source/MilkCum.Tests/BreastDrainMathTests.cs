using MilkCum.Milk.Data;
using Xunit;

namespace MilkCum.Tests;

public class BreastDrainMathTests
{
    [Fact]
    public void PreferLeftFirst_WhenEqualOrLeftHigher()
    {
        Assert.True(BreastDrainMath.PreferLeftFirst(1f, 1f));
        Assert.True(BreastDrainMath.PreferLeftFirst(0.8f, 0.5f));
        Assert.False(BreastDrainMath.PreferLeftFirst(0.2f, 0.9f));
    }

    [Fact]
    public void DrainPairOrder_FullLeftThenRight_WhenLeftFuller()
    {
        var steps = BreastDrainMath.DrainPairOrder("L", 1f, "R", 0.4f, amount: 1.2f);
        Assert.Equal(2, steps.Count);
        Assert.Equal("L", steps[0].key);
        Assert.Equal(1f, steps[0].taken, precision: 5);
        Assert.Equal("R", steps[1].key);
        Assert.InRange(steps[1].taken, 0.19f, 0.21f);
    }

    [Fact]
    public void DrainPairOrder_TieBreaksToLeft()
    {
        var steps = BreastDrainMath.DrainPairOrder("L", 0.5f, "R", 0.5f, amount: 0.3f);
        Assert.Single(steps);
        Assert.Equal("L", steps[0].key);
        Assert.Equal(0.3f, steps[0].taken, precision: 5);
    }

    [Fact]
    public void DrainPairOrder_BlockedSide_DrainsOther()
    {
        // 堵奶/空侧：左空右满 → 只扣右
        var steps = BreastDrainMath.DrainPairOrder("L", 0f, "R", 1f, amount: 0.6f);
        Assert.Single(steps);
        Assert.Equal("R", steps[0].key);
        Assert.Equal(0.6f, steps[0].taken, precision: 5);
    }

    [Fact]
    public void PairDrainSortKey_HealthyBeforeUnhealthy_ThenFullerFirst()
    {
        var healthyFull = BreastDrainMath.PairDrainSortKey(unhealthy: false, totalFullness: 1.5f);
        var healthyLow = BreastDrainMath.PairDrainSortKey(unhealthy: false, totalFullness: 0.5f);
        var sickFull = BreastDrainMath.PairDrainSortKey(unhealthy: true, totalFullness: 2f);
        Assert.True(healthyFull.CompareTo(sickFull) < 0);
        Assert.True(healthyFull.CompareTo(healthyLow) < 0);
    }
}
