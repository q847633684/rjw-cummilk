using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>将泌乳期胃容量扩容挂载到原版 StatDefOf.MaxNutrition，使其显示在信息卡并被第三方模组读取。</summary>
public class StatPart_LactationMaxNutrition : StatPart
{
    public override void TransformValue(StatRequest req, ref float val)
    {
        if (req.Thing is not Pawn pawn) return;
        float bonus = pawn.Comp_BodyFluidMilkable()?.LactationFoodMaxBonus ?? 0f;
        if (bonus > 1E-4f)
            val += bonus;
    }

    public override string ExplanationPart(StatRequest req)
    {
        if (req.Thing is not Pawn pawn) return null;
        float bonus = pawn.Comp_BodyFluidMilkable()?.LactationFoodMaxBonus ?? 0f;
        if (bonus <= 1E-4f) return null;
        return "BodyFluid.StatPartLactationMaxNutrition".Translate() + ": +"
            + bonus.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute);
    }
}
