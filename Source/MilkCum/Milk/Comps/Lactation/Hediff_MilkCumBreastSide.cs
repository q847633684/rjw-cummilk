using MilkCum.Milk.Data;
using MilkCum.Milk.Helpers;
using Verse;

namespace MilkCum.Milk.Comps;

/// <summary>健康页左右乳状态（非 SexPart）；与虚拟池侧 key 绑定。</summary>
public class Hediff_MilkCumBreastSide : Hediff
{
    public string sideKey;
    public int pairIndex;
    public bool isLeft;
    public int parentBreastLoadId = -1;

    public override string LabelBase
    {
        get
        {
            string baseLabel = def?.label ?? "";
            var milk = pawn?.CompMilkCumMilkable();
            BreastSideOverride ov = milk?.GetSideOverride(sideKey);
            string ovMilkLabel = null;
            if (!string.IsNullOrEmpty(ov?.milkDefNameOverride))
                ovMilkLabel = DefDatabase<ThingDef>.GetNamedSilentFail(ov.milkDefNameOverride)?.label;
            if (pairIndex <= 0 && string.IsNullOrEmpty(ovMilkLabel))
                return baseLabel;
            if (!string.IsNullOrEmpty(ovMilkLabel) && pairIndex > 0)
                return $"{baseLabel} ({ovMilkLabel} · {pairIndex + 1})";
            if (!string.IsNullOrEmpty(ovMilkLabel))
                return $"{baseLabel} ({ovMilkLabel})";
            return $"{baseLabel} ({pairIndex + 1})";
        }
    }

    public override bool ShouldRemove => false;

    /// <summary>同 Def、同部位的多对左右状态必须各自保留，不能按默认规则合并。</summary>
    public override bool TryMergeWith(Hediff other) => false;

    public override bool Visible
    {
        get
        {
            if (!base.Visible) return false;
            return BreastSideSync.IsSideVisible(pawn, sideKey);
        }
    }

    public override string TipStringExtra
    {
        get
        {
            string tip = BreastPoolTooltipHelper.BuildBreastSideTip(pawn, this);
            return string.IsNullOrEmpty(tip) ? base.TipStringExtra : tip;
        }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref sideKey, "MilkCum.SideKey");
        Scribe_Values.Look(ref pairIndex, "MilkCum.PairIndex");
        Scribe_Values.Look(ref isLeft, "MilkCum.IsLeft");
        Scribe_Values.Look(ref parentBreastLoadId, "MilkCum.ParentBreastLoadId", -1);
    }
}
