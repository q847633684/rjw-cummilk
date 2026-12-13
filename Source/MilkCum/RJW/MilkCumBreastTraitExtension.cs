using MilkCum.Milk.Data;
using Verse;

namespace MilkCum.RJW;

/// <summary>
/// 可选胸型特性覆盖。扩展包可挂在 HediffDef 上；<b>挂了本扩展即整表替换</b>（忽略内建 Exact/关键字），
/// 未写的字段落 C# 默认（≈自然胸），须按需写全。本模不通过 XML Patch 强绑 RJW 本体 Def。
/// </summary>
public class MilkCumBreastTraitExtension : DefModExtension
{
    public bool excludeFromMilkPool;
    public bool immuneToMastitis;
    public bool immuneToClog;
    public bool allowEngorgedHediff = true;
    public bool autoStopWithoutOverflow;
    public float stretchCapFactor = 1.2f;
    public float clogGainMult = 1f;
    public float gatherSpeedMult = 1f;
    public float overflowSensitivity = 1f;
    /// <summary>&lt;0 = 读全局设置。</summary>
    public float reabsorbEfficiencyOverride = -1f;
    public float minQualityFloor;
    public float maxQualityCap = 1f;
    public float lustCatalystMult = 1f;

    public BreastTraitProfile ToProfile() => new(
        excludeFromMilkPool: excludeFromMilkPool,
        immuneToMastitis: immuneToMastitis,
        immuneToClog: immuneToClog,
        allowEngorgedHediff: allowEngorgedHediff,
        autoStopWithoutOverflow: autoStopWithoutOverflow,
        stretchCapFactor: stretchCapFactor,
        clogGainMult: clogGainMult,
        gatherSpeedMult: gatherSpeedMult,
        overflowSensitivity: overflowSensitivity,
        reabsorbEfficiencyOverride: reabsorbEfficiencyOverride,
        minQualityFloor: minQualityFloor,
        maxQualityCap: maxQualityCap,
        lustCatalystMult: lustCatalystMult);
}
