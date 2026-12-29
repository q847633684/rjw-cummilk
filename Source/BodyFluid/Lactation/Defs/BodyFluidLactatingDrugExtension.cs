using UnityEngine;
using Verse;

namespace BodyFluid.Lactation;

/// <summary>
/// 催乳药 ThingDef 按药差异化。缺扩展时回退全局设置 / 代码默认。
/// ΔU = baselineReserveDays × (rawSeverity/0.5) × 耐受 × 种族。
/// </summary>
public class BodyFluidLactatingDrugExtension : DefModExtension
{
    /// <summary>回乳储备基准日；≤0 用设置 baselineMilkDurationDays。</summary>
    public float baselineReserveDays = -1f;

    /// <summary>吸收延迟倍率（乘在代谢延迟上）；&lt;0 视为 1。</summary>
    public float absorptionDelayFactor = 1f;

    /// <summary>true：跳过吸收延迟，立即挂 Lactating 并写 U/Severity。</summary>
    public bool skipAbsorptionDelay;

    /// <summary>合计 severity≥此值时挂兴奋；≤0 表示本药不触发兴奋。默认 2（与旧硬编码一致）。</summary>
    public float highMoodSeverityThreshold = 2f;

    /// <summary>是否记为药物诱发泌乳（长期药泌心情、统计等）。</summary>
    public bool marksDrugInduced = true;

    /// <summary>药物诱发时是否挂 DrugLactationBurden；需 marksDrugInduced 才会挂。</summary>
    public bool appliesDrugLactationBurden = true;

    /// <summary>泌乳期能力增益幅度；&lt;0 用设置；0 本药不给增益；&gt;0 用本药百分比（仍受设置总开关约束）。</summary>
    public float lactatingGainCapModPercent = -1f;

    public static BodyFluidLactatingDrugExtension Get(ThingDef drugDef)
        => drugDef?.GetModExtension<BodyFluidLactatingDrugExtension>();

    public float ResolvedBaseline(float globalFallback)
        => baselineReserveDays > 0f ? baselineReserveDays : globalFallback;

    public float ResolvedAbsorptionDelayFactor()
        => absorptionDelayFactor < 0f ? 1f : absorptionDelayFactor;

    /// <summary>≤0 → 永不触发兴奋（返回极大阈值）。</summary>
    public float ResolvedHighMoodThreshold()
        => highMoodSeverityThreshold <= 0f ? float.MaxValue : highMoodSeverityThreshold;

    /// <summary>&lt;0 → 全局设置；否则夹到 0～0.20。</summary>
    public float ResolvedLactatingGainCapModPercent(float globalFallback)
        => lactatingGainCapModPercent < 0f
            ? globalFallback
            : Mathf.Clamp(lactatingGainCapModPercent, 0f, 0.20f);
}
