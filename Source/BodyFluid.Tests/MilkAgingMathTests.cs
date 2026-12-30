using Xunit;
using BodyFluid.Data;

namespace BodyFluid.Tests;

public class MilkAgingMathTests
{
    [Fact]
    public void QualifiesForReserveAging_RequiresProducerAndExcellentQuality()
    {
        Assert.True(MilkAgingMath.QualifiesForReserveAging(0.95f, hasProducer: true));
        Assert.True(MilkAgingMath.QualifiesForReserveAging(1.0f, hasProducer: true));
        Assert.False(MilkAgingMath.QualifiesForReserveAging(0.94f, hasProducer: true));
        Assert.False(MilkAgingMath.QualifiesForReserveAging(0.99f, hasProducer: false));
        Assert.False(MilkAgingMath.QualifiesForReserveAging(-1f, hasProducer: true));
    }

    [Fact]
    public void ComputeTargetAgingDays_SpansFiveToSevenDaysByHindmilkRatio()
    {
        Assert.Equal(7f, MilkAgingMath.ComputeTargetAgingDays(0f), 3);
        Assert.Equal(6f, MilkAgingMath.ComputeTargetAgingDays(0.5f), 3);
        Assert.Equal(5f, MilkAgingMath.ComputeTargetAgingDays(1f), 3);
        Assert.Equal(6f, MilkAgingMath.ComputeTargetAgingDays(-1f), 3);
    }

    [Fact]
    public void ComputeTemperatureSpeedFactor_PoweredIsAlwaysOne_UnpoweredScales()
    {
        Assert.Equal(1f, MilkAgingMath.ComputeTemperatureSpeedFactor(isPowered: true, ambientTempC: -30f));
        Assert.Equal(1f, MilkAgingMath.ComputeTemperatureSpeedFactor(isPowered: false, ambientTempC: 12f));
        Assert.Equal(0f, MilkAgingMath.ComputeTemperatureSpeedFactor(isPowered: false, ambientTempC: -1f));
        Assert.Equal(0f, MilkAgingMath.ComputeTemperatureSpeedFactor(isPowered: false, ambientTempC: 35f));
        float cool = MilkAgingMath.ComputeTemperatureSpeedFactor(isPowered: false, ambientTempC: 3f);
        Assert.InRange(cool, 0.5f, 0.8f);
    }

    [Fact]
    public void BlendAndScaleProgress_PreventsInstantAgingExploit()
    {
        float blended = MilkAgingMath.BlendHindmilkRatio(2, 1f, 2, 0f);
        Assert.Equal(0.5f, blended, 3);

        float scaled = MilkAgingMath.ScaleProgressOnAdd(0.8f, existingCount: 3, addedCount: 1);
        Assert.Equal(0.6f, scaled, 3);

        float advanced = MilkAgingMath.AdvanceProgress(0.5f, deltaDays: 3f, targetAgingDays: 6f, tempSpeedFactor: 1f);
        Assert.Equal(1f, advanced, 3);
    }

    [Fact]
    public void ComputeAgedQuality_ClampedToReserveBand()
    {
        Assert.Equal(0.96f, MilkAgingMath.ComputeAgedQuality(0f), 3);
        Assert.Equal(0.98f, MilkAgingMath.ComputeAgedQuality(0.5f), 3);
        Assert.Equal(1.00f, MilkAgingMath.ComputeAgedQuality(1f), 3);
    }
}
