using System;
using MilkCum.Core.Constants;
using UnityEngine;

namespace MilkCum.Fluids.Shared.Data;

/// <summary>
/// 体液池状态（乳汁/精液共享）：单池进水与外写总量缩放等纯计算工具。
/// </summary>
public class FluidPoolState
{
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

    /// <summary>
    /// 将各 key 水位缩放到 <paramref name="targetTotal"/>，优先保留相对比例（虚拟左右分布）；
    /// 单侧触及 stretch 后，剩余量按「尚有空位侧」的当前份额再分配，避免只保总量却把奶全堆到已满侧、或清空后按容量重洗打乱分布。
    /// <paramref name="current"/> / <paramref name="stretchCaps"/> 等长；就地写入 <paramref name="current"/>。
    /// 当前总量 ≤ dust 时不做容量重分配（由调用方走空池路径）。
    /// </summary>
    public static void ScaleToTotalPreservingProportions(float[] current, float[] stretchCaps, float targetTotal)
    {
        if (current == null || stretchCaps == null || current.Length == 0)
            return;
        if (stretchCaps.Length != current.Length)
            throw new ArgumentException("stretchCaps length must match current.", nameof(stretchCaps));

        int n = current.Length;
        float sumStretch = 0f;
        float total = 0f;
        for (int i = 0; i < n; i++)
        {
            float cap = Mathf.Max(0f, stretchCaps[i]);
            stretchCaps[i] = cap;
            current[i] = Mathf.Clamp(current[i], 0f, cap);
            sumStretch += cap;
            total += current[i];
        }

        float target = Mathf.Clamp(targetTotal, 0f, sumStretch);
        if (total <= PoolModelConstants.FloatDustEpsilon)
            return;

        if (Mathf.Abs(target - total) <= PoolModelConstants.FloatDustEpsilon)
            return;

        float factor = target / total;
        for (int i = 0; i < n; i++)
            current[i] = Mathf.Min(stretchCaps[i], Mathf.Max(0f, current[i] * factor));

        float sum = 0f;
        for (int i = 0; i < n; i++)
            sum += current[i];

        // 撑大顶格吃掉的差额：按仍有空位的 key 之当前份额继续灌，保持「非空侧」相对权重，而不是改成容量均分。
        float remain = target - sum;
        if (remain > PoolModelConstants.FloatDustEpsilon)
        {
            const int maxPass = 8;
            for (int pass = 0; pass < maxPass && remain > PoolModelConstants.FloatDustEpsilon; pass++)
            {
                float weightSum = 0f;
                for (int i = 0; i < n; i++)
                {
                    if (stretchCaps[i] - current[i] > PoolModelConstants.FloatDustEpsilon)
                        weightSum += Mathf.Max(current[i], PoolModelConstants.FloatDustEpsilon);
                }
                if (weightSum <= PoolModelConstants.FloatDustEpsilon)
                {
                    // 全空但有空位（理论少见）：按空位均分剩余
                    float roomSum = 0f;
                    for (int i = 0; i < n; i++)
                        roomSum += Mathf.Max(0f, stretchCaps[i] - current[i]);
                    if (roomSum <= PoolModelConstants.FloatDustEpsilon)
                        break;
                    for (int i = 0; i < n; i++)
                    {
                        float room = Mathf.Max(0f, stretchCaps[i] - current[i]);
                        if (room <= 0f) continue;
                        float add = remain * (room / roomSum);
                        float take = Mathf.Min(room, add);
                        current[i] += take;
                    }
                    break;
                }

                float addedThisPass = 0f;
                for (int i = 0; i < n; i++)
                {
                    float room = stretchCaps[i] - current[i];
                    if (room <= PoolModelConstants.FloatDustEpsilon) continue;
                    float w = Mathf.Max(current[i], PoolModelConstants.FloatDustEpsilon);
                    float add = remain * (w / weightSum);
                    float take = Mathf.Min(room, add);
                    current[i] += take;
                    addedThisPass += take;
                }
                if (addedThisPass <= PoolModelConstants.FloatDustEpsilon)
                    break;
                remain -= addedThisPass;
            }
        }
        else if (remain < -PoolModelConstants.FloatDustEpsilon)
        {
            // 浮点略超：按正水位再缩一次
            float pos = 0f;
            for (int i = 0; i < n; i++)
                pos += current[i];
            if (pos > PoolModelConstants.FloatDustEpsilon)
            {
                float f2 = target / pos;
                for (int i = 0; i < n; i++)
                    current[i] = Mathf.Max(0f, current[i] * f2);
            }
        }
    }
}
