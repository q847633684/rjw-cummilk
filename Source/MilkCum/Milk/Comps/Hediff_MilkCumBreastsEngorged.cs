using Verse;

namespace MilkCum.Milk.Comps;

/// <summary>满池胀痛：标签/悬停标明当前最满一侧的左右与对序号。</summary>
public class Hediff_MilkCumBreastsEngorged : HediffWithComps
{
    public string engorgedSideKey;
    public int pairIndex;
    public bool isLeft;

    public override bool TryMergeWith(Hediff other) => false;

    public override string LabelBase
    {
        get
        {
            string baseLabel = def?.label ?? "";
            string side = isLeft
                ? "MilkCum.EngorgedSideLeft".Translate()
                : "MilkCum.EngorgedSideRight".Translate();
            if (pairIndex <= 0)
                return baseLabel + " (" + side + ")";
            return baseLabel + " (" + side + " · " + (pairIndex + 1) + ")";
        }
    }

    public override string TipStringExtra
    {
        get
        {
            string side = isLeft
                ? "MilkCum.EngorgedSideLeft".Translate()
                : "MilkCum.EngorgedSideRight".Translate();
            string line = pairIndex <= 0
                ? "MilkCum.EngorgedSideTip".Translate(side)
                : "MilkCum.EngorgedSideTipPair".Translate(side, pairIndex + 1);
            string extra = base.TipStringExtra;
            return extra.NullOrEmpty() ? line : line + "\n" + extra;
        }
    }

    public void SetEngorgedSide(string sideKey, int pairIdx, bool left)
    {
        engorgedSideKey = sideKey;
        pairIndex = pairIdx;
        isLeft = left;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref engorgedSideKey, "MilkCum.EngorgedSideKey");
        Scribe_Values.Look(ref pairIndex, "MilkCum.EngorgedPairIndex", 0);
        Scribe_Values.Look(ref isLeft, "MilkCum.EngorgedIsLeft", true);
    }
}