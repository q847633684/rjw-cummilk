using RimWorld;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.UI;
public class PawnColumnWorker_Dev : PawnColumnWorker
{
    public override void DoCell(Rect rect, Pawn pawn, PawnTable table)
    {
        if (pawn?.health?.hediffSet == null) return;
        if (Widgets.ButtonText(rect.LeftHalf(), "+"))
        {
            // BUG-13：Dev 面板经领域方法调整，不再直接改写 Severity。
            Hediff lactating = pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Lactating);
            if (lactating == null)
            {
                lactating = pawn.health.AddHediff(HediffDefOf.Lactating, pawn.GetBreastOrChestPart());
                lactating?.TryGetComp<HediffComp_BodyFluidLactating>()?.AddFromDrug(Mathf.Max(0.01f, lactating.Severity));
            }
            else
                lactating.TryGetComp<HediffComp_BodyFluidLactating>()?.DevAdjustLactation(1f);
        }
        if (Widgets.ButtonText(rect.RightHalf(), "-"))
        {
            Hediff lactating = pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Lactating);
            if (lactating != null)
                lactating.TryGetComp<HediffComp_BodyFluidLactating>()?.DevAdjustLactation(-1f);
        }
    }
    public override bool VisibleCurrently => Prefs.DevMode && DebugSettings.godMode;

    public override int GetMinWidth(PawnTable table)
        => VisibleCurrently ? 120 : 0;

    public override int GetOptimalWidth(PawnTable table)
        => VisibleCurrently ? 120 : 0;
}

