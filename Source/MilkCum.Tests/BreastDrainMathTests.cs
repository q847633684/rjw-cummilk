using MilkCum.Milk.Data;
using Xunit;

namespace MilkCum.Tests;

public class BreastDrainMathTests
{
    [Fact]
    public void PreferLeftFirst_Equal_defaultsLeft()
    {
        Assert.True(BreastDrainMath.PreferLeftFirst(0.5f, 0.5f));
    }

    [Fact]
    public void PreferLeftFirst_equal_preferRight()
    {
        Assert.False(BreastDrainMath.PreferLeftFirst(
            0.5f, 0.5f, BreastSidePreference.Right, false, false, false));
    }

    [Fact]
    public void PreferLeftFirst_fullerWinsOverPreference()
    {
        Assert.False(BreastDrainMath.PreferLeftFirst(
            0.2f, 0.8f, BreastSidePreference.Left, false, false, false));
    }

    [Fact]
    public void PreferLeftFirst_preferHealthy_skipsInflamed()
    {
        Assert.False(BreastDrainMath.PreferLeftFirst(
            0.5f, 0.5f, BreastSidePreference.Left, leftInflamed: true, rightInflamed: false, preferHealthy: true));
        Assert.True(BreastDrainMath.PreferLeftFirst(
            0.5f, 0.5f, BreastSidePreference.Right, leftInflamed: false, rightInflamed: true, preferHealthy: true));
    }

    [Fact]
    public void PreferLeftFirst_priorityForce()
    {
        Assert.False(BreastDrainMath.PreferLeftFirst(
            0.9f, 0.1f, BreastSidePreference.Auto, false, false, false, priorityPreferLeft: false));
    }

    [Fact]
    public void DrainPairOrder_preferRightWhenClose()
    {
        var order = BreastDrainMath.DrainPairOrder(
            "L", 0.5f, "R", 0.5f, 0.3f,
            BreastSidePreference.Right, false, false, false);
        Assert.Equal("R", order[0].key);
        Assert.InRange(order[0].taken, 0.29f, 0.31f);
    }
}
