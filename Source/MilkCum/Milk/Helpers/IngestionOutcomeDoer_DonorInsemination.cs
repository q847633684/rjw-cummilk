using MilkCum.Milk.Comps;
using MilkCum.RJW;
using RimWorld;
using Verse;

namespace MilkCum.Milk.Helpers;

public class IngestionOutcomeDoer_DonorInsemination : IngestionOutcomeDoer
{
    protected override void DoIngestionOutcomeSpecial(Pawn pawn, Thing ingested, int ingestedCount)
    {
        if (pawn == null || ingested == null || !RjwInseminationHelper.PassesRomanceAgeGate(pawn)) return;
        var donor = ingested.TryGetComp<Comp_DonorSemen>();
        if (donor == null) return;
        if (RjwInseminationHelper.TryInseminate(pawn, donor))
            Messages.Message("MilkCum.InseminationSuccess".Translate(pawn.LabelShort), pawn, MessageTypeDefOf.PositiveEvent);
        else
            Messages.Message("MilkCum.InseminationFail".Translate(pawn.LabelShort), pawn, MessageTypeDefOf.RejectInput);

        DonorInseminationInfectionUtility.TryRollInfection(pawn, DonorInseminationInfectionUtility.SelfIngestInfectionChance);
    }
}