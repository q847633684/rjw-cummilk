using System;

namespace MilkCum.Milk.Data;

/// <summary>
/// 纯公式：基于 RJW 原生阴茎/阴道/肛门尺寸的体积、重量、腔室动态容量、灌满临时撑大与抗感染/抗渗漏计算。
/// 无 Unity/Verse/RJW 依赖，供 MilkCum.Tests 链接单测。
/// </summary>
public static class RjwOrificeMath
{
    public const float ReferenceVaginaCanalMl = 134.8f; // RJW 标准人 14 cm × 11 cm 圆柱体积
    public const float ReferenceAnusGirthCm = 11.0f;
    public const float PenisTissueDensityGPerMl = 1.05f;

    public const float MinWombNonPregMl = 35f;
    public const float MaxWombNonPregMl = 600f;
    public const float MaxWombNonPregResizableMl = 800f;

    public const float MinRectumMl = 200f;
    public const float MaxRectumMl = 2500f;
    public const float MaxRectumResizableMl = 3000f;

    public const float StretchStartFill01 = 0.35f;
    public const float MaxGirthStretchBonus = 0.30f;
    public const float ResizableGirthStretchBonus = 0.40f;

    /// <summary>圆柱体积（mL/cm³）= (girth² / 4π) × length。</summary>
    public static float ComputeCylinderVolumeMl(float lengthCm, float girthCm)
    {
        if (!float.IsFinite(lengthCm) || !float.IsFinite(girthCm) || lengthCm <= 0f || girthCm <= 0f)
            return 0f;
        return (girthCm * girthCm / (4f * MathF.PI)) * lengthCm;
    }

    /// <summary>阴茎重量估算（g）= 圆柱体积 × 组织密度（默认 1.05 g/mL）。</summary>
    public static float ComputePenisWeightGrams(float lengthCm, float girthCm, float densityGPerMl = PenisTissueDensityGPerMl)
    {
        if (!float.IsFinite(densityGPerMl) || densityGPerMl <= 0f)
            densityGPerMl = PenisTissueDensityGPerMl;
        return ComputeCylinderVolumeMl(lengthCm, girthCm) * densityGPerMl;
    }

    /// <summary>动态子宫容量（mL）：按阴道静息长度/围度与体型、弹性标签计算非孕基数，再叠孕期二次曲线。</summary>
    public static float ComputeWombCapacityMl(
        float vaginaLengthCm,
        float vaginaGirthCm,
        float bodySize,
        float pregnancyProgress01,
        bool hasResizableOrDeep)
    {
        float body = ClampBodySize(bodySize);
        float canalMl = ComputeCylinderVolumeMl(vaginaLengthCm, vaginaGirthCm);
        float nonPreg;
        if (canalMl > 0f)
            nonPreg = Clamp(100f * MathF.Pow(canalMl / ReferenceVaginaCanalMl, 0.70f), MinWombNonPregMl, MaxWombNonPregMl);
        else
            nonPreg = Clamp(AnatomyRoutingMath.UterusNonPregnantMaxMl * body, MinWombNonPregMl, MaxWombNonPregMl);

        if (hasResizableOrDeep)
            nonPreg = MathF.Min(MaxWombNonPregResizableMl, nonPreg * 1.35f);

        if (!float.IsFinite(pregnancyProgress01) || pregnancyProgress01 <= 0f)
            return nonPreg;

        float p = pregnancyProgress01 > 1f ? 1f : pregnancyProgress01;
        float fullTerm = MathF.Max(nonPreg, AnatomyRoutingMath.UterusPregnancyMaxMl * body * (hasResizableOrDeep ? 1.25f : 1f));
        return nonPreg + (fullTerm - nonPreg) * p * p;
    }

    /// <summary>动态直肠容量（mL）：按肛门静息围度与体型、弹性标签缩放。</summary>
    public static float ComputeRectumCapacityMl(float anusGirthCm, float bodySize, bool hasResizableOrDeep)
    {
        float body = ClampBodySize(bodySize);
        float raw;
        if (float.IsFinite(anusGirthCm) && anusGirthCm > 0f)
            raw = Clamp(AnatomyRoutingMath.RectumMaxMl * MathF.Pow(anusGirthCm / ReferenceAnusGirthCm, 1.15f), MinRectumMl, MaxRectumMl);
        else
            raw = Clamp(AnatomyRoutingMath.RectumMaxMl * body, MinRectumMl, MaxRectumMl);

        if (hasResizableOrDeep)
            raw = MathF.Min(MaxRectumResizableMl, raw * 1.35f);
        return raw;
    }

    /// <summary>动态膀胱容量（mL）= 1000 × Clamp(BodySize, 0.3, 3.0)。</summary>
    public static float ComputeBladderCapacityMl(float bodySize)
        => AnatomyRoutingMath.BladderMaxMl * ClampBodySize(bodySize);

