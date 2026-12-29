using BodyFluid.RJW;
using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Fluids;

public class IngestionOutcomeDoer_DonorInsemination : IngestionOutcomeDoer
{
    protected override void DoIngestionOutcomeSpecial(Pawn pawn, Thing ingested, int ingestedCount)
    {
        if (pawn == null || ingested == null) return;
        var donor = ingested.TryGetComp<Comp_DonorSemen>();
        if (donor == null) return;
        if (RjwInseminationHelper.TryInseminate(pawn, donor))
            Messages.Message("BodyFluid.InseminationSuccess".Translate(pawn.LabelShort), pawn, MessageTypeDefOf.PositiveEvent);
        else
            Messages.Message("BodyFluid.InseminationFail".Translate(pawn.LabelShort), pawn, MessageTypeDefOf.RejectInput);

        DonorInseminationInfectionUtility.TryRollInfection(pawn, DonorInseminationInfectionUtility.SelfIngestInfectionChance);
    }
}