using RimWorld;
using Verse;
using MilkCum.Milk.Helpers;

namespace MilkCum.Milk.Thoughts;

/// <summary>长期药物泌乳：药物诱发泌乳累计超过约 15 天（不因补药重置 ageTicks）。</summary>
public class ThoughtWorker_LongTermDrugLactation : ThoughtWorker
{
    private const int MinAgeTicksForLongTerm = 900000; // 15 游戏日

    protected override ThoughtState CurrentStateInternal(Pawn p)
    {
        if (p?.RaceProps?.Humanlike != true) return ThoughtState.Inactive;
        if (!p.IsLactating() || !p.HasDrugInducedLactation()) return ThoughtState.Inactive;
        var comp = p.LactatingHediffComp();
        if (comp == null || comp.DrugLactationAccumulatedTicks < MinAgeTicksForLongTerm)
            return ThoughtState.Inactive;
        return ThoughtState.ActiveAtStage(0);
    }
}
