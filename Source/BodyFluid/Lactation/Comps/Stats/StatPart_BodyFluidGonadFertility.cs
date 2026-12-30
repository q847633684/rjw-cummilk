using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>把解剖节点睾丸/卵巢完好度与直径乘进原版 Fertility，供原版怀孕与生育力系数读取。</summary>
public class StatPart_BodyFluidGonadFertility : StatPart
{
    public override void TransformValue(StatRequest req, ref float val)
    {
        if (val <= 0f || req.Thing is not Pawn pawn) return;
        float scale = PawnAnatomyUtility.GetGonadFertilityScale(pawn);
        if (scale < 0f) scale = 0f;
        if (System.Math.Abs(scale - 1f) <= 0.001f) return;
        val *= scale;
    }

    public override string ExplanationPart(StatRequest req)
    {
        if (req.Thing is not Pawn pawn) return null;
        float scale = PawnAnatomyUtility.GetGonadFertilityScale(pawn);
        if (System.Math.Abs(scale - 1f) <= 0.001f) return null;
        return "BodyFluid.StatPartGonadFertility".Translate(scale.ToStringPercent());
    }
}
