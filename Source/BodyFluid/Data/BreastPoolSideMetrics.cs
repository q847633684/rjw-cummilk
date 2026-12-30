using UnityEngine;

namespace BodyFluid.Data;

/// <summary>双池左右聚合容量与舒适满口径（更满侧满度÷该侧基础容量）。</summary>
public static partial class BreastPoolSideMetrics
{
    public const float ComfortFillLine = 0.95f;

    public static float SideComfortRatio(float fullness, float baseCap)
    {
        if (!float.IsFinite(fullness) || !float.IsFinite(baseCap) || baseCap < 1e-4f) return 0f;
        return Mathf.Max(0f, fullness) / baseCap;
    }

    public static float PeakSideComfortRatio(float leftFull, float rightFull, float leftCap, float rightCap)
        => Mathf.Max(SideComfortRatio(leftFull, leftCap), SideComfortRatio(rightFull, rightCap));

    public static bool AnySideAtOrAboveComfortLine(float leftFull, float rightFull, float leftCap, float rightCap, float line = ComfortFillLine)
    {
        if (!float.IsFinite(line)) return false;
        if (float.IsFinite(leftCap) && leftCap > 1e-4f && SideComfortRatio(leftFull, leftCap) >= line) return true;
        if (float.IsFinite(rightCap) && rightCap > 1e-4f && SideComfortRatio(rightFull, rightCap) >= line) return true;
        return false;
    }

    /// <summary>连续满池 tick：达线累加；回落时任一侧仍高于舒适线则保留计数（滞后不清零）。</summary>
    public static int NextTicksFullPoolPeakSide(float leftFull, float rightFull, float leftCap, float rightCap,
        int ticksFullPool, int deltaTicks, float comfortLine = ComfortFillLine)
    {
        if (!float.IsFinite(comfortLine)) return 0;
        float peak = PeakSideComfortRatio(leftFull, rightFull, leftCap, rightCap);
        if (peak >= comfortLine)
            return ticksFullPool + deltaTicks;
        if (ticksFullPool > 0 && AnySideAtOrAboveComfortLine(leftFull, rightFull, leftCap, rightCap, comfortLine))
            return ticksFullPool;
        return 0;
    }
}
