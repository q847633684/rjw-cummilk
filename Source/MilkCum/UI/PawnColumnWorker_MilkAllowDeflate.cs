using MilkCum.RJW;
using RimWorld;
using UnityEngine;
using Verse;
using Cumpilation.Cumflation;
using Cumpilation.Leaking;

namespace MilkCum.UI;

/// <summary>奶表格列：是否允许泄精（去做泄到桶/清洁/随地的 Job）。</summary>
public class PawnColumnWorker_MilkAllowDeflate : PawnColumnWorker_Checkbox
{
    protected override bool HasCheckbox(Pawn pawn)
    {
        if (pawn?.DevelopmentalStage != DevelopmentalStage.Adult) return false;
        var comp = pawn.TryGetComp<Comp_SealCum>();
        return comp != null && comp.PlayerControlled && CumflationUtility.CanBeCumflated(pawn);
    }

    protected override bool GetValue(Pawn pawn)
    {
        return pawn.TryGetComp<Comp_SealCum>()?.CanDeflate() ?? true;
    }

    protected override void SetValue(Pawn pawn, bool value, PawnTable table)
    {
        if (RjwBondageHelper.WearingVaginaChastity(pawn)) return;
        pawn.TryGetComp<Comp_SealCum>()?.SetCanDeflate(value);
    }

    protected override string GetHeaderTip(PawnTable table)
    {
        return "MilkCum.Milk_AllowDeflateTip".Translate();
    }

    protected override string GetTip(Pawn pawn)
    {
        if (RjwBondageHelper.WearingVaginaChastity(pawn))
            return "MilkCum.Milk_AllowDeflateChastityTip".Translate();
        return base.GetTip(pawn);
    }

    public override void DoCell(Rect rect, Pawn pawn, PawnTable table)
    {
        if (!HasCheckbox(pawn))
        {
            base.DoCell(rect, pawn, table);
            return;
        }
        if (RjwBondageHelper.WearingVaginaChastity(pawn))
        {
            Vector2 topLeft = new(rect.x + ((rect.width - 24f) / 2f), rect.y + 3f);
            bool checkOn = false;
            Widgets.Checkbox(topLeft, ref checkOn, 24f, disabled: true, def.paintable);
            Rect tipRect = new(topLeft.x, topLeft.y, 24f, 24f);
            if (Mouse.IsOver(tipRect))
                TooltipHandler.TipRegion(tipRect, "MilkCum.Milk_AllowDeflateChastityTip".Translate());
            return;
        }
        base.DoCell(rect, pawn, table);
    }

    public override int GetMinWidth(PawnTable table)
        => Mathf.Max(base.GetMinWidth(table), def.width > 0 ? def.width : 84);
}
