using System.Collections.Generic;
using BodyFluid.Core;
using RimWorld;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Latex;

public class JobDriver_EnterLatexRecPod : JobDriver
{
    Building_LatexRecreationPod Pod => TargetThingA as Building_LatexRecreationPod;

    public override bool TryMakePreToilReservations(bool errorOnFailed)
        => pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedOrNull(TargetIndex.A);
        this.FailOn(() => Pod == null || !Pod.IsPowered || Pod.HasOccupant);
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.InteractionCell);
        Toil enter = Toils_General.Wait(60, TargetIndex.A);
        enter.WithProgressBarToilDelay(TargetIndex.A);
        yield return enter;
        yield return Toils_General.Do(() => Pod?.TryAcceptPawn(pawn));
    }
}

public class JobDriver_CarryToLatexRecPod : JobDriver
{
    Pawn TargetPawn => TargetThingA as Pawn;
    Building_LatexRecreationPod Pod => TargetThingB as Building_LatexRecreationPod;

    public override bool TryMakePreToilReservations(bool errorOnFailed)
        => pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed)
           && pawn.Reserve(job.targetB, job, 1, -1, null, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDestroyedOrNull(TargetIndex.A);
        this.FailOnDestroyedOrNull(TargetIndex.B);
        this.FailOn(() => Pod == null || !Pod.IsPowered || Pod.HasOccupant);
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.OnCell);
        yield return Toils_Haul.StartCarryThing(TargetIndex.A);
        yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.InteractionCell);
        Toil load = Toils_General.Wait(80, TargetIndex.B);
        load.WithProgressBarToilDelay(TargetIndex.B);
        yield return load;
        yield return Toils_General.Do(() =>
        {
            Pawn target = TargetPawn;
            if (target == null) return;
            pawn.carryTracker.TryDropCarriedThing(pawn.Position, ThingPlaceMode.Near, out _);
            Pod?.TryAcceptPawn(target);
        });
    }
}

public class JobDriver_EnterLatexDisplayPod : JobDriver
{
    Building_LatexDisplayPod Pod => TargetThingA as Building_LatexDisplayPod;

    public override bool TryMakePreToilReservations(bool errorOnFailed)
        => pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedOrNull(TargetIndex.A);
        this.FailOn(() => Pod == null || !Pod.IsPowered || Pod.HasOccupant);
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.InteractionCell);
        Toil enter = Toils_General.Wait(60, TargetIndex.A);
        enter.WithProgressBarToilDelay(TargetIndex.A);
        yield return enter;
        yield return Toils_General.Do(() => Pod?.TryAcceptPawn(pawn));
    }
}

public class JobDriver_CarryToLatexDisplayPod : JobDriver
{
    Pawn TargetPawn => TargetThingA as Pawn;
    Building_LatexDisplayPod Pod => TargetThingB as Building_LatexDisplayPod;

    public override bool TryMakePreToilReservations(bool errorOnFailed)
        => pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed)
           && pawn.Reserve(job.targetB, job, 1, -1, null, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDestroyedOrNull(TargetIndex.A);
        this.FailOnDestroyedOrNull(TargetIndex.B);
        this.FailOn(() => Pod == null || !Pod.IsPowered || Pod.HasOccupant);
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.OnCell);
        yield return Toils_Haul.StartCarryThing(TargetIndex.A);
        yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.InteractionCell);
        Toil load = Toils_General.Wait(80, TargetIndex.B);
        load.WithProgressBarToilDelay(TargetIndex.B);
        yield return load;
        yield return Toils_General.Do(() =>
        {
            Pawn target = TargetPawn;
            if (target == null) return;
            pawn.carryTracker.TryDropCarriedThing(pawn.Position, ThingPlaceMode.Near, out _);
            Pod?.TryAcceptPawn(target);
        });
    }
}

public class JobDriver_RefuelLatexPool : JobDriver
{
    Building_LatexPool Pool => TargetThingA as Building_LatexPool;
    Thing Fluid => TargetThingB;

