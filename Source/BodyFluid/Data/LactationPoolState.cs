using UnityEngine;

namespace BodyFluid.Data;

/// <summary>
/// 水池模型：双池状态与推进逻辑。不持有 Pawn，容量/流速由调用方传入；便于测试与 Comp 职责分离。
/// </summary>
public class LactationPoolState
{
    public float LeftFullness;
    public float RightFullness;
    public int TicksFullPool;

    public float TotalFullness => LeftFullness + RightFullness;

    public void SetFrom(float left, float right, int ticksFull)
    {
        LeftFullness = left;
        RightFullness = right;
        TicksFullPool = ticksFull;
    }

    /// <summary>
    /// 路线 A 左右独立双池进水：左右两池各自先填满基础容量再撑大至 stretchCap，超出部分独立溢出。返回本 tick 总溢出量。
    /// </summary>
    public float TickGrowth(float flowLeftPerTick, float flowRightPerTick,
        float leftBaseCap, float rightBaseCap, float stretchCapLeft, float stretchCapRight)
    {
        float overflow = TickGrowth(ref LeftFullness, ref RightFullness, flowLeftPerTick, flowRightPerTick,
            leftBaseCap, rightBaseCap, stretchCapLeft, stretchCapRight);
        return overflow;
    }

    /// <summary>
    /// 路线 A 左右独立双池进水：左右两池物理完全隔离，不再把一侧富余流速倒进对侧，
    /// 也不再等待对侧满基础容量才允许本侧撑大或溢漏。
    /// </summary>
    public static float TickGrowth(ref float leftFullness, ref float rightFullness,
        float flowLeftPerTick, float flowRightPerTick,
        float leftBaseCap, float rightBaseCap, float stretchCapLeft, float stretchCapRight,
        out float leakLeft, out float leakRight)
    {
        var (nextLeft, overflowLeft) = SingleBreastTickGrowth(leftFullness, flowLeftPerTick, leftBaseCap, stretchCapLeft);
        var (nextRight, overflowRight) = SingleBreastTickGrowth(rightFullness, flowRightPerTick, rightBaseCap, stretchCapRight);
        leftFullness = nextLeft;
        rightFullness = nextRight;
        leakLeft = Mathf.Max(0f, overflowLeft);
        leakRight = Mathf.Max(0f, overflowRight);
        return leakLeft + leakRight;
    }

    public static float TickGrowth(ref float leftFullness, ref float rightFullness,
        float flowLeftPerTick, float flowRightPerTick,
        float leftBaseCap, float rightBaseCap, float stretchCapLeft, float stretchCapRight)
        => TickGrowth(ref leftFullness, ref rightFullness, flowLeftPerTick, flowRightPerTick,
            leftBaseCap, rightBaseCap, stretchCapLeft, stretchCapRight, out _, out _);

    /// <summary>
    /// 排水后回缩：超出基础容量部分乘以 shrinkFactor（0~1），shrinkFactor 越小回缩越快；可含健康度系数。
    /// </summary>
    public void TickShrink(float leftBaseCap, float rightBaseCap, float shrinkFactor)
    {
        float factor = float.IsFinite(shrinkFactor) ? Mathf.Clamp01(shrinkFactor) : 1f;
        float leftBase = float.IsFinite(leftBaseCap) ? Mathf.Max(0f, leftBaseCap) : 0f;
        float rightBase = float.IsFinite(rightBaseCap) ? Mathf.Max(0f, rightBaseCap) : 0f;
        if (LeftFullness > leftBase)
            LeftFullness = leftBase + (LeftFullness - leftBase) * factor;
        if (RightFullness > rightBase)
            RightFullness = rightBase + (RightFullness - rightBase) * factor;
    }

    /// <summary>
    /// 更新连续满池 tick 计数：总水位 >= 阈值则累加 deltaTicks，否则置 0。
    /// </summary>
    public void UpdateFullPoolCounter(float fullThreshold, int deltaTicks)
    {
        TicksFullPool = NextTicksFullPool(TotalFullness, fullThreshold, TicksFullPool, deltaTicks);
    }

    /// <summary>连续满池计数：总水位达到阈值则累加，否则归零。</summary>
    public static int NextTicksFullPool(float totalFullness, float fullThreshold, int ticksFullPool, int deltaTicks)
    {
        if (totalFullness >= fullThreshold)
            return ticksFullPool + deltaTicks;
        return 0;
    }

    /// <summary>单乳池进水：当前水位 + 本 tick 流速，先填至 baseCap 再允许撑大至 stretchCap，超出部分溢出。返回 (新水位, 本 tick 溢出量)。</summary>
    public static (float newFullness, float overflow) SingleBreastTickGrowth(float currentFullness, float flowPerTick, float baseCap, float stretchCap)
    {
        if (!float.IsFinite(baseCap) || baseCap < 0f) baseCap = 0f;
        if (!float.IsFinite(stretchCap) || stretchCap < baseCap) stretchCap = baseCap;
        if (!float.IsFinite(currentFullness)) currentFullness = 0f;
        if (!float.IsFinite(flowPerTick) || flowPerTick < 0f) flowPerTick = 0f;

        currentFullness = Mathf.Clamp(currentFullness, 0f, stretchCap);
        float roomBase = Mathf.Max(0f, baseCap - currentFullness);
        float add = Mathf.Min(flowPerTick, roomBase);
        float remainder = flowPerTick - add;
        float newVal = currentFullness + add;
        float stretchRoom = Mathf.Max(0f, stretchCap - newVal);
        float addStretch = Mathf.Min(remainder, stretchRoom);
        float overflow = Mathf.Max(0f, flowPerTick - add - addStretch);
        return (newVal + addStretch, overflow);
    }
}
