using System.Collections.Generic;
using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Latex;

/// <summary>
/// Cleansing surgery removing all unfinalized (&lt; 100%) living latex assimilation parts
/// (and the controller if no 100% finalized parts remain). Finalized 100% parts stay permanent.
/// </summary>
public class Recipe_CleanseLatexAssimilation : Recipe_Surgery
{
    public override bool AvailableOnNow(Thing thing, BodyPartRecord part = null)
    {
        if (thing is not Pawn pawn || pawn.Dead || pawn.health?.hediffSet == null)
            return false;
        return LatexAssimilationSystem.HasAnyCleansablePart(pawn);
    }

    public override void ApplyOnPawn(Pawn pawn, BodyPartRecord part, Pawn billDoer, List<Thing> ingredients, Bill bill)
    {
        if (pawn?.health?.hediffSet == null) return;
        if (!LatexAssimilationSystem.HasAnyCleansablePart(pawn)) return;

        if (!pawn.Dead && billDoer != null && CheckSurgeryFail(billDoer, pawn, ingredients, part, bill))
            return;

        int removed = LatexAssimilationSystem.CleanseUnfinalizedParts(pawn);
        Messages.Message(
            "BodyFluid.LatexAssim.CleanseComplete".Translate(pawn.LabelShort, removed),
            pawn,
            MessageTypeDefOf.PositiveEvent,
            false);
    }
}
