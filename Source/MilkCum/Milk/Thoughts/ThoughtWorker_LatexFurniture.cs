using MilkCum.Core;
using RimWorld;
using Verse;

namespace MilkCum.Milk.Thoughts;

public class ThoughtWorker_LatexBedPreference : ThoughtWorker
{
    protected override ThoughtState CurrentStateInternal(Pawn p)
    {
        if (p?.health?.hediffSet == null) return ThoughtState.Inactive;
        if (MilkCumDefOf.MilkCum_LatexBedRested != null && p.health.hediffSet.GetFirstHediffOfDef(MilkCumDefOf.MilkCum_LatexBedRested) != null)
            return ThoughtState.ActiveAtStage(0);
        if (MilkCumDefOf.MilkCum_LatexBedMuggy != null && p.health.hediffSet.GetFirstHediffOfDef(MilkCumDefOf.MilkCum_LatexBedMuggy) != null)
            return ThoughtState.ActiveAtStage(1);
        return ThoughtState.Inactive;
    }
}

public class ThoughtWorker_LatexRecPodSoothe : ThoughtWorker
{
    protected override ThoughtState CurrentStateInternal(Pawn p)
    {
        if (p?.health?.hediffSet == null || MilkCumDefOf.MilkCum_LatexRecPodSoothe == null)
            return ThoughtState.Inactive;
        return p.health.hediffSet.GetFirstHediffOfDef(MilkCumDefOf.MilkCum_LatexRecPodSoothe) != null
            ? ThoughtState.ActiveDefault
            : ThoughtState.Inactive;
    }
}

public class ThoughtWorker_LatexRecPodResonance : ThoughtWorker
{
    protected override ThoughtState CurrentStateInternal(Pawn p)
    {
        if (p?.health?.hediffSet == null || MilkCumDefOf.MilkCum_LatexRecPodResonance == null)
            return ThoughtState.Inactive;
        return p.health.hediffSet.GetFirstHediffOfDef(MilkCumDefOf.MilkCum_LatexRecPodResonance) != null
            ? ThoughtState.ActiveDefault
            : ThoughtState.Inactive;
    }
}
