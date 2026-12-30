using System;

namespace BodyFluid.Data;

/// <summary>
/// 4.2 单产主臻选窖藏与前奶/后奶分馏纯计算公式（零 RimWorld 运行时依赖）。
/// </summary>
public static class MilkAgingMath
{
    public const float MinExcellentQuality = 0.95f;
    public const float BaseAgingDays = 6f;
    public const float MinAgingDays = 5f;
    public const float MaxAgingDays = 7f;
    public const float MinIdealTempC = 6f;
    public const float MaxIdealTempC = 18f;
    public const float MinWorkTempC = 0f;
    public const float MaxWorkTempC = 32f;

    /// <summary>是否达到单产主臻选窖藏准入门槛（Excellent 品质 >= 0.95 且非空产主）。</summary>
    public static bool QualifiesForReserveAging(float stampedQuality, bool hasProducer)
    {
        if (!hasProducer || !float.IsFinite(stampedQuality)) return false;
        return stampedQuality >= MinExcellentQuality - 1e-4f;
    }

    /// <summary>后奶比例越高（hindmilkRatio ∈ [0,1]），熟成越快（5–7 天：纯前奶 7 天，中性 6 天，纯后奶 5 天）。</summary>
    public static float ComputeTargetAgingDays(float averageHindmilkRatio)
    {
        if (!float.IsFinite(averageHindmilkRatio) || averageHindmilkRatio < 0f)
            return BaseAgingDays;
        float r = Math.Clamp(averageHindmilkRatio, 0f, 1f);
        return MaxAgingDays - r * (MaxAgingDays - MinAgingDays);
    }

    /// <summary>恒温熟成速度倍率：通电温控恒定 1.0；断电时按环境温度衰减，超出 [0, 32]°C 暂停。</summary>
    public static float ComputeTemperatureSpeedFactor(bool isPowered, float ambientTempC)
    {
        if (isPowered) return 1f;
        if (!float.IsFinite(ambientTempC)) return 0f;
        if (ambientTempC < MinWorkTempC || ambientTempC > MaxWorkTempC) return 0f;
        if (ambientTempC >= MinIdealTempC && ambientTempC <= MaxIdealTempC) return 1f;
        if (ambientTempC < MinIdealTempC)
            return 0.25f + 0.75f * ((ambientTempC - MinWorkTempC) / (MinIdealTempC - MinWorkTempC));
        return 0.25f + 0.75f * ((MaxWorkTempC - ambientTempC) / (MaxWorkTempC - MaxIdealTempC));
    }

    /// <summary>追加装桶后按份数加权平均后奶比例（-1 按 0.5 中性计）。</summary>
    public static float BlendHindmilkRatio(int existingCount, float existingAvg, int addedCount, float addedRatio)
    {
        if (addedCount <= 0) return existingAvg;
        float normAdded = (!float.IsFinite(addedRatio) || addedRatio < 0f) ? 0.5f : Math.Clamp(addedRatio, 0f, 1f);
        if (existingCount <= 0) return normAdded;
        float normExisting = (!float.IsFinite(existingAvg) || existingAvg < 0f) ? 0.5f : Math.Clamp(existingAvg, 0f, 1f);
        return (normExisting * existingCount + normAdded * addedCount) / (existingCount + addedCount);
    }

    /// <summary>追加新奶后折算已完成的熟成进度，避免末尾塞入新奶瞬间白嫖熟成。</summary>
    public static float ScaleProgressOnAdd(float currentProgress, int existingCount, int addedCount)
    {
        if (existingCount <= 0 || addedCount <= 0 || !float.IsFinite(currentProgress)) return 0f;
        float clamped = Math.Clamp(currentProgress, 0f, 1f);
        return clamped * ((float)existingCount / (existingCount + addedCount));
    }

    /// <summary>计算单次 TickRare（或任意 deltaDays）推进的熟成进度增量。</summary>
    public static float AdvanceProgress(float currentProgress, float deltaDays, float targetAgingDays, float tempSpeedFactor)
    {
        if (!float.IsFinite(currentProgress)) currentProgress = 0f;
        if (deltaDays <= 0f || targetAgingDays <= 1e-4f || tempSpeedFactor <= 0f)
            return Math.Clamp(currentProgress, 0f, 1f);
        float next = currentProgress + (deltaDays * tempSpeedFactor) / targetAgingDays;
        return Math.Clamp(next, 0f, 1f);
    }

    /// <summary>计算熟成臻选品的品质值（恒定 >= 0.96，后奶越高越趋近 1.0）。</summary>
    public static float ComputeAgedQuality(float averageHindmilkRatio)
    {
        float r = (!float.IsFinite(averageHindmilkRatio) || averageHindmilkRatio < 0f) ? 0.5f : Math.Clamp(averageHindmilkRatio, 0f, 1f);
        return Math.Clamp(0.96f + 0.04f * r, 0.96f, 1f);
    }
}