    public override bool TryMakePreToilReservations(bool errorOnFailed)
        => pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed)
           && pawn.Reserve(job.targetB, job, 1, -1, null, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedOrNull(TargetIndex.A);
        this.FailOnDestroyedOrNull(TargetIndex.B);
        this.FailOn(() => Pool == null || !Pool.AcceptsFluidThing(Fluid));
        yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.ClosestTouch);
        yield return Toils_Haul.StartCarryThing(TargetIndex.B, putRemainderInQueue: false, subtractNumTakenFromJobCount: true);
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
        Toil pour = Toils_General.Wait(90, TargetIndex.A);
        pour.WithProgressBarToilDelay(TargetIndex.A);
        yield return pour;
        yield return Toils_General.Do(() =>
        {
            Thing carried = pawn.carryTracker?.CarriedThing;
            if (carried == null || Pool == null) return;
            int added = Pool.AddFluidFromThing(carried);
            if (added > 0 && !carried.Destroyed && pawn.carryTracker.CarriedThing == carried)
                pawn.carryTracker.TryDropCarriedThing(pawn.Position, ThingPlaceMode.Near, out _);
        });
    }
}

public class JobDriver_SoakLatexPool : JobDriver
{
    Building_LatexPool Pool => TargetThingA as Building_LatexPool;

    public override bool TryMakePreToilReservations(bool errorOnFailed)
    {
        if (Pool == null) return false;
        return Pool.CurrentSoakerCount() < Pool.MaxSoakers;
    }

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedOrNull(TargetIndex.A);
        this.FailOn(() => Pool == null || Pool.storedAmount <= 0.01f);

        yield return Toils_Goto.GotoCell(TargetIndex.B, PathEndMode.OnCell);

        Toil soak = ToilMaker.MakeToil("SoakLatexPool");
        soak.defaultCompleteMode = ToilCompleteMode.Delay;
        soak.defaultDuration = 2500; // 1 hour per session (refreshed by joy)
        soak.socialMode = RandomSocialMode.Normal;
        soak.handlingFacing = true;
        soak.tickAction = () =>
        {
            if (Pool == null || Pool.storedAmount <= 0.01f)
            {
                EndJobWith(JobCondition.Succeeded);
                return;
            }
            if (pawn.IsHashIntervalTick(60))
                Pool.TickSoakerPulse(pawn);
            JoyUtility.JoyTickCheckEnd(pawn, 1, JoyTickFullJoyAction.EndJob, 1f, Pool);
        };
        yield return soak;
    }
}

public class JobDriver_DipMoldLatexSuit : JobDriver
{
    Building_LatexPool Pool => TargetThingA as Building_LatexPool;

    public override bool TryMakePreToilReservations(bool errorOnFailed)
        => pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedOrNull(TargetIndex.A);
        this.FailOn(() => Pool == null || Pool.fluidMode != PoolFluidMode.OrdinaryLatex || Pool.storedAmount < Building_LatexPool.DipMoldLatexCost);

        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
        Toil mold = Toils_General.Wait(300, TargetIndex.A);
        mold.WithProgressBarToilDelay(TargetIndex.A);
        yield return mold;
        yield return Toils_General.Do(() =>
        {
            if (Pool == null || Pool.fluidMode != PoolFluidMode.OrdinaryLatex) return;
            if (!Pool.TryConsumeFluid(Building_LatexPool.DipMoldLatexCost)) return;
            ThingDef suitDef = BodyFluidDefOf.BodyFluid_NanoSuit;
            if (suitDef == null) return;
            Thing suit = ThingMaker.MakeThing(suitDef);
            GenPlace.TryPlaceThing(suit, pawn.Position, pawn.Map, ThingPlaceMode.Near);
            Messages.Message("BodyFluid.LatexPool.DipMoldComplete".Translate(pawn.LabelShort), pawn, MessageTypeDefOf.PositiveEvent, false);
        });
    }
}
