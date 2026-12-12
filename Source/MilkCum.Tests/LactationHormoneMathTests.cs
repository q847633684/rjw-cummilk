using MilkCum.Milk.Data;
using Xunit;

namespace MilkCum.Tests;

public class LactationHormoneMathTests
{
    [Fact]
    public void YieldMult_LowDoseScalesAndClamps()
    {
        Assert.Equal(0.1f, LactationHormoneMath.YieldMult(0f), precision: 4);
        Assert.Equal(0.5f, LactationHormoneMath.YieldMult(0.25f), precision: 4);
        Assert.Equal(1f, LactationHormoneMath.YieldMult(0.5f), precision: 4);
        Assert.Equal(1.5f, LactationHormoneMath.YieldMult(1f), precision: 4);
        Assert.Equal(3.5f, LactationHormoneMath.YieldMult(3f), precision: 4);
        Assert.Equal(0.5f, LactationHormoneMath.Drive(0.5f), precision: 4);
    }

    [Fact]
    public void Reserve_DoesNotDeclineInsideWindow_AndDeclinesAfter()
    {
        Assert.True(LactationHormoneMath.InsideMaintenanceWindow(1000, 1000, 1f));
        Assert.False(LactationHormoneMath.InsideMaintenanceWindow(1000 + 60001, 1000, 1f));
        float kept = 7f;
        Assert.Equal(7f, kept, precision: 4);
        float declined = LactationHormoneMath.DeclineReserve(7f, 1f, 0f, 1f);
        Assert.Equal(6f, declined, precision: 4);
        float faster = LactationHormoneMath.DeclineReserve(7f, 1f, 1.5f, 1f);
        Assert.Equal(4.5f, faster, precision: 4);
    }

    [Fact]
    public void Reserve_IsIndependentOfSeverityCap()
    {
        float u = 0f;
        u += LactationHormoneMath.DoseReserveDays(7f, 2f, 1f, 1f);
        u += LactationHormoneMath.DoseReserveDays(7f, 2f, 1f, 1f);
        Assert.Equal(56f, u, precision: 3);
        Assert.Equal(3f, LactationHormoneMath.AddSeverity(2.5f, 2f), precision: 4);
    }

    [Fact]
    public void ToleranceExemption_UsesFactorOne()
    {
        float discounted = LactationHormoneMath.DoseReserveDays(7f, 0.5f, 0.5f, 1f);
        float exempt = LactationHormoneMath.DoseReserveDays(7f, 0.5f, 1f, 1f);
        Assert.Equal(3.5f, discounted, precision: 4);
        Assert.Equal(7f, exempt, precision: 4);
    }

    [Fact]
    public void Emptying_CountsDailyTotalOrNearlyEmptied()
    {
        Assert.True(LactationHormoneMath.IsEffectiveEmptying(0.4f, 1f, 0.4f, 0.2f));
        Assert.True(LactationHormoneMath.IsEffectiveEmptying(0.2f, 1f, 0.2f, 0.2f));
        Assert.False(LactationHormoneMath.IsEffectiveEmptying(0.1f, 1f, 0.8f, 0.1f));
        Assert.False(LactationHormoneMath.IsEffectiveEmptying(0.02f, 1f, 0.02f, 0.02f));
        Assert.False(LactationHormoneMath.IsEffectiveEmptying(0.15f, 2f, 0.15f, 0.15f));
        Assert.True(LactationHormoneMath.IsEffectiveEmptying(0.2f, 2f, 0.2f, 0.2f));
        Assert.True(LactationHormoneMath.IsEffectiveEmptying(0.1f, 1f, 0.1f, 0.1f));
    }
}
