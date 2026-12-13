using MilkCum.Milk.Data;
using Xunit;

namespace MilkCum.Tests;

public class BreastAsymmetryMathTests
{
    [Fact]
    public void SplitCapacity_PreservesTotal()
    {
        BreastAsymmetryMath.SplitCapacity(2f, 1.15f, out float l, out float r);
        Assert.Equal(2.3f, l, precision: 4);
        Assert.Equal(1.7f, r, precision: 4);
        Assert.Equal(4f, l + r, precision: 4);

        BreastAsymmetryMath.SplitCapacity(1f, 1f, out l, out r);
        Assert.Equal(1f, l, precision: 4);
        Assert.Equal(1f, r, precision: 4);
    }

    [Fact]
    public void SplitCapacity_ClampsNegativeAndOutOfRangeWeights()
    {
        BreastAsymmetryMath.SplitCapacity(-2f, 1f, out float l, out float r);
        Assert.Equal(0f, l, precision: 4);
        Assert.Equal(0f, r, precision: 4);

        BreastAsymmetryMath.SplitCapacity(1f, 0.2f, out l, out r);
        Assert.Equal(0.85f, l, precision: 4);
        Assert.Equal(1.15f, r, precision: 4);

        BreastAsymmetryMath.SplitCapacity(1f, 2f, out l, out r);
        Assert.Equal(1.15f, l, precision: 4);
        Assert.Equal(0.85f, r, precision: 4);
    }

    [Fact]
    public void StableSeed_IsDeterministicForDefNameAndIndex()
    {
        Assert.Equal(BreastAsymmetryMath.StableSeed("Breasts", 1), BreastAsymmetryMath.StableSeed("Breasts", 1));
        Assert.NotEqual(BreastAsymmetryMath.StableSeed("Breasts", 0), BreastAsymmetryMath.StableSeed("Breasts", 1));
    }

    [Fact]
    public void LeftWeightFromSeed_InRangeAndStable()
    {
        float a = BreastAsymmetryMath.LeftWeightFromSeed(42);
        float b = BreastAsymmetryMath.LeftWeightFromSeed(42);
        Assert.Equal(a, b);
        Assert.InRange(a, BreastAsymmetryMath.MinLeftWeight, BreastAsymmetryMath.MaxLeftWeight);
    }

    [Fact]
    public void SideSeverity_MapsFillToStretchCap()
    {
        Assert.Equal(0f, BreastAsymmetryMath.SideSeverityFromFill(0f, 1f, 1.2f), precision: 4);
        Assert.Equal(1f / 1.2f, BreastAsymmetryMath.SideSeverityFromFill(1f, 1f, 1.2f), precision: 4);
        Assert.Equal(1f, BreastAsymmetryMath.SideSeverityFromFill(1.2f, 1f, 1.2f), precision: 4);
        Assert.Equal(1f, BreastAsymmetryMath.SideSeverityFromFill(1.5f, 1f, 1.5f), precision: 4);
    }
}
