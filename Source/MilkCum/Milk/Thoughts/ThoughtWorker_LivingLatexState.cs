using MilkCum.Core;
using RimWorld;
using Verse;

namespace MilkCum.Milk.Thoughts;

/// <summary>
/// Maps MilkCum_LivingLatexState severity to mood stages:
/// 0 = depleted (&lt;20%, -10), 1 = decaying (20-49%, -4), inactive = stable (50-79%), 2 = brimming (&gt;=80%, +4).
/// </summary>
public class ThoughtWorker_LivingLatexState : ThoughtWorker
{
    protected override ThoughtState CurrentStateInternal(Pawn p)
    {
        if (p?.health?.hediffSet == null || MilkCumDefOf.MilkCum_LivingLatexState == null)
            return ThoughtState.Inactive;
        Hediff state = p.health.hediffSet.GetFirstHediffOfDef(MilkCumDefOf.MilkCum_LivingLatexState);
        if (state == null)
            return ThoughtState.Inactive;

        float sev = state.Severity;
        if (sev < 0.20f) return ThoughtState.ActiveAtStage(0);
        if (sev < 0.50f) return ThoughtState.ActiveAtStage(1);
        if (sev < 0.80f) return ThoughtState.Inactive;
        return ThoughtState.ActiveAtStage(2);
    }
}
