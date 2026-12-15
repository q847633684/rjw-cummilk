using RimWorld;
using rjw;
using Verse;

namespace Cumpilation.Common;

public class IngestionOutcomeDoer_PermanentFluidChange : IngestionOutcomeDoer_PartTargetting
{
    public SexFluidDef fluid;

    protected bool TryApplyFluidChange(Pawn pawn)
    {
        if (pawn == null) return false;
        bool applied = false;
        foreach (ISexPartHediff sexPart in GetSexPartHediffs(pawn))
        {
            var comp = sexPart?.GetPartComp();
            if (comp == null || comp.Fluid == fluid)
                continue;

            comp.Fluid = fluid;
            applied = true;
        }
        return applied;
    }

    protected override void DoIngestionOutcomeSpecial(Pawn pawn, Thing ingested, int ingestedCount)
    {
        if (pawn == null) return;
        ModLog.Debug($"{pawn} is consuming {ingestedCount} counts of {ingested}");
        TryApplyFluidChange(pawn);
    }
}
