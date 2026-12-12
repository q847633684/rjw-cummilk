using MilkCum.Milk.Helpers;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.UI;

public class PawnColumnWorker_MilkFullness : PawnColumnWorker_MilkTextCenter
{
    protected override string GetTextFor(Pawn pawn)
    {
        float v = SortValue(pawn);
        if (v < 0f) return "-";
        return v.ToStringPercent();
    }

    public override int Compare(Pawn a, Pawn b) => SortValue(a).CompareTo(SortValue(b));

    /// <summary>相对 maxFullness（含适应）；撑大期可 &gt;100%，与健康页悬停同口径。</summary>
    static float SortValue(Pawn pawn)
    {
        if (pawn == null || !pawn.IsLactating()) return -1f;
        var comp = pawn.CompMilkCumMilkable();
        if (comp == null) return -1f;
        float maxF = Mathf.Max(0.01f, comp.maxFullness);
        return comp.Fullness / maxF;
    }

    protected override string GetHeaderTip(PawnTable table)
        => "MilkCum.MilkFullnessColumnTip".Translate();
}
