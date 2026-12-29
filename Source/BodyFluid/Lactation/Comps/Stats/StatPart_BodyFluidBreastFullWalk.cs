using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

public class StatPart_BodyFluidBreastFullWalk : StatPart
{
    public override void TransformValue(StatRequest req, ref float val)
    {
        if (req.Thing is not Pawn pawn) return;
        val += BreastFullWalkHelper.MoveSpeedOffset(pawn);
    }

    public override string ExplanationPart(StatRequest req) => null;
}