using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;
using MilkCum.Compat;

namespace MilkCum.Milk.Thoughts;

/// <summary>Ideology：持有 MilkCum_Milking_Taboo 且正在泌乳时轻微负心情。</summary>
public class ThoughtWorker_MilkingTaboo : ThoughtWorker
{
    protected override ThoughtState CurrentStateInternal(Pawn p)
    {
        if (p?.Ideo == null || !ModsConfig.IdeologyActive) return ThoughtState.Inactive;
        if (!p.IsLactating()) return ThoughtState.Inactive;
        if (!IdeoCompat.HasPrecept(p, "MilkCum_Milking_Taboo")) return ThoughtState.Inactive;
        return ThoughtState.ActiveAtStage(0);
    }
}
