using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.UI;
public abstract class PawnColumnWorker_MilkProducer : PawnColumnWorker_Checkbox
{
    protected override bool HasCheckbox(Pawn pawn)
    {
        return pawn.IsMilkable() && pawn.CompMilkCumMilkable() is CompMilkCumMilkable comp && comp.MilkSettings != null;
    }
    protected virtual bool IsDisabled(Pawn pawn)
    {
        return !pawn.IsLactating();
    }
    public override void DoCell(Rect rect, Pawn pawn, PawnTable table)
    {
        if (IsDisabled(pawn))
        {
            MilkColumnUi.DoDisabledCheckbox(rect, def, GetValue(pawn), GetTip(pawn));
            return;
        }
        base.DoCell(rect, pawn, table);
    }

    public override int GetMinWidth(PawnTable table)
        => MilkColumnUi.MinWidthOrDef(base.GetMinWidth(table), def, 72);
    protected override string GetTip(Pawn pawn)
    {
        if (!pawn.IsLactating())
        {
            return "BreastfeedFailReason_MomNotEnoughMilk".Translate().Replace("{MOM_labelShort}", pawn.LabelShort);
        }
        return base.GetTip(pawn);
    }
}