using MilkCum.CattleConditioning.Ideo;
using MilkCum.Core;
using MilkCum.Core.Settings;
using MilkCum.Fluids.Lactation.Helpers;
using RimWorld;
using Verse;

namespace MilkCum.Fluids.Lactation.Thoughts;

/// <summary>人类泌乳且奶量较多但超过 2 游戏日未被挤奶时显示不适。有 Ideo「供给尊重」时改由 MC_NotMilked_Respected 接管，避免叠乘。</summary>
public class ThoughtWorker_LongTimeNotMilked : ThoughtWorker
{
    private const int TicksPerDay = 60000;
    private const int DaysThreshold = 2;

    protected override ThoughtState CurrentStateInternal(Pawn p)
    {
        if (p?.RaceProps?.Humanlike != true) return ThoughtState.Inactive;
        if (MilkCumSettings.cattleConditioningSystemEnabled && HasIdeoNotMilkedPrecept(p))
            return ThoughtState.Inactive;
        var comp = p.CompEquallyMilkable();
        if (comp == null || !p.IsLactating()) return ThoughtState.Inactive;
        if (comp.Fullness < 0.3f) return ThoughtState.Inactive;
        int lastTick = comp.LastGatheredTick;
        if (lastTick < 0) return ThoughtState.Inactive;
        int elapsed = Find.TickManager.TicksGame - lastTick;
        if (elapsed < TicksPerDay * DaysThreshold) return ThoughtState.Inactive;
        return ThoughtState.ActiveAtStage(0);
    }

    private static bool HasIdeoNotMilkedPrecept(Pawn p)
    {
        if (p.Ideo == null)
            return false;
        return (MilkCumDefOf.MC_HumanMilkProvision_Respected != null && p.Ideo.HasPrecept(MilkCumDefOf.MC_HumanMilkProvision_Respected))
            || (MilkCumDefOf.MC_HumanMilkProvision_RespectedStrict != null && p.Ideo.HasPrecept(MilkCumDefOf.MC_HumanMilkProvision_RespectedStrict));
    }
}
