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

    [Test]
    public void ScaleToTotal_PreservesAsymmetricLeftRightRatio()
    {
        // 虚拟左右 9:1，缩到总量 0.5 仍保持比例
        float[] cur = { 0.9f, 0.1f };
        float[] stretch = { 1.2f, 1.2f };
        FluidPoolState.ScaleToTotalPreservingProportions(cur, stretch, 0.5f);
        Assert.That(cur[0] + cur[1], Is.EqualTo(0.5f).Within(1e-4f));
        Assert.That(cur[0] / cur[1], Is.EqualTo(9f).Within(1e-3f));
    }

    [Test]
    public void ScaleToTotal_WhenLeftAtStretch_RemainderGoesToEmptyRight()
    {
        // 左侧已顶格、右侧空：外写抬总量时不得把奶继续堆过左侧 stretch，应灌入右侧
        float[] cur = { 1.2f, 0f };
        float[] stretch = { 1.2f, 1.2f };
        FluidPoolState.ScaleToTotalPreservingProportions(cur, stretch, 2.0f);
        Assert.That(cur[0], Is.EqualTo(1.2f).Within(1e-4f));
        Assert.That(cur[1], Is.EqualTo(0.8f).Within(1e-4f));
        Assert.That(cur[0] + cur[1], Is.EqualTo(2.0f).Within(1e-4f));
    }

    [Test]
    public void ScaleToTotal_ZeroCurrent_DoesNotRedistribute()
    {
        // 空池由调用方走容量权重路径；本函数应原样返回
        float[] cur = { 0f, 0f };
        float[] stretch = { 1.2f, 1.2f };
        FluidPoolState.ScaleToTotalPreservingProportions(cur, stretch, 1.0f);
        Assert.That(cur[0], Is.EqualTo(0f).Within(Eps));
        Assert.That(cur[1], Is.EqualTo(0f).Within(Eps));
    }
}
