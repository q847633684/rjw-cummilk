namespace MilkCum.Milk.Data;

/// <summary>胸型特性容量加权聚合（纯计算，可单测）。</summary>
public static class BreastTraitAggregateMath
{
    /// <summary>按容量加权平均；权重全 0 时返回 fallback。</summary>
    public static float CapacityWeightedAverage(float[] capacities, float[] values, float fallback)
    {
        if (capacities == null || values == null || capacities.Length == 0 || capacities.Length != values.Length)
            return fallback;
        float sumW = 0f, sum = 0f;
        for (int i = 0; i < capacities.Length; i++)
        {
            float w = capacities[i];
            if (w <= 0f) continue;
            sumW += w;
            sum += w * values[i];
        }
        return sumW > 1e-5f ? sum / sumW : fallback;
    }

    /// <summary>
    /// 回吸收覆盖：仅对 override≥0 的项加权；若全无覆盖返回 -1（读全局设置）。
    /// </summary>
    public static float CapacityWeightedReabsorbOverride(float[] capacities, float[] overrides)
    {
        if (capacities == null || overrides == null || capacities.Length == 0 || capacities.Length != overrides.Length)
            return -1f;
        float sumW = 0f, sum = 0f;
        bool any = false;
        for (int i = 0; i < capacities.Length; i++)
        {
            if (overrides[i] < 0f) continue;
            float w = capacities[i];
            if (w <= 0f) continue;
            any = true;
            sumW += w;
            sum += w * overrides[i];
        }
        return any && sumW > 1e-5f ? sum / sumW : -1f;
    }

    /// <summary>视觉曲线在 stretchCap 硬顶处应达到蓄奶+撑大峰值（默认 0.28）。</summary>
    public static float ExpectedVisualDeltaAtStretchCap(float stretchCapFactor)
        => LactationPhysiologyMath.BreastVisualSeverityDelta(stretchCapFactor, stretchCapFactor);
}
