namespace BodyFluid.Data;

/// <summary>生理流速、生育系数和产后缓解的纯计算。无游戏运行态。</summary>
public static class LactationPhysiologyMath
{
    public const float PostpartumSeverityFloor = 0.001f;
    public const float FertilityFloor = 0.05f;
    public const float SimpleRanchMaintainedStage = 0.40f;
    public const float RealisticMaintainedStage = 0.05f;
    public const float SufficientEmptyRatio = 0.35f;
    /// <summary>停药大池期：更难算「排干净」。</summary>
    public const float WithdrawalSufficientEmptyRatio = 0.50f;
    /// <summary>停药大池期：同一次抽只能带走这么多（余量粘在池里）。</summary>
    public const float WithdrawalDrainEfficiency = 0.85f;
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

    /// <summary>成瘾品/宿醉：仅压流速，不重复扣奶质。</summary>
    public static float DepressantFlowMult(bool active) => active ? 0.82f : 1f;

    /// <summary>仅营养不良（Hediff）压流速；普通饥饿不降产。</summary>
    public static float MalnutritionFlowMult(float malnutritionSeverity)
    {
        if (!float.IsFinite(malnutritionSeverity) || malnutritionSeverity <= 0.01f) return 1f;
        float t = malnutritionSeverity;
        if (t > 1f) t = 1f;
        return Lerp(1f, 0.72f, t);
    }

    /// <summary>经产：第 2 胎起略抬流速；初产 1.0。</summary>
    public static float ParityFlowMult(int completedBirths)
    {
        if (completedBirths <= 1) return 1f;
        return MathfClamp01Lerp(1f, 1.08f, (completedBirths - 1) / 4f);
    }

    /// <summary>经产：略扩有效容量乘子（与适应度分开）。</summary>
    public static float ParityCapacityMult(int completedBirths)
    {
        if (completedBirths <= 1) return 1f;
        return MathfClamp01Lerp(1f, 1.06f, (completedBirths - 1) / 4f);
    }

    /// <summary>本胎多胎：分娩事件一档产量加成，不与适应度叠两次。</summary>
    public static float MultiplexYieldMult(int babiesThisBirth)
    {
        if (babiesThisBirth <= 1) return 1f;
        return 1f + 0.06f * (babiesThisBirth - 1);
    }

    static float MathfClamp01Lerp(float from, float to, float t)
    {
        if (t < 0f) t = 0f;
        if (t > 1f) t = 1f;
        return from + (to - from) * t;
    }

    public static float CircadianFlowMult(bool awake, int hour)
    {
        if (!awake) return 1.12f;
        if (hour >= 22 || hour < 6) return 1.06f;
        return 0.95f;
    }

    public static float BloodLossFlowMult(float severity)
    {
        if (!float.IsFinite(severity) || severity <= 0.30f) return 1f;
        float t = (severity - 0.30f) / 0.70f;
        if (t < 0f) t = 0f;
        if (t > 1f) t = 1f;
        return 1f + (0.30f - 1f) * t;
    }

    public static float RemainingRatio(float remainingDays, float baselineDays)
    {
        if (!float.IsFinite(remainingDays) || !float.IsFinite(baselineDays)) return 0f;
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

    public static bool SessionReachedEmptying(float drainedRatio, bool postDrugWithdrawal = false)
        => drainedRatio >= (postDrugWithdrawal ? WithdrawalSufficientEmptyRatio : SufficientEmptyRatio);

    public static float ApplyWithdrawalDrainEfficiency(float want, bool postDrugWithdrawal)
        => postDrugWithdrawal && want > 0f ? want * WithdrawalDrainEfficiency : want;

    public static float WeaningFactorAfterRecovery(float factor, bool gentle)
    {
        if (gentle) return factor;
        float next = factor + NonGentleWeaningBump;
        return next > 1f ? 1f : next;
    }

    /// <summary>胀满发情：相对撑大顶的 P∈[0.5,1] 映射为每日 Need_Sex 降幅（正值表示应减去的量）。</summary>
    public static float HighPressureLustDecayPerDay(float pressureVsStretch)
    {
        if (!float.IsFinite(pressureVsStretch) || pressureVsStretch < 0.5f) return 0f;
        float t = InverseLerp(0.5f, 1f, pressureVsStretch);
        if (t > 1f) t = 1f;
        return Lerp(0f, 0.06f, t);
    }

    /// <summary>环境温度 / 温水浴对喷乳反射刺激的系数。</summary>
    public static float AmbientTempLetdownMult(float tempC, bool inWarmBath)
    {
        if (inWarmBath) return 1.18f;
        if (!float.IsFinite(tempC)) return 1.0f;
        if (tempC < 5f) return Lerp(0.78f, 1.0f, Clamp01((tempC + 15f) / 20f));
        if (tempC >= 26f && tempC <= 40f) return Lerp(1.0f, 1.12f, Clamp01((tempC - 26f) / 10f));
        if (tempC > 40f && tempC <= 45f) return 1.12f;
        if (tempC > 45f) return Lerp(1.12f, 0.94f, Clamp01((tempC - 45f) / 15f));
        return 1.0f;
    }

    static float Clamp01(float value)
    {
        if (!float.IsFinite(value) || value < 0f) return 0f;
        if (value > 1f) return 1f;
        return value;
    }

    static float Lerp(float from, float to, float t) => from + (to - from) * t;

    static float InverseLerp(float from, float to, float value)
    {
        if (to <= from) return value >= to ? 1f : 0f;
        float t = (value - from) / (to - from);
        return Clamp01(t);
    }
}