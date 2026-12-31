using Xunit;
using BodyFluid.Data;

namespace BodyFluid.Tests;

public class PumpIntensityMathTests
{
    [Fact]
    public void BreastMultipliers_AreMonotonic()
    {
        Assert.True(PumpIntensityMath.BreastFlowMultiplier(PumpIntensityTier.Gentle)
                    < PumpIntensityMath.BreastFlowMultiplier(PumpIntensityTier.Basic));
        Assert.True(PumpIntensityMath.BreastFlowMultiplier(PumpIntensityTier.Basic)
                    < PumpIntensityMath.BreastFlowMultiplier(PumpIntensityTier.Strong));

        Assert.True(PumpIntensityMath.BreastLetdownMultiplier(PumpIntensityTier.Gentle)
                    < PumpIntensityMath.BreastLetdownMultiplier(PumpIntensityTier.Basic));
        Assert.True(PumpIntensityMath.BreastLetdownMultiplier(PumpIntensityTier.Basic)
                    < PumpIntensityMath.BreastLetdownMultiplier(PumpIntensityTier.Strong));

        Assert.True(PumpIntensityMath.BreastExtraInflammationPulse(PumpIntensityTier.Gentle) < 0f);
        Assert.Equal(0f, PumpIntensityMath.BreastExtraInflammationPulse(PumpIntensityTier.Basic));
        Assert.True(PumpIntensityMath.BreastExtraInflammationPulse(PumpIntensityTier.Strong) > 0f);
    }

    [Fact]
    public void GenitalMultipliersAndIntervals_AreMonotonicAndClamped()
    {
        Assert.True(PumpIntensityMath.GenitalFlowMultiplier(PumpIntensityTier.Gentle)
                    < PumpIntensityMath.GenitalFlowMultiplier(PumpIntensityTier.Basic));
        Assert.True(PumpIntensityMath.GenitalFlowMultiplier(PumpIntensityTier.Basic)
                    < PumpIntensityMath.GenitalFlowMultiplier(PumpIntensityTier.Strong));

        float g = PumpIntensityMath.GenitalOrgasmIntervalHours(PumpIntensityTier.Gentle, 1.0f, 0.5f);
        float b = PumpIntensityMath.GenitalOrgasmIntervalHours(PumpIntensityTier.Basic, 1.0f, 0.5f);
        float s = PumpIntensityMath.GenitalOrgasmIntervalHours(PumpIntensityTier.Strong, 1.0f, 0.5f);
        Assert.Equal(1.5f, g);
        Assert.Equal(1.0f, b);
        Assert.Equal(0.5f, s);

        Assert.Equal(0.1f, PumpIntensityMath.GenitalOrgasmIntervalHours(PumpIntensityTier.Strong, 1.0f, 0.01f));
        Assert.Equal(1.5f, PumpIntensityMath.GenitalOrgasmIntervalHours(PumpIntensityTier.Gentle, float.NaN, -1f));
        Assert.Equal(0.5f, PumpIntensityMath.GenitalOrgasmIntervalHours(PumpIntensityTier.Strong, float.PositiveInfinity, 0f));

        Assert.False(PumpIntensityMath.IsStrongTier(PumpIntensityTier.Gentle));
        Assert.False(PumpIntensityMath.IsStrongTier(PumpIntensityTier.Basic));
        Assert.True(PumpIntensityMath.IsStrongTier(PumpIntensityTier.Strong));
    }

    [Theory]
    [InlineData(true, true, true, true, false)]
    [InlineData(true, true, true, false, false)]
    [InlineData(true, true, false, true, false)]
    [InlineData(true, true, false, false, false)]
    [InlineData(true, false, true, true, true)]
    [InlineData(true, false, true, false, false)]
    [InlineData(true, false, false, true, true)]
    [InlineData(true, false, false, false, true)]
    [InlineData(false, true, true, true, true)]
    [InlineData(false, true, true, false, false)]
    [InlineData(false, true, false, true, true)]
    [InlineData(false, true, false, false, true)]
    [InlineData(false, false, true, true, true)]
    [InlineData(false, false, true, false, false)]
    [InlineData(false, false, false, true, true)]
    [InlineData(false, false, false, false, true)]
    public void CanChangeNanoBodyForm_MatchesTruthTable(
        bool targetIsNone,
        bool anyBodyPartLocked,
        bool formLocked,
        bool byKeyholder,
        bool expected)
    {
        Assert.Equal(expected, PumpIntensityMath.CanChangeNanoBodyForm(targetIsNone, anyBodyPartLocked, formLocked, byKeyholder));
    }
}
