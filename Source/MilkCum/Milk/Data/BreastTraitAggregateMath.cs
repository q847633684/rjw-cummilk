namespace MilkCum.Milk.Data;

/// <summary>胸型特性容量加权聚合（纯计算，可单测）。</summary>
public static class BreastTraitAggregateMath
{
    /// <summary>容量加权累加。运行时逐条加入，避免为聚合再分配数组。</summary>
    public struct WeightedAcc
    {
        public float SumW;
        public float Sum;

        public void Add(float capacity, float value)
        {
            if (capacity <= 0f) return;
            SumW += capacity;
            Sum += capacity * value;
        }

        public float Average(float fallback)
            => SumW > 1e-5f ? Sum / SumW : fallback;
    }

    /// <summary>按容量加权平均；权重全 0 时返回 fallback。</summary>
    public static float CapacityWeightedAverage(float[] capacities, float[] values, float fallback)
    {
        if (capacities == null || values == null || capacities.Length == 0 || capacities.Length != values.Length)
            return fallback;
        var acc = new WeightedAcc();
        for (int i = 0; i < capacities.Length; i++)
            acc.Add(capacities[i], values[i]);
        return acc.Average(fallback);
    }

    /// <summary>
    /// 回吸收覆盖：override≥0 用自身值，其余用 fallback，按容量加权。
    /// 若没有任何覆盖项，返回 -1（读全局设置）。
    /// </summary>
    public static float CapacityWeightedReabsorbOverride(float[] capacities, float[] overrides, float fallback = 0f)
    {
        if (capacities == null || overrides == null || capacities.Length == 0 || capacities.Length != overrides.Length)
            return -1f;
        float sumW = 0f, sum = 0f;
        bool any = false;
        for (int i = 0; i < capacities.Length; i++)
        {
            float w = capacities[i];
            if (w <= 0f) continue;
            float v = overrides[i];
            if (v >= 0f) any = true;
            else v = fallback;
            sumW += w;
            sum += w * v;
        }
        return any && sumW > 1e-5f ? sum / sumW : -1f;
    }

    /// <summary>胀痛：允许项的容量占比达到一半才挂全身胀满。</summary>
    public static bool CapacityWeightedAllow(float[] capacities, bool[] allowed)
    {
        if (capacities == null || allowed == null || capacities.Length == 0 || capacities.Length != allowed.Length)
            return true;
        float sumW = 0f, allowW = 0f;
        for (int i = 0; i < capacities.Length; i++)
        {
            float w = capacities[i];
            if (w <= 0f) continue;
            sumW += w;
            if (allowed[i]) allowW += w;
        }
        if (sumW <= 1e-5f) return true;
        return allowW / sumW >= 0.5f;
    }

    /// <summary>视觉曲线在 stretchCap 硬顶处应达到蓄奶+撑大峰值（默认 0.28）。</summary>
    public static float ExpectedVisualDeltaAtStretchCap(float stretchCapFactor)
        => LactationPhysiologyMath.BreastVisualSeverityDelta(stretchCapFactor, stretchCapFactor);
}
