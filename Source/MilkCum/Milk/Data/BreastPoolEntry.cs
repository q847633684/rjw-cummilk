using MilkCum.Milk.Helpers;

namespace MilkCum.Milk.Data;

/// <summary>单乳池条目：稳定 key、容量、流速倍率、左右、对序号，以及该对胸型特性快照。</summary>
public readonly struct BreastPoolEntry
{
    public string Key { get; }
    public float Capacity { get; }
    /// <summary>该乳的流速倍率，与 GetMilkFlowMultipliersFromRJW 同源；调用方 × basePerDay 得每日流速。</summary>
    public float FlowMultiplier { get; }
    public bool IsLeft { get; }
    /// <summary>第几对乳房（0=第一对）；同一对的左乳与右乳共享同一值。</summary>
    public int PairIndex { get; }

    public float StretchCapFactor { get; }
    public bool ImmuneToMastitis { get; }
    public bool ImmuneToClog { get; }
    public float ClogGainMult { get; }
    public bool AllowEngorgedHediff { get; }
    public bool AutoStopWithoutOverflow { get; }
    public float OverflowSensitivity { get; }
    public float ReabsorbEfficiencyOverride { get; }
    public float MinQualityFloor { get; }
    public float MaxQualityCap { get; }
    public float GatherSpeedMult { get; }
    public float LustCatalystMult { get; }

    public float EffectiveClogGainMult => ImmuneToClog ? 0f : ClogGainMult;

    public BreastPoolEntry(string key, float capacity, float flowMultiplier, bool isLeft, int pairIndex = 0)
        : this(key, capacity, flowMultiplier, isLeft, pairIndex, BreastTraitProfile.Natural)
    {
    }

    public BreastPoolEntry(string key, float capacity, float flowMultiplier, bool isLeft, int pairIndex, BreastTraitProfile trait)
    {
        Key = key ?? "";
        Capacity = capacity;
        FlowMultiplier = flowMultiplier;
        IsLeft = isLeft;
        PairIndex = pairIndex;
        StretchCapFactor = trait.StretchCapFactor > 0.01f ? trait.StretchCapFactor : PoolModelConstants.StretchCapFactor;
        ImmuneToMastitis = trait.ImmuneToMastitis;
        ImmuneToClog = trait.ImmuneToClog;
        ClogGainMult = trait.ClogGainMult;
        AllowEngorgedHediff = trait.AllowEngorgedHediff;
        AutoStopWithoutOverflow = trait.AutoStopWithoutOverflow;
        OverflowSensitivity = trait.OverflowSensitivity > 0f ? trait.OverflowSensitivity : 1f;
        ReabsorbEfficiencyOverride = trait.ReabsorbEfficiencyOverride;
        MinQualityFloor = trait.MinQualityFloor;
        MaxQualityCap = trait.MaxQualityCap;
        GatherSpeedMult = trait.GatherSpeedMult > 0f ? trait.GatherSpeedMult : 1f;
        LustCatalystMult = trait.LustCatalystMult > 0f ? trait.LustCatalystMult : 1f;
    }
}
