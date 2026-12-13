using System.Text;
using MilkCum.Milk.Helpers;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.UI;

public class PawnColumnWorker_MilkFullness : PawnColumnWorker_MilkTextCenter
{
    const float ImbalanceEps = 0.05f;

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

    protected override string GetTip(Pawn pawn)
    {
        if (pawn == null || !pawn.IsLactating()) return null;
        var comp = pawn.CompMilkCumMilkable();
        if (comp == null) return null;
        var entries = pawn.GetBreastPoolEntries();
        if (entries == null || entries.Count == 0) return null;

        float leftFull = 0f, leftCap = 0f, rightFull = 0f, rightCap = 0f;
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            float f = comp.GetFullnessForKey(e.Key);
            float c = Mathf.Max(0.001f, e.Capacity);
            if (e.IsLeft) { leftFull += f; leftCap += c; }
            else { rightFull += f; rightCap += c; }
        }
        float leftPct = leftFull / Mathf.Max(0.001f, leftCap);
        float rightPct = rightFull / Mathf.Max(0.001f, rightCap);
        float totalPct = SortValue(pawn);

        var sb = new StringBuilder();
        sb.AppendLine("MilkCum.MilkFullnessColumnTipBody".Translate(totalPct.ToStringPercent()));
        if (Mathf.Abs(leftPct - rightPct) >= ImbalanceEps)
            sb.AppendLine("MilkCum.MilkFullnessColumnTipSides".Translate(
                leftPct.ToStringPercent(), rightPct.ToStringPercent()));
        string inflamed = MilkRiskTipHelper.FormatInflamedSides(comp);
        if (!string.IsNullOrEmpty(inflamed))
            sb.AppendLine("MilkCum.MilkFullnessColumnTipMastitis".Translate(inflamed));
        return sb.ToString().TrimEnd();
    }

    protected override string GetHeaderTip(PawnTable table)
        => "MilkCum.MilkFullnessColumnTip".Translate();
}
