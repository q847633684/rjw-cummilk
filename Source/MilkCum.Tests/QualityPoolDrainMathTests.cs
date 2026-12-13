using System.Collections.Generic;
using MilkCum.Milk.Data;
using Xunit;

namespace MilkCum.Tests;

public class QualityPoolDrainMathTests
{
    [Fact]
    public void Replace_OverwritesPreviousSidesWithThisDrain()
    {
        var keys = new HashSet<string> { "old_L", "old_R" };
        QualityPoolDrainMath.Replace(keys, new List<string> { "new_L" });
        Assert.Single(keys);
        Assert.Contains("new_L", keys);
        Assert.DoesNotContain("old_L", keys);
        Assert.DoesNotContain("old_R", keys);
    }

    [Fact]
    public void Replace_EmptyThisDrain_ClearsPreviousSides()
    {
        var keys = new HashSet<string> { "old_L" };
        QualityPoolDrainMath.Replace(keys, new List<string>());
        Assert.Empty(keys);
    }

    [Fact]
    public void Replace_NullThisDrain_ClearsPreviousSides()
    {
        var keys = new HashSet<string> { "old_L" };
        QualityPoolDrainMath.Replace(keys, null);
        Assert.Empty(keys);
    }

    [Fact]
    public void CountsTowardMastitisCap_ValidSet_SkipsChargeAttributedSide()
    {
        var poolDrained = new HashSet<string> { "pool_L" };
        Assert.True(QualityPoolDrainMath.CountsTowardMastitisCap(true, poolDrained, "pool_L"));
        Assert.False(QualityPoolDrainMath.CountsTowardMastitisCap(true, poolDrained, "charge_R"));
    }

    [Fact]
    public void CountsTowardMastitisCap_AfterDirectDrain_UsesThisDrainSides()
    {
        var poolDrained = new HashSet<string> { "prev_L" };
        QualityPoolDrainMath.Replace(poolDrained, new List<string> { "direct_R" });
        Assert.False(QualityPoolDrainMath.CountsTowardMastitisCap(true, poolDrained, "prev_L"));
        Assert.True(QualityPoolDrainMath.CountsTowardMastitisCap(true, poolDrained, "direct_R"));
    }

    [Fact]
    public void CountsTowardMastitisCap_InvalidSet_ChecksEveryKey()
    {
        var poolDrained = new HashSet<string> { "prev_L" };
        Assert.True(QualityPoolDrainMath.CountsTowardMastitisCap(false, poolDrained, "other_R"));
    }
}
