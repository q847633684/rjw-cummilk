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
            bool had = pawn.health.hediffSet.HasHediff(HediffDefOf.Lactating);
            if (!had)
                pawn.health.AddHediff(HediffDefOf.Lactating, pawn.GetBreastOrChestPart());
            var hediff = pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Lactating) as HediffWithComps;
            var lactComp = hediff?.TryGetComp<HediffComp_EqualMilkingLactating>();
            if (had)
            {
                hediff.Severity += 1f;
                lactComp?.AddFromDrug(1f);
            }
            else if (hediff != null)
                lactComp?.AddFromDrug(Mathf.Max(0.01f, hediff.Severity));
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
