using BodyFluid.ACI.Core.Utilities;
using Xunit;

namespace BodyFluid.Tests;

public class BloodlineGenerationMathTests
{
    [Fact]
    public void UnrelatedParents_AreGenerationZero()
    {
        Assert.Equal(0, BloodlineGenerationMath.NextGeneration(false, 0, 0));
        Assert.Equal(0, BloodlineGenerationMath.NextGeneration(false, 2, 3));
    }

    [Fact]
    public void RelatedParents_AdvanceFromHigherParentAndClamp()
    {
        Assert.Equal(1, BloodlineGenerationMath.NextGeneration(true, 0, 0));
        Assert.Equal(2, BloodlineGenerationMath.NextGeneration(true, 1, 0));
        Assert.Equal(3, BloodlineGenerationMath.NextGeneration(true, 2, 1));
        Assert.Equal(3, BloodlineGenerationMath.NextGeneration(true, 3, 3));
        Assert.Equal(3, BloodlineGenerationMath.NextGeneration(true, 0, 2));
        Assert.Equal(1, BloodlineGenerationMath.NextGeneration(true, -2, -1));
    }
}
