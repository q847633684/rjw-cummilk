using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.RJW;

/// <summary>
/// 可选胸型特性覆盖。扩展包可挂在 HediffDef 上；字段<b>可空</b>——只覆写写了的字段，
/// 未写字段继承内建 Exact/关键字解析结果。本模不通过 XML Patch 强绑 RJW 本体 Def。
/// </summary>
public class BodyFluidBreastTraitExtension : DefModExtension
{
    public bool? excludeFromMilkPool;
    public bool? immuneToMastitis;
    public bool? immuneToClog;
    public bool? allowEngorgedHediff;
    public bool? autoStopWithoutOverflow;
    public float? stretchCapFactor;
    public float? clogGainMult;
    public float? gatherSpeedMult;
    public float? overflowSensitivity;
    /// <summary>null = 读全局设置。</summary>
    public float? reabsorbEfficiencyOverride;
    public float? minQualityFloor;
    public float? maxQualityCap;
    public float? lustCatalystMult;

    /// <summary>按字段可空覆盖 base 配置（未写字段继承）。</summary>
    public BreastTraitProfile ApplyTo(BreastTraitProfile b) => new(
        excludeFromMilkPool: excludeFromMilkPool ?? b.ExcludeFromMilkPool,
        immuneToMastitis: immuneToMastitis ?? b.ImmuneToMastitis,
        immuneToClog: immuneToClog ?? b.ImmuneToClog,
        allowEngorgedHediff: allowEngorgedHediff ?? b.AllowEngorgedHediff,
        autoStopWithoutOverflow: autoStopWithoutOverflow ?? b.AutoStopWithoutOverflow,
        stretchCapFactor: stretchCapFactor ?? b.StretchCapFactor,
        clogGainMult: clogGainMult ?? b.ClogGainMult,
        gatherSpeedMult: gatherSpeedMult ?? b.GatherSpeedMult,
        overflowSensitivity: overflowSensitivity ?? b.OverflowSensitivity,
        reabsorbEfficiencyOverride: reabsorbEfficiencyOverride ?? b.ReabsorbEfficiencyOverride,
        minQualityFloor: minQualityFloor ?? b.MinQualityFloor,
        maxQualityCap: maxQualityCap ?? b.MaxQualityCap,
        lustCatalystMult: lustCatalystMult ?? b.LustCatalystMult);
}
