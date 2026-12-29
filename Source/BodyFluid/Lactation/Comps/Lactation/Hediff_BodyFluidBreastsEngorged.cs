using Verse;

namespace BodyFluid.Lactation;

/// <summary>满池胀痛：标签/悬停标明当前最满一侧的左右与对序号。</summary>
public class Hediff_BodyFluidBreastsEngorged : HediffWithComps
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
                ? "BodyFluid.EngorgedSideLeft".Translate()
                : "BodyFluid.EngorgedSideRight".Translate();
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
                ? "BodyFluid.EngorgedSideLeft".Translate()
                : "BodyFluid.EngorgedSideRight".Translate();
            string line = pairIndex <= 0
                ? "BodyFluid.EngorgedSideTip".Translate(side)
                : "BodyFluid.EngorgedSideTipPair".Translate(side, pairIndex + 1);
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
        Scribe_Values.Look(ref engorgedSideKey, "BodyFluid.EngorgedSideKey");
        Scribe_Values.Look(ref pairIndex, "BodyFluid.EngorgedPairIndex", 0);
        Scribe_Values.Look(ref isLeft, "BodyFluid.EngorgedIsLeft", true);
    }
}