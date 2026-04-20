using MilkCum.Core;
using RimWorld;
using Verse;

namespace MilkCum.CattleConditioning.Ideo;

public class ThoughtWorker_MC_Precept_Lactating_NotChildbearer : ThoughtWorker_Precept
{
    protected override ThoughtState ShouldHaveThought(Pawn p)
    {
        if (!p.health.hediffSet.HasHediff(HediffDefOf.Lactating)
            || (p.health.hediffSet.GetFirstHediffOfDef(MilkCumDefOf.MC_CattleConditioning)?.CurStageIndex ?? 0) >= 4)
            return false;
        return !McIdeoLactationUtility.IsChildbearer(p) ? ThoughtState.ActiveAtStage(0) : ThoughtState.Inactive;
    }
}
