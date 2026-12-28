using System;

namespace MilkCum.Milk.Data;

/// <summary>数据驱动工具生物力学动画槽位（取代硬编码 XRayV2ThrustKind）。</summary>
public enum XRayToolAnimSlot : byte
{
    Vaginal = 0,
    Uterine = 1,
    Anal = 2,
    Urethral = 3,
    Mammary = 4,
    Oral = 5,
}

/// <summary>
/// <see cref="MilkCum.Milk.Defs.XRayToolAnimDef"/> 纯匹配、节律钳制与帧号计算（无 RimWorld/Unity 运行时依赖）。
/// </summary>
public static class XRayToolAnimMatchMath
{
    /// <summary>
    /// 计算工具动画速度倍率：暂停（&lt;= 0.001）返回 0，倍速时上限钳制在 maxCap（默认 1.4x，对应规范 3 倍速 ≤ 1.4x）。
    /// </summary>
    public static float ComputeClampedToolSpeedScale(float tickRateMultiplier, float maxCap = 1.4f)
    {
        if (tickRateMultiplier <= 0.001f)
            return 0f;
        float cap = maxCap < 0.1f ? 0.1f : maxCap;
        return tickRateMultiplier > cap ? cap : tickRateMultiplier;
    }

    /// <summary>
    /// 将归一化循环相位映射到帧索引。支持常规循环（24 帧）与对称往复 Ping-Pong（12 帧单程）及射精宫颈微搏动。
    /// </summary>
    public static int SelectToolFrameIndex(
        float cyclePhase01,
        bool ejaculating,
        int frameCount,
        bool pingPong = false,
        float ejacDwellMin01 = 0.44f,
        float ejacDwellMax01 = 0.56f)
    {
        if (frameCount <= 1)
            return 0;

        double u = cyclePhase01 - Math.Floor(cyclePhase01);
        if (u < 0.0) u = 0.0;
        if (u >= 1.0) u = 0.0;

        if (ejaculating)
        {
            float dMin = ejacDwellMin01 < 0f ? 0f : (ejacDwellMin01 > 1f ? 1f : ejacDwellMin01);
            float dMax = ejacDwellMax01 < dMin ? dMin : (ejacDwellMax01 > 1f ? 1f : ejacDwellMax01);
            double wave = 0.5 + 0.5 * Math.Sin(u * Math.PI * 4.0);
            double pos = dMin + (dMax - dMin) * wave;
            if (pingPong)
            {
                double tri = pos <= 0.5 ? pos * 2.0 : (1.0 - pos) * 2.0;
                int pIdx = (int)Math.Round(tri * (frameCount - 1));
                return pIdx < 0 ? 0 : (pIdx >= frameCount ? frameCount - 1 : pIdx);
            }
            int idx = (int)Math.Round(pos * (frameCount - 1));
            return idx < 0 ? 0 : (idx >= frameCount ? frameCount - 1 : idx);
        }

        if (pingPong)
        {
            double tri = u < 0.5 ? u * 2.0 : (1.0 - u) * 2.0;
            int idx = (int)Math.Round(tri * (frameCount - 1));
            return idx < 0 ? 0 : (idx >= frameCount ? frameCount - 1 : idx);
        }

        int frame = (int)Math.Floor(u * frameCount);
        return frame < 0 ? 0 : (frame >= frameCount ? frameCount - 1 : frame);
    }

    public static int ComputeToolSpecificityScore(
        bool hasJob,
        bool hasHediff,
        bool hasApparel,
        bool hasRjwTag,
        bool hasBuilding,
        int priority)
    {
        return (hasBuilding ? 35 : 0)
            + (hasJob ? 30 : 0)
            + (hasRjwTag ? 25 : 0)
            + (hasApparel ? 20 : 0)
            + (hasHediff ? 15 : 0)
            + priority;
    }
}
