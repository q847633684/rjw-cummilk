namespace MilkCum.Milk.Data;

/// <summary>
/// L 衰减与补药校正的纯公式（无 Pawn/游戏运行态）。常量默认值与 <c>PoolModelConstants</c> 对齐。
/// </summary>
public static class LactationAmountMath
{
    public const float DefaultNegativeFeedbackK = 0.01f;
    public const float DefaultLactationEndEpsilon = 1E-5f;
    public const float DefaultDoseToLFactor = 1f;

    /// <summary>每日衰减 D = a + k×L；a≤0 则 0。</summary>
    public static float DailyDecay(float lactationAmount, float a, float k = DefaultNegativeFeedbackK)
        => a <= 0f ? 0f : a + k * lactationAmount;

    /// <summary>一步衰减后的 L（stepDays 为游戏日比例）；低于 ε 置 0。</summary>
    public static float ApplyDecayStep(
        float currentL,
        float dailyDecay,
        float stepDays,
        float endEpsilon = DefaultLactationEndEpsilon)
    {
        float next = currentL - dailyDecay * stepDays;
        if (next < 0f) next = 0f;
        return next < endEpsilon ? 0f : next;
    }

    /// <summary>补药目标 Δs 相对已并入 severity 的校正量。</summary>
    public static float DrugCorrectionDeltaS(float targetDeltaS, float actualMergedSeverity)
        => targetDeltaS - actualMergedSeverity;

    /// <summary>L += deltaSeverity × C_dose，结果不低于 floor（且不低于 0）。</summary>
    public static float ApplyDrugDelta(
        float currentL,
        float deltaSeverity,
        float doseToLFactor = DefaultDoseToLFactor,
        float floor = 0f)
    {
        float next = currentL + deltaSeverity * doseToLFactor;
        if (next < 0f) next = 0f;
        return next < floor ? floor : next;
    }

    /// <summary>
    /// 合并后校正到目标 Δs：先按 actualMerged 进水，再加 (target−actual) 校正；
    /// 最终 L 不低于补药前 lBefore。
    /// </summary>
    public static float ApplyDrugMergeCorrection(
        float lBefore,
        float actualMergedSeverity,
        float targetDeltaS,
        float doseToLFactor = DefaultDoseToLFactor)
    {
        float afterMerge = ApplyDrugDelta(lBefore, actualMergedSeverity, doseToLFactor, floor: 0f);
        float correction = DrugCorrectionDeltaS(targetDeltaS, actualMergedSeverity);
        return ApplyDrugDelta(afterMerge, correction, doseToLFactor, floor: lBefore);
    }
}
