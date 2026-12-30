using System;

namespace BodyFluid.Data;

/// <summary>生物太极 · 活体谐振契约类型。</summary>
public enum DualContractKind : byte
{
    None = 0,
    MutualResonance = 1,
    TwinOrigin = 2,
    UnilateralExtract = 3,
}

/// <summary>阴阳稳态区间（-100 极阴 ~ 0 谐振平衡 ~ +100 极阳）。</summary>
public enum YinYangZone : byte
{
    YinStasis = 0,
    MildYin = 1,
    Equilibrium = 2,
    MildYang = 3,
    YangOverload = 4,
}

/// <summary>活体谐振五阶成长线（替代零散天数里程碑）。</summary>
public enum ResonanceTier : byte
{
    None = 0,
    InitialLink = 1,
    MeridianSync = 2,
    Equilibrium = 3,
    BioUnity = 4,
    FullUnion = 5,
}

/// <summary>五区完全同化解锁标志。</summary>
[Flags]
public enum OrificeMasteryFlags : byte
{
    None = 0,
    Breasts = 1 << 0,
    Genitals = 1 << 1,
    Urethra = 1 << 2,
    Mouth = 1 << 3,
    Anus = 1 << 4,
    All = Breasts | Genitals | Urethra | Mouth | Anus,
}

/// <summary>生物太极 · 活体谐振纯数学公式（无 Unity/RimWorld 依赖，供单测直接引用）。</summary>
public static class DualCultivationMath
{
    public const float MinYinYang = -100f;
    public const float MaxYinYang = 100f;
    public const float EquilibriumHalfWidth = 25f;
    public const float OverloadThreshold = 65f;
    public const float QiDeviationThreshold = 85f;

    public static float ClampYinYang(float value)
        => float.IsFinite(value) ? Math.Clamp(value, MinYinYang, MaxYinYang) : 0f;

    public static YinYangZone ClassifyZone(float yinYang)
    {
        if (!float.IsFinite(yinYang)) return YinYangZone.Equilibrium;
        if (yinYang <= -OverloadThreshold) return YinYangZone.YinStasis;
        if (yinYang < -EquilibriumHalfWidth) return YinYangZone.MildYin;
        if (yinYang <= EquilibriumHalfWidth) return YinYangZone.Equilibrium;
        if (yinYang < OverloadThreshold) return YinYangZone.MildYang;
        return YinYangZone.YangOverload;
    }

    public static float PullTowardZero(float cur, float step)
    {
        cur = ClampYinYang(cur);
        if (!float.IsFinite(step) || step <= 0f) return cur;
        if (Math.Abs(cur) <= step) return 0f;
        return cur > 0f ? cur - step : cur + step;
    }

    /// <summary>
    /// 计算吸收体液带来的阴阳值变化：
    /// 1 = 精液（阳极 +）；2 = 乳汁（阴极 -）；3 = 潮吹液（阴极 -）。
    /// 同源双生伴侣体液在朝 0 点调和方向上效率 ×2。
    /// </summary>
    public static float ComputeFluidYinYangDelta(
        float currentYinYang,
        int fluidKindCode,
        float absorbedMl,
        float qualityFactor = 1f,
        bool isTwinPartnerSource = false)
    {
        if (!float.IsFinite(absorbedMl) || absorbedMl <= 0f) return 0f;
        if (!float.IsFinite(currentYinYang)) currentYinYang = 0f;
        float q = float.IsFinite(qualityFactor) ? Math.Clamp(qualityFactor, 0.5f, 2.0f) : 1f;
        float delta = fluidKindCode switch
        {
            1 => 0.80f * absorbedMl * q,    // Cum -> +Yang (10 mL = +8)
            2 => -0.048f * absorbedMl * q,  // Milk -> -Yin (500 mL = -24)
            3 => -0.45f * absorbedMl * q,   // GirlCum -> -Yin (5 mL = -2.25)
            _ => 0f,
        };
        if (delta == 0f) return 0f;

        bool harmonizing = (currentYinYang > 0f && delta < 0f) || (currentYinYang < 0f && delta > 0f);
        if (isTwinPartnerSource && harmonizing)
            delta *= 2f;

        return Math.Clamp(delta, -25f, 25f);
    }

    /// <summary>计算谐振/同化推进速率倍率。</summary>
    public static float ComputeResonanceRateMult(
        YinYangZone zone,
        bool isTwinContract,
        bool inNursingSuite,
        int healedPiercings,
        bool hasUnhealedPiercing)
    {
        float mult = zone switch
        {
            YinYangZone.Equilibrium => 1.35f,
            YinYangZone.YinStasis or YinYangZone.YangOverload => 0.70f,
            _ => 1.0f,
        };
        if (isTwinContract) mult += 0.15f;
        if (inNursingSuite) mult += 0.20f;
        if (healedPiercings > 0) mult += 0.05f * Math.Min(3, healedPiercings);
        if (hasUnhealedPiercing) mult -= 0.10f;
        return Math.Clamp(mult, 0.5f, 2.5f);
    }

    /// <summary>晋升下一阶所需谐振经验；满阶返回 0。</summary>
    public static float NextTierXpRequired(ResonanceTier tier) => tier switch
    {
        ResonanceTier.InitialLink => 500f,
        ResonanceTier.MeridianSync => 1200f,
        ResonanceTier.Equilibrium => 2500f,
        ResonanceTier.BioUnity => 4500f,
        _ => 0f,
    };

    public static bool ShouldTriggerOverload(float yinYang)
        => float.IsFinite(yinYang) && Math.Abs(yinYang) >= QiDeviationThreshold;

    /// <summary>
    /// 自动阴阳调和方向偏置：
    /// 返回 +1 表示 A 应更多输出给 B；-1 表示 B 应更多输出给 A；0 表示均衡。
    /// </summary>
    public static int ComputeAutoHarmonizeBias(float yyA, float yyB)
    {
        if (!float.IsFinite(yyA) || !float.IsFinite(yyB)) return 0;
        float diff = yyA - yyB;
        if (Math.Abs(diff) < 10f) return 0;
        return diff > 0f ? 1 : -1;
    }

    /// <summary>互绑软管物理阴阳平衡传输：守恒移液（deltaA + deltaB == 0），温差不足 12 不传输。</summary>
    public static void ComputeHoseBalanceTransfer(float yinYangA, float yinYangB, out float deltaA, out float deltaB)
    {
        if (!float.IsFinite(yinYangA) || !float.IsFinite(yinYangB))
        {
            deltaA = 0f;
            deltaB = 0f;
            return;
        }
        float diff = yinYangA - yinYangB;
        if (Math.Abs(diff) < 12f)
        {
            deltaA = 0f;
            deltaB = 0f;
            return;
        }
        float step = Math.Clamp(Math.Abs(diff) * 0.08f, 0.5f, 3.5f);
        if (diff > 0f)
        {
            deltaA = -step;
            deltaB = step;
        }
        else
        {
            deltaA = step;
            deltaB = -step;
        }
    }

    public static int CountMasteredOrifices(OrificeMasteryFlags flags)
    {
        int count = 0;
        byte v = (byte)flags;
        for (int i = 0; i < 5; i++)
        {
            if ((v & (1 << i)) != 0) count++;
        }
        return count;
    }
}
