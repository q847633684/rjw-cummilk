using MilkCum.Milk.Data;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Comps;

/// <summary>已盖章奶质按 0.5+0.5×q 修正 Nutrition（前后奶梯度与市价同口径）。</summary>
public class StatPart_MilkCumProductNutrition : StatPart
{
    public override void TransformValue(StatRequest req, ref float val)
    {
        if (req.Thing?.TryGetComp<CompShowProducer>() is not CompShowProducer show) return;
        if (show.milkQuality < 0f) return;
        val *= ForemilkHindmilkMath.NutritionAndValueFactor(show.milkQuality);
    }

    public override string ExplanationPart(StatRequest req)
    {
        if (req.Thing?.TryGetComp<CompShowProducer>() is not CompShowProducer show || show.milkQuality < 0f)
            return null;
        return "MilkCum.NutritionQualityPart".Translate(
            ForemilkHindmilkMath.NutritionAndValueFactor(show.milkQuality).ToStringPercent());
    }
}