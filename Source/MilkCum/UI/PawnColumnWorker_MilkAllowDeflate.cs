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
        => pawn.TryGetComp<Comp_SealCum>()?.CanDeflate() ?? true;

    protected override void SetValue(Pawn pawn, bool value, PawnTable table)
    {
        if (RjwBondageHelper.WearingVaginaChastity(pawn)) return;
        pawn.TryGetComp<Comp_SealCum>()?.SetCanDeflate(value);
    }

    protected override string GetHeaderTip(PawnTable table)
        => "MilkCum.Milk_AllowDeflateTip".Translate();

    protected override string GetTip(Pawn pawn)
        => RjwBondageHelper.WearingVaginaChastity(pawn)
            ? "MilkCum.Milk_AllowDeflateChastityTip".Translate()
            : base.GetTip(pawn);

    public override void DoCell(Rect rect, Pawn pawn, PawnTable table)
    {
        if (HasCheckbox(pawn) && RjwBondageHelper.WearingVaginaChastity(pawn))
        {
            MilkColumnUi.DoDisabledCheckbox(rect, def, checkOn: false, "MilkCum.Milk_AllowDeflateChastityTip".Translate());
            return;
        }
        base.DoCell(rect, pawn, table);
    }

    public override int GetMinWidth(PawnTable table)
        => MilkColumnUi.MinWidthOrDef(base.GetMinWidth(table), def, 84);
}
