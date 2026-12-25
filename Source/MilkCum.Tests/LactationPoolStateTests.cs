using MilkCum.Milk.Data;
using Xunit;

namespace MilkCum.Tests;

/// <summary>LactationPoolState.TickGrowth 纯公式边界（无游戏依赖）。</summary>
public class LactationPoolStateTests
{
    const float Eps = 1e-4f;

    [Fact]
    public void TickGrowth_LeftFullDoesNotPourIntoRight_AndOverflowsIndependently()
    {
        var s = new LactationPoolState();
        s.SetFrom(left: 1f, right: 0.2f, ticksFull: 0);

        float overflow = s.TickGrowth(
            flowLeftPerTick: 0.3f,
            flowRightPerTick: 0.1f,
            leftBaseCap: 1f,
            rightBaseCap: 1f,
            stretchCapLeft: 1.5f,
            stretchCapRight: 1.5f);

        // 路线 A 左右独立：左独立撑大到 1.3，右只涨自己的 0.1 到 0.3
        Assert.Equal(0f, overflow, precision: 4);
        Assert.InRange(s.LeftFullness, 1.29f, 1.31f);
        Assert.InRange(s.RightFullness, 0.29f, 0.31f);
    }

    [Fact]
    public void TickGrowth_SideStretchesAndLeaksIndependentlyOfOtherSide()
    {
        var s = new LactationPoolState();
        s.SetFrom(left: 1.4f, right: 0.1f, ticksFull: 0);

        float overflow = LactationPoolState.TickGrowth(
            ref s.LeftFullness, ref s.RightFullness,
            flowLeftPerTick: 0.5f,
            flowRightPerTick: 0f,
            leftBaseCap: 1f,
            rightBaseCap: 1f,
            stretchCapLeft: 1.5f,
            stretchCapRight: 1.5f,
            out float leakL, out float leakR);

        Assert.Equal(1.5f, s.LeftFullness, precision: 4);
        Assert.Equal(0.1f, s.RightFullness, precision: 4);
        Assert.InRange(leakL, 0.39f, 0.41f);
        Assert.Equal(0f, leakR, precision: 5);
        Assert.InRange(overflow, 0.39f, 0.41f);
    }

    [Fact]
    public void TickGrowth_BothAtBaseThenStretchesTowardStretchCap()
    {
        var s = new LactationPoolState();
        s.SetFrom(left: 1f, right: 1f, ticksFull: 0);

        float overflow = s.TickGrowth(
            flowLeftPerTick: 0.2f,
            flowRightPerTick: 0.2f,
            leftBaseCap: 1f,
            rightBaseCap: 1f,
            stretchCapLeft: 1.5f,
            stretchCapRight: 1.5f);

        Assert.Equal(0f, overflow, precision: 4);
        Assert.InRange(s.LeftFullness, 1.19f, 1.21f);
        Assert.InRange(s.RightFullness, 1.19f, 1.21f);
    }

    [Fact]
    public void TickGrowth_OverflowPastStretchCap_IsReturnedAndClamped()
    {
        var s = new LactationPoolState();
        s.SetFrom(left: 1.5f, right: 1.5f, ticksFull: 0);

        float overflow = s.TickGrowth(
            flowLeftPerTick: 0.4f,
            flowRightPerTick: 0.1f,
            leftBaseCap: 1f,
            rightBaseCap: 1f,
            stretchCapLeft: 1.5f,
            stretchCapRight: 1.5f);

        Assert.InRange(overflow, 0.49f, 0.51f);
        Assert.Equal(1.5f, s.LeftFullness, precision: 4);
        Assert.Equal(1.5f, s.RightFullness, precision: 4);
    }

    [Fact]
    public void TickGrowth_ZeroFlow_NoChange()
    {
        var s = new LactationPoolState();
        s.SetFrom(0.3f, 0.7f, 0);
        float overflow = s.TickGrowth(0f, 0f, 1f, 1f, 1.5f, 1.5f);
        Assert.Equal(0f, overflow, precision: 5);
        Assert.Equal(0.3f, s.LeftFullness, precision: 5);
        Assert.Equal(0.7f, s.RightFullness, precision: 5);
    }

    [Fact]
    public void TickGrowth_ZeroBaseCap_AllFlowOverflows()
    {
        var s = new LactationPoolState();
        s.SetFrom(0f, 0f, 0);
        float overflow = s.TickGrowth(0.2f, 0.3f, leftBaseCap: 0f, rightBaseCap: 0f, stretchCapLeft: 0f, stretchCapRight: 0f);
        Assert.InRange(overflow, 0.49f, 0.51f);
        Assert.Equal(0f, s.LeftFullness, precision: 5);
        Assert.Equal(0f, s.RightFullness, precision: 5);
    }

    [Fact]
    public void TickGrowth_AsymmetricCaps_RespectsEachSideStretch()
    {
        var s = new LactationPoolState();
        s.SetFrom(left: 2f, right: 0.5f, ticksFull: 0);

        float overflow = s.TickGrowth(
            flowLeftPerTick: 1f,
            flowRightPerTick: 1f,
            leftBaseCap: 2f,
            rightBaseCap: 1f,
            stretchCapLeft: 2f,
            stretchCapRight: 1.2f);

        // 路线 A 左右独立：左已在 stretch 顶，多余 1.0 直接溢出；右独立先填基础 1 再撑至 1.2，溢出 0.3
        Assert.Equal(2f, s.LeftFullness, precision: 4);
        Assert.InRange(s.RightFullness, 1.19f, 1.21f);
        Assert.InRange(overflow, 1.29f, 1.31f);
    }

    [Fact]
    public void SetFrom_And_TotalFullness_ResetBoundaries()
    {
        var s = new LactationPoolState();
        s.SetFrom(0.4f, 0.6f, 12);
        Assert.Equal(1f, s.TotalFullness, precision: 5);
        Assert.Equal(12, s.TicksFullPool);

        s.SetFrom(0f, 0f, 0);
        Assert.Equal(0f, s.TotalFullness, precision: 5);
        Assert.Equal(0, s.TicksFullPool);
    }

    [Fact]
    public void SingleBreastTickGrowth_OverflowPastStretch()
    {
        var (newVal, overflow) = LactationPoolState.SingleBreastTickGrowth(
            currentFullness: 1.5f,
            flowPerTick: 0.25f,
            baseCap: 1f,
            stretchCap: 1.5f);
        Assert.Equal(1.5f, newVal, precision: 4);
        Assert.InRange(overflow, 0.24f, 0.26f);
    }
}
