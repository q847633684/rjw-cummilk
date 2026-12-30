using UnityEngine;

namespace BodyFluid.Data;

/// <summary>单次排空一侧：先低热量/低质前奶，随侧内深度升高转后奶。见 gameplay foremilk/hindmilk。</summary>
public static class ForemilkHindmilkMath
{
    /// <summary>前奶段：相对当次基础质量的乘数（偏薄/低脂）。</summary>
    public const float ForeQualityScale = 0.78f;
    /// <summary>后奶段：在基础质量上的加算项（高脂/浓）。</summary>
    public const float HindQualityAdd = 0.06f;
    public const float HindQualityScale = 1.02f;

    /// <summary>排空深度 0~1：本次会话中该侧第 ord 件（0-based）相对会话初满度的位置。</summary>
    public static float Depth01(float sessionStartFullness, int emitOrdinalZeroBased)
    {
        if (!float.IsFinite(sessionStartFullness) || sessionStartFullness <= 1e-6f || emitOrdinalZeroBased < 0) return 0f;
        return Mathf.Clamp01((emitOrdinalZeroBased + 0.5f) / sessionStartFullness);
    }

    /// <summary>由深度调制已算好的基础奶质（含乳腺炎等），用于盖章与营养/市价系数。</summary>
    public static float ModulateQuality(float baseQuality, float depth01)
    {
        if (!float.IsFinite(baseQuality) || baseQuality < 0f) return -1f;
        depth01 = float.IsFinite(depth01) ? Mathf.Clamp01(depth01) : 0f;
        float fore = baseQuality * ForeQualityScale;
        float hind = Mathf.Min(1f, baseQuality * HindQualityScale + HindQualityAdd);
        return Mathf.Lerp(fore, hind, depth01);
    }

    /// <summary>与现有质量→营养/市价口径一致：0.5 + 0.5×质量。</summary>
    public static float NutritionAndValueFactor(float stampedQuality)
    {
        if (!float.IsFinite(stampedQuality) || stampedQuality < 0f) return 1f;
        return 0.5f + 0.5f * Mathf.Clamp01(stampedQuality);
    }
}