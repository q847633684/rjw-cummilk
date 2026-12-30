using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Fluids;

public class JobDriver_RefuelFluidFeedMachine : JobDriver
{
    Building_FluidFeedMachine Machine => TargetA.Thing as Building_FluidFeedMachine;
    Thing FluidStack => TargetB.Thing;

    public override bool TryMakePreToilReservations(bool errorOnFailed)
    {
        return pawn.Reserve(TargetA, job, 1, -1, null, errorOnFailed)
            && pawn.Reserve(TargetB, job, 1, -1, null, errorOnFailed);
    }

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        this.FailOn(() => Machine == null || Machine.NutritionRemaining <= 0.001f);
        this.FailOnDespawnedNullOrForbidden(TargetIndex.B);

        yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.ClosestTouch);
        yield return Toils_Haul.StartCarryThing(TargetIndex.B, putRemainderInQueue: false, subtractNumTakenFromJobCount: false);
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.InteractionCell);

        Toil wait = Toils_General.Wait(40);
        wait.WithProgressBarToilDelay(TargetIndex.A);
        yield return wait;

        yield return Toils_General.Do(() =>
        {
            Thing carried = pawn.carryTracker?.CarriedThing;
            if (carried == null || Machine == null) return;
            Machine.AddFluidFromThing(carried);
            if (!carried.Destroyed && carried.stackCount > 0 && pawn.carryTracker.CarriedThing == carried)
            {
                pawn.carryTracker.TryDropCarriedThing(pawn.Position, ThingPlaceMode.Near, out _);
            }
        });
    }
}

/// <summary>
/// Voluntary feeding session following unified Head port access rules via AccessExecutor.
/// Unlocked hoods open automatically during feeding and close cleanly on finish.
/// </summary>
public class JobDriver_UseFluidFeedMachine : JobDriver
{
    const float NutritionPerPulse = 0.08f;
    const int PulseIntervalTicks = 20;

    bool _recordedIncrement;
    bool _fedAny;
    FluidFeedEntry _entrySnapshot;

    Building_FluidFeedMachine Machine => TargetA.Thing as Building_FluidFeedMachine;

    public override bool TryMakePreToilReservations(bool errorOnFailed)
    {
        return pawn.Reserve(TargetA, job, 1, -1, null, errorOnFailed);
    }

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        this.FailOn(() => Machine == null || !Machine.HasUsableFluidFor(pawn, forced: false, operatorPawn: pawn));

        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.InteractionCell);

        foreach (Toil prep in AccessExecutor.PreparePortToils(pawn, pawn, UnifiedBodyPort.Head, this))
            yield return prep;

        Toil feed = ToilMaker.MakeToil("FeedFromFluidMachine");
        feed.defaultCompleteMode = ToilCompleteMode.Never;
        feed.initAction = () =>
        {
            _entrySnapshot = Machine?.GetEntryFor(Machine.currentFluidDef);
            pawn.rotationTracker?.FaceTarget(TargetA);
        };
        feed.tickIntervalAction = delta =>
        {
            Building_FluidFeedMachine machine = Machine;
            Need_Food food = pawn.needs?.food;
            if (machine == null || food == null || !machine.HasUsableFluidFor(pawn, forced: false, operatorPawn: pawn))
            {
                EndJobWith(JobCondition.Succeeded);
                return;
            }
            if (food.CurLevel >= food.MaxLevel - 0.005f)
            {
                EndJobWith(JobCondition.Succeeded);
                return;
            }
            if (pawn.IsHashIntervalTick(PulseIntervalTicks, delta))
            {
                float given = machine.FeedPulse(pawn, forced: false, NutritionPerPulse, ref _recordedIncrement, operatorPawn: pawn);
                if (given > 0f) _fedAny = true;
                else EndJobWith(JobCondition.Succeeded);
            }
        };
        feed.AddFinishAction(() =>
        {
            if (_fedAny)
                Machine?.ApplyPostFeedThought(pawn, forced: false, _entrySnapshot);
        });
        yield return feed;
    }
}

/// <summary>
/// Warden-supervised forced feeding cycle for prisoners, slaves, or downed pawns.
/// Uses unified Head port access via AccessExecutor (keyholder temporarily opens locked hoods and restores on finish).
/// </summary>
public class JobDriver_ForceFluidFeedMachine : JobDriver
{
    const float NutritionPerPulse = 0.08f;
    const int PulseIntervalTicks = 20;

    bool _recordedIncrement;
    bool _fedAny;
    FluidFeedEntry _entrySnapshot;

    Pawn TargetPawn => TargetA.Thing as Pawn;
    Building_FluidFeedMachine Machine => TargetB.Thing as Building_FluidFeedMachine;

    public override bool TryMakePreToilReservations(bool errorOnFailed)
    {
        return pawn.Reserve(TargetA, job, 1, -1, null, errorOnFailed)
            && pawn.Reserve(TargetB, job, 1, -1, null, errorOnFailed);
    }

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(TargetIndex.B);
        this.FailOn(() => TargetPawn == null || TargetPawn.Destroyed || TargetPawn.Dead);
        this.FailOn(() => Machine == null || !Machine.HasUsableFluidFor(TargetPawn, forced: true, operatorPawn: pawn));

        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.ClosestTouch)
            .FailOnDespawnedNullOrForbidden(TargetIndex.A);
        yield return Toils_Haul.StartCarryThing(TargetIndex.A);
        yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.InteractionCell);

        yield return Toils_General.Do(() =>
        {
            Pawn target = TargetPawn;
            if (target != null && pawn.carryTracker?.CarriedThing == target)
                pawn.carryTracker.TryDropCarriedThing(Machine.InteractionCell, ThingPlaceMode.Direct, out _);
        });

        foreach (Toil prep in AccessExecutor.PrepareToils(new AccessRequest
        {
            Actor = pawn,
            Target = TargetPawn,
            TargetPorts = UnifiedBodyPort.Head,
            Intent = AccessIntent.Use,
            BypassWillingness = true
        }, this))
            yield return prep;

        Toil feed = ToilMaker.MakeToil("ForceFeedFluidMachine");
        feed.defaultCompleteMode = ToilCompleteMode.Never;
        feed.initAction = () =>
        {
            _entrySnapshot = Machine?.GetEntryFor(Machine.currentFluidDef);
            pawn.rotationTracker?.FaceTarget(TargetB);
        };
        feed.tickIntervalAction = delta =>
        {
            Pawn target = TargetPawn;
            Building_FluidFeedMachine machine = Machine;
            Need_Food food = target?.needs?.food;
            if (target == null || machine == null || food == null || !machine.HasUsableFluidFor(target, forced: true, operatorPawn: pawn))
            {
                EndJobWith(JobCondition.Succeeded);
                return;
            }
            if (food.CurLevel >= food.MaxLevel - 0.005f)
            {
                EndJobWith(JobCondition.Succeeded);
                return;
            }
            if (pawn.IsHashIntervalTick(PulseIntervalTicks, delta))
            {
                float given = machine.FeedPulse(target, forced: true, NutritionPerPulse, ref _recordedIncrement, operatorPawn: pawn);
                if (given > 0f) _fedAny = true;
                else EndJobWith(JobCondition.Succeeded);
            }
        };
        feed.AddFinishAction(() =>
        {
            if (_fedAny && TargetPawn != null)
                Machine?.ApplyPostFeedThought(TargetPawn, forced: true, _entrySnapshot);
        });
        yield return feed;
    }
}
