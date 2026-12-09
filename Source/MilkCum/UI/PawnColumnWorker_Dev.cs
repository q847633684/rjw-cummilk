using MilkCum.Milk.Helpers;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.UI;
public class PawnColumnWorker_Dev : PawnColumnWorker
{
    public override void DoCell(Rect rect, Pawn pawn, PawnTable table)
    {
        if (Widgets.ButtonText(rect.LeftHalf(), "+"))
        {
            if (!pawn.health.hediffSet.HasHediff(HediffDefOf.Lactating))
                pawn.health.AddHediff(HediffDefOf.Lactating, pawn.GetBreastOrChestPart());
            var hediff = pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Lactating) as HediffWithComps;
            if (hediff != null)
            {
                hediff.Severity += 1f;
                hediff.TryGetComp<HediffComp_EqualMilkingLactating>()?.AddFromDrug(1f);
            }
        }
        if (Widgets.ButtonText(rect.RightHalf(), "-"))
        {
            if (pawn.health.hediffSet.HasHediff(HediffDefOf.Lactating))
            {
                Hediff lactating = pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Lactating);
                lactating.TryGetComp<HediffComp_EqualMilkingLactating>()?.AddFromDrug(-1f);
                lactating.Severity -= 1f;
                if (lactating.Severity <= 0) { pawn.health.RemoveHediff(lactating); }
            }
        }
    }
    public override bool VisibleCurrently => Prefs.DevMode && DebugSettings.godMode;
}
