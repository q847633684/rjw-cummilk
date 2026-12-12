namespace MilkCum.Milk.Data;

/// <summary>生理流速、生育系数和产后缓解的纯计算。无游戏运行态。</summary>
public static class LactationPhysiologyMath
{
    public const float PostpartumSeverityFloor = 0.001f;
    public const float FertilityFloor = 0.05f;
    public const float SimpleRanchMaintainedStage = 0.40f;
    public const float RealisticMaintainedStage = 0.05f;
    public const float SufficientEmptyRatio = 0.35f;
    public const float NonGentleWeaningBump = 0.05f;

    public static float PostpartumFlowMult(int lactationBirthTick, int nowTick)
    {
        if (lactationBirthTick < 0) return 1f;
        int elapsed = nowTick - lactationBirthTick;
        if (elapsed < 0) return 1f;
        if (elapsed < 60000) return 0.6f;
        if (elapsed < 180000) return 1.3f;
        return 1f;
    }

    public static float CircadianFlowMult(bool awake, int hour)
    {
        if (!awake) return 1.12f;
        if (hour >= 22 || hour < 6) return 1.06f;
        return 0.95f;
    }

    public static float BloodLossFlowMult(float severity)
    {
        if (severity <= 0.30f) return 1f;
        float t = (severity - 0.30f) / 0.70f;
        if (t < 0f) t = 0f;
        if (t > 1f) t = 1f;
        return 1f + (0.30f - 1f) * t;
    }

    public static float RemainingRatio(float remainingDays, float baselineDays)
    {
        float denom = baselineDays < 0.01f ? 0.01f : baselineDays;
        return Clamp01(remainingDays / denom);
    }

    public static float LactationFertilityFactor(
        bool realistic,
        bool maintained,
        float remainingRatio,
        float realisticMaintainedStage = RealisticMaintainedStage)
    {
        float suppressed = realistic ? realisticMaintainedStage : SimpleRanchMaintainedStage;
        if (maintained) return suppressed;
        return Lerp(1f, suppressed, Clamp01(remainingRatio));
    }

    public static float RjwLactationFertilityMultiplier(
        bool realistic,
        bool stageAlreadyApplied,
        bool maintained,
        float remainingRatio,
        float slider,
        float appliedStage,
        float realisticMaintainedStage = RealisticMaintainedStage)
    {
        slider = Clamp01(slider);
        if (realistic)
            return stageAlreadyApplied ? 1f : LactationFertilityFactor(true, maintained, remainingRatio, realisticMaintainedStage);

        if (stageAlreadyApplied)
        {
            if (maintained && appliedStage > 0.0001f && appliedStage * slider < FertilityFloor)
                return FertilityFloor / appliedStage;
            return slider;
        }

        float suppressed = slider * SimpleRanchMaintainedStage;
        if (suppressed < FertilityFloor) suppressed = FertilityFloor;
        if (maintained) return suppressed;
        return Lerp(slider, suppressed, Clamp01(remainingRatio));
    }

    public static float PostpartumSeverityAfterRelief(float severity)
    {
        float floor = severity < PostpartumSeverityFloor ? severity : PostpartumSeverityFloor;
        float next = severity - 0.05f;
        return next < floor ? floor : next;
    }

    public static bool ShouldRemovePostpartum(int ticksToDisappear) => ticksToDisappear <= 0;

    public static bool SessionReachedEmptying(float drainedRatio) => drainedRatio >= SufficientEmptyRatio;

    public static float WeaningFactorAfterRecovery(float factor, bool gentle)
    {
        if (gentle) return factor;
        float next = factor + NonGentleWeaningBump;
        return next > 1f ? 1f : next;
    }

    static float Clamp01(float value)
    {
        if (value < 0f) return 0f;
        if (value > 1f) return 1f;
        return value;
    }

    static float Lerp(float from, float to, float t) => from + (to - from) * t;
}
