using MilkCum.Core.Constants;
using MilkCum.Fluids.Shared.Data;
using NUnit.Framework;

namespace MilkCum.Tests;

[TestFixture]
public class FluidPoolStateTests
{
    const float Eps = 1e-5f;

    [Test]
    public void SingleBreastTickGrowth_FillsBaseBeforeStretch()
    {
        var (full, overflow) = FluidPoolState.SingleBreastTickGrowth(
            currentFullness: 0f,
            flowPerTick: 0.3f,
            baseCap: 1f,
            stretchCap: 1.2f);
        Assert.That(full, Is.EqualTo(0.3f).Within(Eps));
        Assert.That(overflow, Is.EqualTo(0f).Within(Eps));
    }

    [Test]
    public void SingleBreastTickGrowth_StretchesAfterBaseFull()
    {
        var (full, overflow) = FluidPoolState.SingleBreastTickGrowth(
            currentFullness: 1f,
            flowPerTick: 0.1f,
            baseCap: 1f,
            stretchCap: 1.2f);
        Assert.That(full, Is.EqualTo(1.1f).Within(Eps));
        Assert.That(overflow, Is.EqualTo(0f).Within(Eps));
    }

    [Test]
    public void SingleBreastTickGrowth_OverflowsPastStretchCap()
    {
        var (full, overflow) = FluidPoolState.SingleBreastTickGrowth(
            currentFullness: 1.15f,
            flowPerTick: 0.2f,
            baseCap: 1f,
            stretchCap: 1.2f);
        Assert.That(full, Is.EqualTo(1.2f).Within(Eps));
        Assert.That(overflow, Is.EqualTo(0.15f).Within(Eps));
    }

    [Test]
    public void SingleBreastTickGrowth_ZeroFlow_NoChange()
    {
        var (full, overflow) = FluidPoolState.SingleBreastTickGrowth(0.5f, 0f, 1f, 1.2f);
        Assert.That(full, Is.EqualTo(0.5f).Within(Eps));
        Assert.That(overflow, Is.EqualTo(0f).Within(Eps));
    }

    [Test]
    public void CapacityStretchCap_MatchesStretchFactor()
    {
        float baseCap = 2f;
        float stretch = PoolModelConstants.CapacityStretchCap(baseCap);
        Assert.That(stretch, Is.EqualTo(baseCap * PoolModelConstants.StretchCapFactor).Within(Eps));
    }
}
