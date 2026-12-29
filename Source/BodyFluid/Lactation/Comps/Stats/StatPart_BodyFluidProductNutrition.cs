using RimWorld;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>已盖章奶质按 0.5+0.5×q 修正 Nutrition（前后奶梯度与市价同口径）。</summary>
public class StatPart_BodyFluidProductNutrition : StatPart
{
    public override void TransformValue(StatRequest req, ref float val)
    {
        if (req.Thing?.TryGetComp<Comp_ShowProducer>() is not Comp_ShowProducer show) return;
        if (show.milkQuality < 0f) return;
        val *= ForemilkHindmilkMath.NutritionAndValueFactor(show.milkQuality);
    }

    public override string ExplanationPart(StatRequest req)
    {
        if (req.Thing?.TryGetComp<Comp_ShowProducer>() is not Comp_ShowProducer show || show.milkQuality < 0f)
            return null;
        return "BodyFluid.NutritionQualityPart".Translate(
            ForemilkHindmilkMath.NutritionAndValueFactor(show.milkQuality).ToStringPercent());
    }
}