namespace MilkCum.Milk.Data;

/// <summary>
/// 胸型不可变特性快照。由 <c>MilkCum.RJW.RJWBreastTypeProfile</c> 按 defName / 关键字 / 可选 DefModExtension 解析。
/// </summary>
public readonly struct BreastTraitProfile
{
    public readonly bool ExcludeFromMilkPool;
    public readonly bool ImmuneToMastitis;
    public readonly bool ImmuneToClog;
    /// <summary>false = 机械/远古结构无胀痛 hediff。</summary>
    public readonly bool AllowEngorgedHediff;
    /// <summary>true = 硬顶停流且不产溢奶污物。</summary>
    public readonly bool AutoStopWithoutOverflow;
    /// <summary>默认 1.2；Slime 1.5。</summary>
    public readonly float StretchCapFactor;
    /// <summary>默认 1；Udder 0.55；ImmuneToClog 时按 0 处理。</summary>
    public readonly float ClogGainMult;
    /// <summary>默认 1；Udder 1.2。</summary>
    public readonly float GatherSpeedMult;
    /// <summary>默认 1；Hydraulic 1.6。</summary>
    public readonly float OverflowSensitivity;
    /// <summary>&lt;0 读全局设置；Archotech 1.0。</summary>
    public readonly float ReabsorbEfficiencyOverride;
    /// <summary>默认 0；Bionic 0.65；Archotech 1。</summary>
    public readonly float MinQualityFloor;
    /// <summary>默认 1；Hydraulic 0.55；Bionic 0.85；Archotech 1。</summary>
    public readonly float MaxQualityCap;
    /// <summary>默认 1；Demon 1.6。</summary>
    public readonly float LustCatalystMult;
    /// <summary>默认 1；RJW STDImmune 0.70。</summary>
    public readonly float MastitisRiskMult;

    public BreastTraitProfile(
        bool excludeFromMilkPool = false,
        bool immuneToMastitis = false,
        bool immuneToClog = false,
        bool allowEngorgedHediff = true,
        bool autoStopWithoutOverflow = false,
        float stretchCapFactor = 1.2f,
        float clogGainMult = 1f,
        float gatherSpeedMult = 1f,
        float overflowSensitivity = 1f,
        float reabsorbEfficiencyOverride = -1f,
        float minQualityFloor = 0f,
        float maxQualityCap = 1f,
        float lustCatalystMult = 1f,
        float mastitisRiskMult = 1f)
    {
        ExcludeFromMilkPool = excludeFromMilkPool;
        ImmuneToMastitis = immuneToMastitis;
        ImmuneToClog = immuneToClog;
        AllowEngorgedHediff = allowEngorgedHediff;
        AutoStopWithoutOverflow = autoStopWithoutOverflow;
        StretchCapFactor = stretchCapFactor;
        ClogGainMult = clogGainMult;
        GatherSpeedMult = gatherSpeedMult;
        OverflowSensitivity = overflowSensitivity;
        ReabsorbEfficiencyOverride = reabsorbEfficiencyOverride;
        MinQualityFloor = minQualityFloor;
        MaxQualityCap = maxQualityCap;
        LustCatalystMult = lustCatalystMult;
        MastitisRiskMult = mastitisRiskMult > 0f ? mastitisRiskMult : 1f;
    }

    /// <summary>自然胸 / 未命中胸型的全 1.0× 基准。</summary>
    public static BreastTraitProfile Natural { get; } = new();

    public static BreastTraitProfile Excluded { get; } = new(
        excludeFromMilkPool: true,
        allowEngorgedHediff: false);

    public float EffectiveClogGainMult => ImmuneToClog ? 0f : ClogGainMult;
}
