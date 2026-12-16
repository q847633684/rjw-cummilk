using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;

namespace MilkCum.Milk.Comps;

public class StatPart_LatexFullSealComfyMax : StatPart
{
    public override void TransformValue(StatRequest req, ref float val)
    {
        if (req.Thing is not Pawn pawn || !pawn.RaceProps.Humanlike) return;
        val += LatexFullSealHelper.WornComfyTemperatureMaxOffset(pawn);
    }

    public override string ExplanationPart(StatRequest req) => null;
}

public class StatPart_LatexFullSealInsulationHeat : StatPart
{
    public override void TransformValue(StatRequest req, ref float val)
    {
        if (req.Thing is not Pawn pawn || !pawn.RaceProps.Humanlike) return;
        val += LatexFullSealHelper.WornInsulationHeatBonus(pawn);
    }

    public override string ExplanationPart(StatRequest req) => null;
}

public class StatPart_LatexFullSealMoveSpeed : StatPart
{
    public override void TransformValue(StatRequest req, ref float val)
    {
        if (req.Thing is not Pawn pawn || !pawn.RaceProps.Humanlike) return;
        val += LatexFullSealHelper.WornMoveSpeedOffset(pawn);
    }

    public override string ExplanationPart(StatRequest req) => null;
}

public class StatPart_LatexFullSealEquipDelay : StatPart
{
    public override void TransformValue(StatRequest req, ref float val)
    {
        if (req.Thing == null) return;
        LatexFullSealHelper.AdjustEquipDelay(ref val, req.Thing);
    }

    public override string ExplanationPart(StatRequest req) => null;
}