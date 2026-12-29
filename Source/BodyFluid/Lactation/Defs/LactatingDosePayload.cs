using BodyFluid.Core;
using UnityEngine;
using Verse;

namespace BodyFluid.Lactation;

/// <summary>一剂催乳药解析后的参数包；Schedule / Pending / Apply 共用，避免长参数链。</summary>
public struct LactatingDosePayload
{
    public float BaselineReserveDays;
    public bool MarksDrugInduced;
    public bool AppliesDrugLactationBurden;
    public float HighMoodSeverityThreshold;
    public float LactatingGainCapModPercent;
    public bool SkipAbsorptionDelay;
    public float AbsorptionDelayFactor;

    public static LactatingDosePayload FromDrug(ThingDef drugDef)
    {
        var ext = BodyFluidLactatingDrugExtension.Get(drugDef);
        float gainFallback = BodyFluidSettings.lactatingGainCapModPercent;
        return new LactatingDosePayload
        {
            BaselineReserveDays = ext?.ResolvedBaseline(BodyFluidSettings.baselineMilkDurationDays)
                ?? BodyFluidSettings.baselineMilkDurationDays,
            MarksDrugInduced = ext?.marksDrugInduced ?? true,
            AppliesDrugLactationBurden = (ext?.marksDrugInduced ?? true) && (ext?.appliesDrugLactationBurden ?? true),
            HighMoodSeverityThreshold = ext?.ResolvedHighMoodThreshold() ?? 2f,
            LactatingGainCapModPercent = ext?.ResolvedLactatingGainCapModPercent(gainFallback) ?? gainFallback,
            SkipAbsorptionDelay = ext?.skipAbsorptionDelay ?? false,
            AbsorptionDelayFactor = ext?.ResolvedAbsorptionDelayFactor() ?? 1f
        };
    }

    /// <summary>
    /// 多剂到点合并：诱发/负担取或；兴奋门槛取最小正值；增益取最大。
    /// ΔU 由调用方按剂累加；Skip/AbsorptionDelay 入队时已写入 endTick，合并结果仅保留结构完整。
    /// </summary>
    public static LactatingDosePayload MergeFlags(LactatingDosePayload a, LactatingDosePayload b)
    {
        float high = a.HighMoodSeverityThreshold;
        if (b.HighMoodSeverityThreshold > 0f)
            high = high > 0f ? Mathf.Min(high, b.HighMoodSeverityThreshold) : b.HighMoodSeverityThreshold;
        return new LactatingDosePayload
        {
            BaselineReserveDays = a.BaselineReserveDays,
            MarksDrugInduced = a.MarksDrugInduced || b.MarksDrugInduced,
            AppliesDrugLactationBurden = (a.MarksDrugInduced && a.AppliesDrugLactationBurden)
                || (b.MarksDrugInduced && b.AppliesDrugLactationBurden),
            HighMoodSeverityThreshold = high,
            LactatingGainCapModPercent = Mathf.Max(a.LactatingGainCapModPercent, b.LactatingGainCapModPercent),
            SkipAbsorptionDelay = a.SkipAbsorptionDelay,
            AbsorptionDelayFactor = a.AbsorptionDelayFactor
        };
    }
}
