using System.Collections.Generic;
using BodyFluid.Core;
using RimWorld;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>
/// OPT-03：市价原生 StatPart，替换 MilkQualityMarketPatch 与 MilkFlavorMarketPatch 两个全局
/// GetStatValue 补丁（挂在 StatDef MarketValue.parts，覆盖所有取值路径并带信息卡说明）。
/// </summary>
public class StatPart_BodyFluidProductValue : StatPart
{
    public override void TransformValue(StatRequest req, ref float val)
    {
        if (req.Thing?.TryGetComp<Comp_ShowProducer>() is not Comp_ShowProducer show) return;
        // 与旧 MilkQualityMarketPatch 同口径：仅开质量且已盖章时乘质量倍率与名流倍率。
        if (BodyFluidSettings.enableMilkQuality && show.milkQuality >= 0f)
        {
            val *= ForemilkHindmilkMath.NutritionAndValueFactor(show.milkQuality);
            val *= EcoSocialHelper.GetCelebrityMarketMult(req.Thing);
        }
        // 旧 MilkFlavorMarketPatch：Alien 风味 ×1.15。
        if (show.flavorOrigin == MilkFlavorOrigin.Alien)
            val *= 1.15f;
    }

    public override string ExplanationPart(StatRequest req)
    {
        if (req.Thing?.TryGetComp<Comp_ShowProducer>() is not Comp_ShowProducer show) return null;
        var parts = new List<string>(3);
        if (BodyFluidSettings.enableMilkQuality && show.milkQuality >= 0f)
        {
            parts.Add("BodyFluid.MarketValueQualityPart".Translate(
                ForemilkHindmilkMath.NutritionAndValueFactor(show.milkQuality).ToStringPercent()));
            // P3：名人溢价与 TransformValue 对齐展示，仅在启用品质且已盖章时生效。
            float celebMult = EcoSocialHelper.GetCelebrityMarketMult(req.Thing);
            if (Mathf.Abs(celebMult - 1f) > 0.001f)
                parts.Add("BodyFluid.MarketValueCelebrityPart".Translate(celebMult.ToStringPercent()));
        }
        if (show.flavorOrigin == MilkFlavorOrigin.Alien)
            parts.Add("BodyFluid.MarketValueAlienPart".Translate());
        if (parts.Count == 0) return null;
        return string.Join(", ", parts);
    }
}
