using System;

namespace MilkCum.Milk.Data;

/// <summary>
/// 纯公式：基于 RJW 原生单侧乳房体积（mL）的储奶容量、软上限、重量估算、年龄衰减、移植磨合与乳腺天赋分级。
/// 无 Unity/Verse/RJW 依赖，供 MilkCum.Tests 链接单测。
/// </summary>
public static class BreastVolumeMath
{
    public const float DefaultMilkStorageRatio = 0.55f;
    public const float MinMilkStorageRatio = 0.25f;
    public const float MaxMilkStorageRatio = 1.20f;

    public const float SoftCapSingleBreastMl = 2500f;
    public const float MaxSingleSideMilkMl = 5000f;

    public const float TissueDensityNonLactating = 0.94f;
    public const float TissueDensityLactating = 0.96f;
    public const float MilkDensityGPerMl = 1.03f;

    public const float ReferenceSingleBreastVolumeMl = 535f;

    public const int TransplantAdaptationTicks = 180000;
    public const float TransplantStartFlowMult = 0.60f;
    public const float TransplantStartClogMult = 1.35f;

    public const float StdImmuneMastitisRiskMult = 0.70f;

    /// <summary>
    /// 单侧储奶容量（mL）：线性 v * Clamp(ratio, 0.25, 1.20)；超过 2500 mL 按平方根软收敛；最终钳至 5000 mL。
    /// </summary>
    public static float ComputeSingleSideStorageMl(float singleBreastVolumeMl, float storageRatio)
    {
        if (!float.IsFinite(singleBreastVolumeMl) || singleBreastVolumeMl <= 0f)
            return 0f;
        float ratio = float.IsFinite(storageRatio) ? storageRatio : DefaultMilkStorageRatio;
        if (ratio < MinMilkStorageRatio) ratio = MinMilkStorageRatio;
        else if (ratio > MaxMilkStorageRatio) ratio = MaxMilkStorageRatio;

        float raw = singleBreastVolumeMl * ratio;
        if (raw <= 0f) return 0f;
        if (raw > SoftCapSingleBreastMl)
            raw = SoftCapSingleBreastMl + MathF.Sqrt((raw - SoftCapSingleBreastMl) * 500f);
        return raw > MaxSingleSideMilkMl ? MaxSingleSideMilkMl : raw;
    }

    /// <summary>mL → 池单位（1 瓶 / 池单位 = 500 mL）。</summary>
    public static float MlToPoolUnits(float ml)
    {
        if (!float.IsFinite(ml) || ml <= 0f) return 0f;
        return ml / AnatomyRoutingMath.MilkBottleMl;
    }

    /// <summary>池单位 → mL（1 瓶 / 池单位 = 500 mL）。</summary>
    public static float PoolUnitsToMl(float units)
    {
        if (!float.IsFinite(units) || units <= 0f) return 0f;
        return units * AnatomyRoutingMath.MilkBottleMl;
    }

    /// <summary>单侧实时重量（g）= 组织体积 × 组织密度 + 奶量 × 1.03。</summary>
    public static float ComputeSingleSideWeightGrams(float singleTissueVolumeMl, float milkInSideMl, bool lactating)
    {
        float tissue = float.IsFinite(singleTissueVolumeMl) && singleTissueVolumeMl > 0f ? singleTissueVolumeMl : 0f;
        float milk = float.IsFinite(milkInSideMl) && milkInSideMl > 0f ? milkInSideMl : 0f;
        float density = lactating ? TissueDensityLactating : TissueDensityNonLactating;
        return tissue * density + milk * MilkDensityGPerMl;
    }

    /// <summary>RJW 原生年龄衰减因子（50 岁以上缓降）；免疫衰老时恒返回 1。</summary>
    public static float ComputeRjwAgeFactor(float humanScaledAge, bool immuneToAging)
    {
        if (immuneToAging) return 1f;
        if (!float.IsFinite(humanScaledAge) || humanScaledAge <= 0f) return 1f;
        float factor = 50f / MathF.Max(1f, humanScaledAge);
        return factor < 1f ? factor : 1f;
    }

    /// <summary>移植磨合进度 [0, 1]（满 180,000 ticks = 3 天为 1）。非移植恒为 1。</summary>
    public static float ComputeTransplantProgress01(bool isTransplant, int ageTicks)
    {
        if (!isTransplant) return 1f;
        if (ageTicks <= 0) return 0f;
        if (ageTicks >= TransplantAdaptationTicks) return 1f;
        return ageTicks / (float)TransplantAdaptationTicks;
    }

    /// <summary>移植磨合期流速倍率：0.60 → 1.00 线性。</summary>
    public static float ComputeTransplantFlowMult(bool isTransplant, int ageTicks)
    {
        if (!isTransplant) return 1f;
        float t = ComputeTransplantProgress01(true, ageTicks);
        return TransplantStartFlowMult + (1f - TransplantStartFlowMult) * t;
    }

    /// <summary>移植磨合期堵塞风险倍率：1.35 → 1.00 线性。</summary>
    public static float ComputeTransplantClogMult(bool isTransplant, int ageTicks)
    {
        if (!isTransplant) return 1f;
        float t = ComputeTransplantProgress01(true, ageTicks);
        return TransplantStartClogMult + (1f - TransplantStartClogMult) * t;
    }

    /// <summary>原版 addedPartProps.partEfficiency 流速倍率：非正/非有限返回 1，否则钳至 [0.5, 2.0]。</summary>
    public static float ComputePartEfficiencyFlowMult(float partEfficiency)
    {
        if (!float.IsFinite(partEfficiency) || partEfficiency <= 0f) return 1f;
        if (partEfficiency < 0.5f) return 0.5f;
        if (partEfficiency > 2.0f) return 2.0f;
        return partEfficiency;
    }

    /// <summary>RJW partFluidMultiplier 乳腺天赋分级：&lt; 0.88 → -1(偏弱)，&gt; 1.12 → 1(高产)，其余 0(常规)。</summary>
    public static int ClassifyFluidTalentTier(float partFluidMult)
    {
        if (!float.IsFinite(partFluidMult) || partFluidMult < 0f) return 0;
        if (partFluidMult < 0.88f) return -1;
        if (partFluidMult > 1.12f) return 1;
        return 0;
    }
}
