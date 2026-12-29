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
/// Right-click context menus for BodyFluid_LivingLatexTube and BodyFluid_FluidFeedMachine,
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
        if (BodyFluidDefOf.BodyFluid_EnterLivingLatexTube == null) yield break;
        if (!tube.IsPowered)
        {
            yield return new FloatMenuOption("BodyFluid.LivingLatexTube.MenuUnpowered".Translate(), null);
            yield break;
        }
        if (tube.HasOccupant)
        {
            yield return new FloatMenuOption("BodyFluid.LivingLatexTube.MenuOccupied".Translate(), null);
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
            ? "BodyFluid.LivingLatexTube.MenuEnterStasis".Translate()
            : "BodyFluid.LivingLatexTube.MenuEnterMaintenance".Translate();

        yield return new FloatMenuOption(label, () =>
        {
            Job job = JobMaker.MakeJob(BodyFluidDefOf.BodyFluid_EnterLivingLatexTube, tube);
            selPawn.jobs?.TryTakeOrderedJob(job, JobTag.Misc);
        });
    }

    static IEnumerable<FloatMenuOption> OptionsForFeedMachine(Pawn selPawn, Building_FluidFeedMachine machine)
    {
        if (BodyFluidDefOf.BodyFluid_UseFluidFeedMachine == null) yield break;
        if (!machine.IsPowered)
        {
            yield return new FloatMenuOption("BodyFluid.FluidFeedMachine.MenuUnpowered".Translate(), null);
            yield break;
        }
        if (machine.storedNutrition <= 0.001f || machine.currentFluidDef == null)
        {
            yield return new FloatMenuOption("BodyFluid.FluidFeedMachine.MenuEmpty".Translate(), null);
            yield break;
        }
        if (!machine.HasUsableFluidFor(selPawn, forced: false))
        {
            yield return new FloatMenuOption("BodyFluid.FluidFeedMachine.MenuDisallowed".Translate(), null);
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
            "BodyFluid.FluidFeedMachine.MenuUseVoluntary".Translate(machine.currentFluidDef.LabelCap),
            () =>
            {
                Job job = JobMaker.MakeJob(BodyFluidDefOf.BodyFluid_UseFluidFeedMachine, machine);
                selPawn.jobs?.TryTakeOrderedJob(job, JobTag.Misc);
            });
    }

    static IEnumerable<FloatMenuOption> OptionsForTargetPawn(Pawn selPawn, Pawn target)
    {
        if (selPawn.health?.capacities?.CapableOf(PawnCapacityDefOf.Manipulation) != true) yield break;
        if (!selPawn.CanReach(target, PathEndMode.ClosestTouch, Danger.Some)) yield break;
        if (!selPawn.CanReserve(target)) yield break;

        if (BodyFluidDefOf.BodyFluid_CarryToLivingLatexTube != null)
        {
            Building_LivingLatexTube tube = Building_LivingLatexTube.FindBestTubeForPawn(target, requireMatchAndFluid: false);
            if (tube != null && selPawn.CanReserve(tube))
            {
                yield return new FloatMenuOption(
                    "BodyFluid.LivingLatexTube.MenuCarryPawn".Translate(target.LabelShort),
                    () =>
                    {
                        Job job = JobMaker.MakeJob(BodyFluidDefOf.BodyFluid_CarryToLivingLatexTube, target, tube);
                        job.count = 1;
                        selPawn.jobs?.TryTakeOrderedJob(job, JobTag.Misc);
                    });
            }
        }

        if (BodyFluidDefOf.BodyFluid_ForceFluidFeedMachine != null && target.needs?.food != null)
        {
            Building_FluidFeedMachine machine = Building_FluidFeedMachine.FindBestMachineForPawn(target, forced: true);
            if (machine != null && selPawn.CanReserve(machine))
            {
                yield return new FloatMenuOption(
                    "BodyFluid.FluidFeedMachine.MenuForceFeedPawn".Translate(target.LabelShort),
                    () =>
                    {
                        Job job = JobMaker.MakeJob(BodyFluidDefOf.BodyFluid_ForceFluidFeedMachine, target, machine);
                        job.count = 1;
                        selPawn.jobs?.TryTakeOrderedJob(job, JobTag.Misc);
                    });
            }
        }
    }
}