    /// <summary>腔室灌满时对 RJW 静息围度的可逆撑大倍率。</summary>
    public static float ComputeOrificeStretchGirthMultiplier(float fill01, bool resizable)
    {
        if (!float.IsFinite(fill01) || fill01 <= StretchStartFill01)
            return 1f;
        float t = Clamp((fill01 - StretchStartFill01) / (1f - StretchStartFill01), 0f, 1f);
        float bonus = resizable ? ResizableGirthStretchBonus : MaxGirthStretchBonus;
        return 1f + bonus * t;
    }

    /// <summary>器官感染风险倍率：高科技义体 0；STDImmune 0.70；其余 1.0。</summary>
    public static float ComputeInfectionRiskMult(bool isHighTechArtificial, bool hasStdImmune)
    {
        if (isHighTechArtificial) return 0f;
        if (hasStdImmune) return BreastVolumeMath.StdImmuneMastitisRiskMult;
        return 1f;
    }

    /// <summary>腔室渗漏速率倍率：Resizable/Deep 0.70；Loose 1.25；Tight 0.85；其余 1.0。</summary>
    public static float ComputeLeakRateMult(bool hasResizable, bool hasDeep, bool hasTight, bool hasLoose = false)
    {
        if (hasResizable || hasDeep) return 0.70f;
        if (hasLoose) return 1.25f;
        if (hasTight) return 0.85f;
        return 1f;
    }

    /// <summary>腔室灌注/引流流速倍率：Loose +20%。</summary>
    public static float ComputeChamberFlowSpeedMult(bool hasLoose) => hasLoose ? 1.20f : 1f;

    /// <summary>RJW raceSexDrive 倍率（非有限/≤0 返回 1，否则钳至 [0.70, 1.50]）。</summary>
    public static float ComputeRaceSexDriveMult(float raceSexDrive)
    {
        if (!float.IsFinite(raceSexDrive) || raceSexDrive <= 0f) return 1f;
        return Clamp(raceSexDrive, 0.70f, 1.50f);
    }

    /// <summary>便携生殖器泵刺激速度倍率：raceSexDrive × Multiple/Prehensile(1.25×) × 饥渴(1.15×)。</summary>
    public static float ComputeGenitalPumpStimMult(float raceSexDrive, bool hasMultipleOrPrehensile, float needSexCurLevel)
    {
        float mult = ComputeRaceSexDriveMult(raceSexDrive);
        if (hasMultipleOrPrehensile) mult *= 1.25f;
        if (float.IsFinite(needSexCurLevel) && needSexCurLevel >= 0f && needSexCurLevel < 0.25f)
            mult *= 1.15f;
        return mult;
    }

    /// <summary>RJW FeelingBroken 对乳胶同化速率的增益（最高 +35%）。</summary>
    public static float ComputeFeelingBrokenAssimMult(float brokenSeverity)
    {
        if (!float.IsFinite(brokenSeverity) || brokenSeverity <= 0f) return 1f;
        return 1f + 0.35f * Clamp(brokenSeverity, 0f, 1f);
    }

    /// <summary>RJW FeelingBroken 对高灌注不适抗拒的削弱（最高 -50%）。</summary>
    public static float ComputeFeelingBrokenResistMult(float brokenSeverity)
    {
        if (!float.IsFinite(brokenSeverity) || brokenSeverity <= 0f) return 1f;
        return 1f - 0.50f * Clamp(brokenSeverity, 0f, 1f);
    }

    /// <summary>原版新陈代谢能力缩放（腔室吸收与产奶效率）：非有限/≤0 返回 1，钳至 [0.60, 1.40]。</summary>
    public static float ComputeMetabolismScale(float metabolismLevel)
    {
        if (!float.IsFinite(metabolismLevel) || metabolismLevel <= 0f) return 1f;
        return Clamp(metabolismLevel, 0.60f, 1.40f);
    }

    /// <summary>外部扩张/松弛 Hediff（如 rjw-elt-stretching）提供的弹性腔室容量倍率（最高 +25%）。</summary>
    public static float ComputeExternalStretchCapacityMult(float stretchSeverity)
    {
        if (!float.IsFinite(stretchSeverity) || stretchSeverity <= 0f) return 1f;
        return 1f + 0.25f * Clamp(stretchSeverity, 0f, 1f);
    }

    /// <summary>原版肾脏过滤能力缩放（膀胱产尿/引流速度）：非有限/≤0 返回 1，钳至 [0.50, 1.50]。</summary>
    public static float ComputeBloodFiltrationScale(float filtrationLevel)
    {
        if (!float.IsFinite(filtrationLevel) || filtrationLevel <= 0f) return 1f;
        return Clamp(filtrationLevel, 0.50f, 1.50f);
    }

    /// <summary>史莱姆种族三腔室容量倍率。</summary>
    public static float ComputeSlimeChamberCapacityMult(bool isSlime) => isSlime ? 1.50f : 1f;

    static float ClampBodySize(float bodySize)
    {
        if (!float.IsFinite(bodySize) || bodySize <= 0f) return 1f;
        return Clamp(bodySize, 0.3f, 3.0f);
    }

    static float Clamp(float value, float min, float max)
        => value < min ? min : (value > max ? max : value);
}
