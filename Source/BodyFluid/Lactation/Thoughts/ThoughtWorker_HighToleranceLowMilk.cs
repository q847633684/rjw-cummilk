using RimWorld;
using Verse;
using BodyFluid.Core;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>建议 9：高耐受且回乳储备偏低，或产量档偏低时，产生轻微挫败感心情。</summary>
public class ThoughtWorker_HighToleranceLowMilk : ThoughtWorker
{
    private const float ToleranceThreshold = 0.5f;
    private const float LowSeverityThreshold = 0.35f;

    protected override ThoughtState CurrentStateInternal(Pawn p)
    {
        if (p?.RaceProps?.Humanlike != true) return ThoughtState.Inactive;
        if (!p.IsLactating()) return ThoughtState.Inactive;
        var comp = p.LactatingHediffComp();
        if (comp == null) return ThoughtState.Inactive;
        if (comp.IsPermanentLactation) return ThoughtState.Inactive;
        float tolerance = BodyFluidSettings.GetProlactinTolerance(p);
        if (tolerance < ToleranceThreshold) return ThoughtState.Inactive;
        float severity = comp.Parent?.Severity ?? comp.CurrentLactationAmount;
        float shortReserve = BodyFluidSettings.baselineMilkDurationDays * 0.5f;
        comp.EnsureReserveInitialized();
        bool lowReserve = comp.RemainingDays < shortReserve;
        bool lowYield = severity <= LowSeverityThreshold;
        if (!lowReserve && !lowYield) return ThoughtState.Inactive;
        return ThoughtState.ActiveAtStage(0);
    }
}
