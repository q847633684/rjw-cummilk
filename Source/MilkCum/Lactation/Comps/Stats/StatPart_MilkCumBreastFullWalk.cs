using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;

namespace MilkCum.Milk.Comps;

public class StatPart_MilkCumBreastFullWalk : StatPart
{
    public override void TransformValue(StatRequest req, ref float val)
    {
        if (req.Thing is not Pawn pawn) return;
        val += BreastFullWalkHelper.MoveSpeedOffset(pawn);
    }

    public override string ExplanationPart(StatRequest req) => null;
}