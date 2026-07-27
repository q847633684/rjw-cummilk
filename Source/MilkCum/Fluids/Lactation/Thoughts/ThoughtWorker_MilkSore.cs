using MilkCum.Fluids.Lactation.Helpers;
using RimWorld;
using Verse;

namespace MilkCum.Fluids.Lactation.Thoughts;

/// <summary>对齐 HC MilkSore：人类泌乳且总满度接近撑大上限时胀痛。Masochist 用 EM_MilkSore_Masochist。</summary>
public class ThoughtWorker_MilkSore : ThoughtWorker
{
    private const float FullnessRatioThreshold = 0.999f;

    protected override ThoughtState CurrentStateInternal(Pawn p)
    {
        if (p?.RaceProps?.Humanlike != true) return ThoughtState.Inactive;
        if (!p.IsLactating()) return ThoughtState.Inactive;
        var comp = p.CompEquallyMilkable();
        if (comp == null) return ThoughtState.Inactive;
        float stretch = comp.GetPoolStretchCapacityTotal();
        if (stretch < 0.5f) return ThoughtState.Inactive;
        if (comp.Fullness / stretch < FullnessRatioThreshold) return ThoughtState.Inactive;
        return ThoughtState.ActiveAtStage(0);
    }
}
