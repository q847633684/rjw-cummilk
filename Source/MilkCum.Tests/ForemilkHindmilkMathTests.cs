using MilkCum.Milk.Data;
using Xunit;

namespace MilkCum.Tests;

public class ForemilkHindmilkMathTests
{
    [Fact]
    public void Depth01_FirstBottleOfFullSide_IsShallow()
    {
        Assert.Equal(0.25f, ForemilkHindmilkMath.Depth01(2f, 0), 5);
    }

    [Fact]
    public void Depth01_LastBottleOfEmptiedSide_IsDeep()
    {
        Assert.Equal(0.75f, ForemilkHindmilkMath.Depth01(2f, 1), 5);
    }

    [Fact]
    public void ModulateQuality_IncreasesWithDepth()
    {
        float fore = ForemilkHindmilkMath.ModulateQuality(0.9f, 0f);
        float hind = ForemilkHindmilkMath.ModulateQuality(0.9f, 1f);
        Assert.True(fore < hind);
        Assert.True(hind <= 1f);
    }
}