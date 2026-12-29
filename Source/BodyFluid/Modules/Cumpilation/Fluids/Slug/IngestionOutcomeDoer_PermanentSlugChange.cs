using Cumpilation.Common;
using Verse;

namespace Cumpilation.Fluids.Slug;

public class IngestionOutcomeDoer_PermanentSlugChange : IngestionOutcomeDoer_PermanentFluidChange
{
    public float nonApplicationPenalityBuildUp = 0.5f;

    protected override void DoIngestionOutcomeSpecial(Pawn pawn, Thing ingested, int ingestedCount)
    {
        if (pawn == null) return;
        ModLog.Debug($"{pawn} is consuming {ingestedCount} counts of {ingested}");

        if (!TryApplyFluidChange(pawn))
        {
            ModLog.Debug($"IngestionOutcomeDoer_PermanentSlugChange was not successfully applied for {pawn}, adding a penalty ToxicBuildup with severity {nonApplicationPenalityBuildUp}");
            Hediff toxicBuildup = SlugUtility.GetOrCreateToxicBuildUpHediff(pawn);
            if (toxicBuildup != null)
            {
                toxicBuildup.Severity += nonApplicationPenalityBuildUp;
            }
        }
    }
}
