using System;

namespace BodyFluid.Data;

/// <summary>便携泵 / 内置泵 3 挡运行强度。</summary>
public enum PumpIntensityTier : byte
{
    Gentle = 0,
    Basic = 1,
    Strong = 2
}

/// <summary>
/// 纯公式：泵三挡流速/喷乳/炎症/高潮间隔倍率与纳米衣形态收回安全守卫（零 RimWorld 运行时依赖，可单测）。
/// </summary>
public static class PumpIntensityMath
{
    public static float BreastFlowMultiplier(PumpIntensityTier tier) => tier switch
    {
        PumpIntensityTier.Gentle => 0.6f,
        PumpIntensityTier.Strong => 1.6f,
        _ => 1.0f
    };

    public static float BreastLetdownMultiplier(PumpIntensityTier tier) => tier switch
    {
        PumpIntensityTier.Gentle => 0.75f,
        PumpIntensityTier.Strong => 1.25f,
        _ => 1.0f
    };

    public static float BreastExtraInflammationPulse(PumpIntensityTier tier) => tier switch
    {
        PumpIntensityTier.Gentle => -0.002f,
        PumpIntensityTier.Strong => 0.008f,
        _ => 0f
    };

    public static float GenitalFlowMultiplier(PumpIntensityTier tier) => tier switch
    {
        PumpIntensityTier.Gentle => 0.6f,
        PumpIntensityTier.Strong => 1.5f,
        _ => 1.0f
    };

    public static float GenitalOrgasmIntervalHours(PumpIntensityTier tier, float normalHours, float forcedHours)
    {
        float safeNormal = float.IsFinite(normalHours) && normalHours > 0f ? normalHours : 1.0f;
        float safeForced = float.IsFinite(forcedHours) && forcedHours > 0f ? forcedHours : 0.5f;
        float raw = tier switch
        {
            PumpIntensityTier.Gentle => safeNormal * 1.5f,
            PumpIntensityTier.Strong => safeForced,
            _ => safeNormal
        };
        return raw < 0.1f ? 0.1f : raw;
    }

    public static bool IsStrongTier(PumpIntensityTier tier) => tier == PumpIntensityTier.Strong;

    /// <summary>
    /// 纳米衣形态变更守卫：只要任一身体部位仍上锁，禁止切到「收回 (None)」，杜绝借切衣型绕过部位锁。
    /// </summary>
    public static bool CanChangeNanoBodyForm(bool targetIsNone, bool anyBodyPartLocked, bool formLocked, bool byKeyholder)
    {
        if (targetIsNone && anyBodyPartLocked)
            return false;
        return byKeyholder || !formLocked;
    }
}
