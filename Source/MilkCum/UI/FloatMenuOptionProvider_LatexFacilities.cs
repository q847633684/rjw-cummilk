using System.Collections.Generic;
using MilkCum.Core;
using MilkCum.Milk.Buildings;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.UI;

/// <summary>
/// Right-click context menus for MilkCum_LivingLatexTube and MilkCum_FluidFeedMachine,
/// supporting voluntary use by colonists (including locked/gagged hood wearers) and
/// warden-supervised placement / forced feeding of prisoners, slaves, and downed pawns.
/// </summary>
public class FloatMenuOptionProvider_LatexFacilities : FloatMenuOptionProvider
{
    protected override bool Drafted => false;
    protected override bool Undrafted => true;
    protected override bool Multiselect => false;
    protected override bool RequiresManipulation => false;
    protected override bool CanSelfTarget => false;
    protected override bool MechanoidCanDo => false;
    public override bool CanTargetDespawned => false;

    public override bool TargetThingValid(Thing thing, FloatMenuContext context)
    {
        if (!base.TargetThingValid(thing, context)) return false;
        return thing is Building_LivingLatexTube
            || thing is Building_FluidFeedMachine
            || thing is Pawn;
    }

    public override IEnumerable<FloatMenuOption> GetOptionsFor(Thing clickedThing, FloatMenuContext context)
    {
        Pawn selPawn = context.FirstSelectedPawn;
        if (selPawn == null || !selPawn.IsColonistPlayerControlled) yield break;

        if (clickedThing is Building_LivingLatexTube tube)
        {
            foreach (FloatMenuOption opt in OptionsForTube(selPawn, tube))
                yield return opt;
        }
        else if (clickedThing is Building_FluidFeedMachine machine)
        {
            foreach (FloatMenuOption opt in OptionsForFeedMachine(selPawn, machine))
                yield return opt;
        }
        else if (clickedThing is Pawn target && target != selPawn && IsEscortableTarget(target))
        {
            foreach (FloatMenuOption opt in OptionsForTargetPawn(selPawn, target))
                yield return opt;
        }
    }

    static bool IsEscortableTarget(Pawn p)
        => p != null && !p.Dead && p.Spawned && p.RaceProps?.Humanlike == true
            && (p.IsPrisonerOfColony || p.IsSlaveOfColony || p.Downed);

    static IEnumerable<FloatMenuOption> OptionsForTube(Pawn selPawn, Building_LivingLatexTube tube)
    {
        if (MilkCumDefOf.MilkCum_EnterLivingLatexTube == null) yield break;
        if (!tube.IsPowered)
        {
            yield return new FloatMenuOption("MilkCum.LivingLatexTube.MenuUnpowered".Translate(), null);
            yield break;
        }
        if (tube.HasOccupant)
        {
            yield return new FloatMenuOption("MilkCum.LivingLatexTube.MenuOccupied".Translate(), null);
            yield break;
        }
        if (!selPawn.CanReach(tube.InteractionCell, PathEndMode.OnCell, Danger.Some))
        {
            yield return new FloatMenuOption("CannotReach".Translate(), null);
            yield break;
        }
        if (!selPawn.CanReserve(tube))
        {
            yield return new FloatMenuOption("Reserved".Translate(), null);
            yield break;
        }

        string label = tube.tubeMode == TubeMode.Stasis
            ? "MilkCum.LivingLatexTube.MenuEnterStasis".Translate()
            : "MilkCum.LivingLatexTube.MenuEnterMaintenance".Translate();

        yield return new FloatMenuOption(label, () =>
        {
            Job job = JobMaker.MakeJob(MilkCumDefOf.MilkCum_EnterLivingLatexTube, tube);
            selPawn.jobs?.TryTakeOrderedJob(job, JobTag.Misc);
        });
    }

    static IEnumerable<FloatMenuOption> OptionsForFeedMachine(Pawn selPawn, Building_FluidFeedMachine machine)
    {
        if (MilkCumDefOf.MilkCum_UseFluidFeedMachine == null) yield break;
        if (!machine.IsPowered)
        {
            yield return new FloatMenuOption("MilkCum.FluidFeedMachine.MenuUnpowered".Translate(), null);
            yield break;
        }
        if (machine.storedNutrition <= 0.001f || machine.currentFluidDef == null)
        {
            yield return new FloatMenuOption("MilkCum.FluidFeedMachine.MenuEmpty".Translate(), null);
            yield break;
        }
        if (!machine.HasUsableFluidFor(selPawn, forced: false))
        {
            yield return new FloatMenuOption("MilkCum.FluidFeedMachine.MenuDisallowed".Translate(), null);
            yield break;
        }
        if (!selPawn.CanReach(machine.InteractionCell, PathEndMode.OnCell, Danger.Some))
        {
            yield return new FloatMenuOption("CannotReach".Translate(), null);
            yield break;
        }
        if (!selPawn.CanReserve(machine))
        {
            yield return new FloatMenuOption("Reserved".Translate(), null);
            yield break;
        }

        yield return new FloatMenuOption(
            "MilkCum.FluidFeedMachine.MenuUseVoluntary".Translate(machine.currentFluidDef.LabelCap),
            () =>
            {
                Job job = JobMaker.MakeJob(MilkCumDefOf.MilkCum_UseFluidFeedMachine, machine);
                selPawn.jobs?.TryTakeOrderedJob(job, JobTag.Misc);
            });
    }

    static IEnumerable<FloatMenuOption> OptionsForTargetPawn(Pawn selPawn, Pawn target)
    {
        if (selPawn.health?.capacities?.CapableOf(PawnCapacityDefOf.Manipulation) != true) yield break;
        if (!selPawn.CanReach(target, PathEndMode.ClosestTouch, Danger.Some)) yield break;
        if (!selPawn.CanReserve(target)) yield break;

        if (MilkCumDefOf.MilkCum_CarryToLivingLatexTube != null)
        {
            Building_LivingLatexTube tube = Building_LivingLatexTube.FindBestTubeForPawn(target, requireMatchAndFluid: false);
            if (tube != null && selPawn.CanReserve(tube))
            {
                yield return new FloatMenuOption(
                    "MilkCum.LivingLatexTube.MenuCarryPawn".Translate(target.LabelShort),
                    () =>
                    {
                        Job job = JobMaker.MakeJob(MilkCumDefOf.MilkCum_CarryToLivingLatexTube, target, tube);
                        job.count = 1;
                        selPawn.jobs?.TryTakeOrderedJob(job, JobTag.Misc);
                    });
            }
        }

        if (MilkCumDefOf.MilkCum_ForceFluidFeedMachine != null && target.needs?.food != null)
        {
            Building_FluidFeedMachine machine = Building_FluidFeedMachine.FindBestMachineForPawn(target, forced: true);
            if (machine != null && selPawn.CanReserve(machine))
            {
                yield return new FloatMenuOption(
                    "MilkCum.FluidFeedMachine.MenuForceFeedPawn".Translate(target.LabelShort),
                    () =>
                    {
                        Job job = JobMaker.MakeJob(MilkCumDefOf.MilkCum_ForceFluidFeedMachine, target, machine);
                        job.count = 1;
                        selPawn.jobs?.TryTakeOrderedJob(job, JobTag.Misc);
                    });
            }
        }
    }
}
