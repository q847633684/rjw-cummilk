using MilkCum.Milk.Helpers;
using MilkCum.RJW;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Thoughts;

/// <summary>10.8-6：满池时（人类）显示轻微不适心情。</summary>
public class ThoughtWorker_MilkPoolFull : ThoughtWorker
{
    protected override ThoughtState CurrentStateInternal(Pawn p)
    {
        if (p?.RaceProps?.Humanlike != true) return ThoughtState.Inactive;
        var comp = p.CompMilkCumMilkable();
        if (comp == null || !p.IsLactating()) return ThoughtState.Inactive;
        var entries = p.GetBreastPoolEntries();
        if (entries.Count == 0 || !RJWBreastTypeProfile.AggregateAllowEngorgedHediff(entries))
            return ThoughtState.Inactive;
        float threshold = 0.95f * Mathf.Max(0.01f, comp.maxFullness);
        if (comp.Fullness < threshold) return ThoughtState.Inactive;
        return ThoughtState.ActiveAtStage(0);
    }
}
