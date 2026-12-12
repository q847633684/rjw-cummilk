using MilkCum.RJW;
using RimWorld;
using UnityEngine;
using Verse;
using Cumpilation.Leaking;

namespace MilkCum.UI;

/// <summary>奶表格列：塞住（防止精液自然泄漏）。仅人形成人且有阴道时显示。</summary>
public class PawnColumnWorker_MilkSealCum : PawnColumnWorker_Checkbox
{
    protected override bool HasCheckbox(Pawn pawn)
    {
        if (pawn?.DevelopmentalStage != DevelopmentalStage.Adult) return false;
        var comp = pawn.TryGetComp<Comp_SealCum>();
        return comp != null && comp.canSeal();
    }

    protected override bool GetValue(Pawn pawn)
    {
        var comp = pawn.TryGetComp<Comp_SealCum>();
        if (comp == null) return false;
        // 贞操带强制封堵时表格显示为已塞住（与 IsEffectivelySealed 一致）
        return comp.IsEffectivelySealed();
    }

    protected override void SetValue(Pawn pawn, bool value, PawnTable table)
    {
        if (RjwBondageHelper.WearingVaginaChastity(pawn)) return;
        pawn.TryGetComp<Comp_SealCum>()?.SetSealed(value);
    }

    protected override string GetHeaderTip(PawnTable table)
    {
        return "MilkCum.Milk_SealCumTip".Translate();
    }

    protected override string GetTip(Pawn pawn)
    {
        if (RjwBondageHelper.WearingVaginaChastity(pawn))
            return "MilkCum.Milk_SealCumChastityTip".Translate();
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
            bool checkOn = true;
            Widgets.Checkbox(topLeft, ref checkOn, 24f, disabled: true, def.paintable);
            Rect tipRect = new(topLeft.x, topLeft.y, 24f, 24f);
            if (Mouse.IsOver(tipRect))
                TooltipHandler.TipRegion(tipRect, "MilkCum.Milk_SealCumChastityTip".Translate());
            return;
        }
        base.DoCell(rect, pawn, table);
    }

    public override int GetMinWidth(PawnTable table)
        => Mathf.Max(base.GetMinWidth(table), def.width > 0 ? def.width : 72);
}
