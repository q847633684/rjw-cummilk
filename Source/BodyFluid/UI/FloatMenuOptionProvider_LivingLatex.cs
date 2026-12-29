using System;
using System.Collections.Generic;
using BodyFluid.Core;
using RimWorld;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.UI;

/// <summary>
/// Right-click context menu for field emergency smear repair of worn living latex suits
/// using a matching-producer ground BodyFluid_LivingLatex stack.
/// </summary>
public class FloatMenuOptionProvider_LivingLatex : FloatMenuOptionProvider
{
    protected override bool Drafted => true;
    protected override bool Undrafted => true;
    protected override bool Multiselect => false;
    protected override bool RequiresManipulation => true;
    protected override bool CanSelfTarget => false;
    protected override bool MechanoidCanDo => false;
    public override bool CanTargetDespawned => false;

    public override bool TargetThingValid(Thing thing, FloatMenuContext context)
    {
        if (!base.TargetThingValid(thing, context)) return false;
        if (thing == null || !thing.Spawned) return false;
        if (BodyFluidDefOf.BodyFluid_LivingLatex == null || thing.def != BodyFluidDefOf.BodyFluid_LivingLatex)
            return false;
        return thing.TryGetComp<Comp_LivingLatexFluid>() != null;
    }

    public override IEnumerable<FloatMenuOption> GetOptionsFor(Thing clickedThing, FloatMenuContext context)
    {
        Pawn selPawn = context.FirstSelectedPawn;
        if (selPawn == null || selPawn.Faction != Faction.OfPlayer) yield break;
        if (BodyFluidDefOf.BodyFluid_FieldRepairLivingLatex == null) yield break;
        if (selPawn.apparel?.WornApparel == null) yield break;
        if (!selPawn.CanReach(clickedThing, PathEndMode.ClosestTouch, Danger.Some)) yield break;
        if (!selPawn.CanReserve(clickedThing)) yield break;

        List<Apparel> worn = selPawn.apparel.WornApparel;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            if (ap == null || ap.def?.useHitPoints != true) continue;
            if (ap.HitPoints >= ap.MaxHitPoints) continue;
            if (ap.TryGetComp<Comp_LivingLatexSuit>() == null) continue;
            if (!Comp_LivingLatexSuit.ProducerMatches(clickedThing, ap)) continue;

            int missingHp = ap.MaxHitPoints - ap.HitPoints;
            int needed = Comp_LivingLatexSuit.RepairCostFor(missingHp);
            int planned = Math.Min(needed, clickedThing.stackCount);
            Apparel targetSuit = ap;
            string repairLabel = "BodyFluid.LivingLatex.FieldRepairOption".Translate(targetSuit.LabelCap, planned, needed);
            if (BodyFluid.Lactation.BodyPortResolver.IsWearingArmbinder(selPawn))
            {
                yield return new FloatMenuOption(repairLabel + " (" + "BodyFluid.FailArmbinderHands".Translate() + ")", null);
                continue;
            }
            yield return new FloatMenuOption(
                repairLabel,
                () =>
                {
                    if (clickedThing.Destroyed || !clickedThing.Spawned) return;
                    if (targetSuit.Destroyed || targetSuit.Wearer != selPawn) return;
                    if (targetSuit.HitPoints >= targetSuit.MaxHitPoints) return;
                    Job job = JobMaker.MakeJob(BodyFluidDefOf.BodyFluid_FieldRepairLivingLatex, clickedThing);
                    job.count = targetSuit.thingIDNumber;
                    selPawn.jobs?.TryTakeOrderedJob(job, JobTag.Misc);
                });
        }
    }
}
