using MilkCum.CattleConditioning;
using MilkCum.Core;
using RimWorld;
using Verse;

namespace MilkCum.Fluids.Cum.Fluids
{
    /// <summary>
    /// Reduce one target hediff to a stable threshold after biosculpter completion.
    /// </summary>
    public class Comp_BiosculpterPod_ReduceSeverityCycle : CompBiosculpterPod_Cycle
    {
        public new CompProperties_BiosculpterPod_ReduceSeverityCycle Props =>
            (CompProperties_BiosculpterPod_ReduceSeverityCycle)props;

        public override void CycleCompleted(Pawn occupant)
        {
            if (occupant == null || occupant.health?.hediffSet == null || Props?.hediffDef == null)
            {
                return;
            }

            Hediff hediff = occupant.health.hediffSet.GetFirstHediffOfDef(Props.hediffDef);
            if (hediff == null)
            {
                return;
            }

            float target = Props.reduceTo;
            if (target < 0f)
            {
                target = 0f;
            }
            else if (target > hediff.def.maxSeverity)
            {
                target = hediff.def.maxSeverity;
            }

            if (hediff.Severity > target)
            {
                hediff.Severity = target;
            }

            // de-cattle：清 Placation/Moody（joyous 为永久开关，仅降 Severity 不够）。
            if (Props.hediffDef == MilkCumDefOf.MC_CattleConditioning)
            {
                hediff.TryGetComp<HediffComp_MC_CattleMoodFactorTracker>()?.ClearPlacation();
            }
        }
    }
}
