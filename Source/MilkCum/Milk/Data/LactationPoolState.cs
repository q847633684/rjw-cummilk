using UnityEngine;

namespace MilkCum.Milk.Data;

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
    /// 双池进水：先填满两侧基础容量；仅当两侧都满（≥基础容量）后才允许撑大（至 stretchCap），超出部分溢出。返回本 tick 溢出量。
    /// </summary>
    public float TickGrowth(float flowLeftPerTick, float flowRightPerTick,
        float leftBaseCap, float rightBaseCap, float stretchCapLeft, float stretchCapRight)
    {
        float overflow = TickGrowth(ref LeftFullness, ref RightFullness, flowLeftPerTick, flowRightPerTick,
            leftBaseCap, rightBaseCap, stretchCapLeft, stretchCapRight);
        return overflow;
    }

    /// <summary>无状态双池进水。结果写回 left/right，返回本步溢出量。</summary>
    public static float TickGrowth(ref float leftFullness, ref float rightFullness,
        float flowLeftPerTick, float flowRightPerTick,
        float leftBaseCap, float rightBaseCap, float stretchCapLeft, float stretchCapRight,
        out float leakLeft, out float leakRight)
    {
        leftFullness = Mathf.Clamp(leftFullness, 0f, stretchCapLeft);
        rightFullness = Mathf.Clamp(rightFullness, 0f, stretchCapRight);

        float roomLeftBase = Mathf.Max(0f, leftBaseCap - leftFullness);
        float roomRightBase = Mathf.Max(0f, rightBaseCap - rightFullness);

        float addLeft;
        float addRight;

        // 阶段一：只填到基础容量（可把一侧满后富余的流速加到另一侧）
        if (roomLeftBase <= 0f && roomRightBase <= 0f)
        {
            addLeft = 0f;
            addRight = 0f;
        }
        else if (roomLeftBase <= 0f)
        {
            addLeft = 0f;
            addRight = Mathf.Min(flowLeftPerTick + flowRightPerTick, roomRightBase);
        }
        else if (roomRightBase <= 0f)
        {
            addLeft = Mathf.Min(flowLeftPerTick + flowRightPerTick, roomLeftBase);
            addRight = 0f;
        }
        else
        {
            float totalFlow = flowLeftPerTick + flowRightPerTick;
            addLeft = Mathf.Min(flowLeftPerTick, roomLeftBase);
            addRight = Mathf.Min(flowRightPerTick, roomRightBase);
            float remainder = totalFlow - addLeft - addRight;
            if (remainder > 1E-6f)
            {
                float roomLeftRemain = roomLeftBase - addLeft;
                float roomRightRemain = roomRightBase - addRight;
                float roomTotal = roomLeftRemain + roomRightRemain;
                if (roomTotal > 1E-6f)
                {
                    float fracLeft = roomLeftRemain / roomTotal;
                    float addLeftRemainder = Mathf.Min(remainder * fracLeft, roomLeftRemain);
                    float addRightRemainder = Mathf.Min(remainder - addLeftRemainder, roomRightRemain);
                    addLeft += addLeftRemainder;
                    addRight += addRightRemainder;
                }
                else if (roomLeftRemain > 1E-6f)
                    addLeft += Mathf.Min(remainder, roomLeftRemain);
                else if (roomRightRemain > 1E-6f)
                    addRight += Mathf.Min(remainder, roomRightRemain);
            }
        }

        float remainderAfterBase = flowLeftPerTick + flowRightPerTick - addLeft - addRight;
        float newLeft = leftFullness + addLeft;
        float newRight = rightFullness + addRight;

        // 阶段二：本 tick 填完基础后两侧均达基础容量才允许撑大（用 new*，避免同 tick 跨基础时误溢）
        const float eps = 1E-5f;
        bool bothAtBase = newLeft >= leftBaseCap - eps && newRight >= rightBaseCap - eps;
        if (remainderAfterBase > 1E-6f && bothAtBase)
        {
            float stretchRoomLeft = Mathf.Max(0f, stretchCapLeft - newLeft);
            float stretchRoomRight = Mathf.Max(0f, stretchCapRight - newRight);
            float stretchRoomTotal = stretchRoomLeft + stretchRoomRight;
            if (stretchRoomTotal > 1E-6f)
            {
                float toAddStretch = Mathf.Min(remainderAfterBase, stretchRoomTotal);
                float addLeftStretch = Mathf.Min(toAddStretch * (stretchRoomLeft / stretchRoomTotal), stretchRoomLeft);
                float addRightStretch = Mathf.Min(toAddStretch - addLeftStretch, stretchRoomRight);
                addLeft += addLeftStretch;
                addRight += addRightStretch;
            }
        }

        float overflowTotal = flowLeftPerTick + flowRightPerTick - addLeft - addRight;
        leftFullness += addLeft;
        rightFullness += addRight;
        leakLeft = Mathf.Max(0f, flowLeftPerTick - addLeft);
        leakRight = Mathf.Max(0f, flowRightPerTick - addRight);
        return Mathf.Max(0f, overflowTotal);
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
        if (LeftFullness > leftBaseCap)
            LeftFullness = leftBaseCap + (LeftFullness - leftBaseCap) * shrinkFactor;
        if (RightFullness > rightBaseCap)
            RightFullness = rightBaseCap + (RightFullness - rightBaseCap) * shrinkFactor;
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
        currentFullness = Mathf.Clamp(currentFullness, 0f, stretchCap);
        float roomBase = Mathf.Max(0f, baseCap - currentFullness);
        float add = Mathf.Min(flowPerTick, roomBase);
        float remainder = flowPerTick - add;
        float newVal = currentFullness + add;
        float stretchRoom = Mathf.Max(0f, stretchCap - newVal);
        float addStretch = Mathf.Min(remainder, stretchRoom);
        float overflow = flowPerTick - add - addStretch;
        return (newVal + addStretch, overflow);
    }
}
