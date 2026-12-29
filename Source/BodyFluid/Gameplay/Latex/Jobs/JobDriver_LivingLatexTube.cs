using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Latex;

public class JobDriver_RefuelLivingLatexTube : JobDriver
{
    Building_LivingLatexTube Tube => TargetA.Thing as Building_LivingLatexTube;
    Thing FluidStack => TargetB.Thing;

    public override bool TryMakePreToilReservations(bool errorOnFailed)
    {
        return pawn.Reserve(TargetA, job, 1, -1, null, errorOnFailed)
            && pawn.Reserve(TargetB, job, 1, -1, null, errorOnFailed);
    }

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        this.FailOn(() => Tube == null || Tube.SpaceRemainingInt <= 0);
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
            if (carried == null || Tube == null) return;
            Tube.AddFluidFromThing(carried);
            if (!carried.Destroyed && carried.stackCount > 0 && pawn.carryTracker.CarriedThing == carried)
            {
                pawn.carryTracker.TryDropCarriedThing(pawn.Position, ThingPlaceMode.Near, out _);
            }
        });
    }
}

public class JobDriver_EnterLivingLatexTube : JobDriver
{
    Building_LivingLatexTube Tube => TargetA.Thing as Building_LivingLatexTube;

    public override bool TryMakePreToilReservations(bool errorOnFailed)
    {
        return pawn.Reserve(TargetA, job, 1, -1, null, errorOnFailed);
    }

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        this.FailOn(() => Tube == null || Tube.HasOccupant || !Tube.IsPowered);

        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.InteractionCell);

        Toil wait = Toils_General.Wait(30);
        wait.WithProgressBarToilDelay(TargetIndex.A);
        yield return wait;

        yield return Toils_General.Do(() =>
        {
            Building_LivingLatexTube tube = Tube;
            if (tube == null || tube.HasOccupant || !tube.IsPowered) return;
            tube.TryAcceptPawn(pawn);
        });
    }
}

public class JobDriver_CarryToLivingLatexTube : JobDriver
{
    Pawn TargetPawn => TargetA.Thing as Pawn;
    Building_LivingLatexTube Tube => TargetB.Thing as Building_LivingLatexTube;

    public override bool TryMakePreToilReservations(bool errorOnFailed)
    {
        return pawn.Reserve(TargetA, job, 1, -1, null, errorOnFailed)
            && pawn.Reserve(TargetB, job, 1, -1, null, errorOnFailed);
    }

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(TargetIndex.B);
        this.FailOn(() => Tube == null || Tube.HasOccupant || !Tube.IsPowered);
        this.FailOn(() => TargetPawn == null || TargetPawn.Destroyed || TargetPawn.Dead);

        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.ClosestTouch)
            .FailOnDespawnedNullOrForbidden(TargetIndex.A);
        yield return Toils_Haul.StartCarryThing(TargetIndex.A);
        yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.InteractionCell);

        Toil wait = Toils_General.Wait(30);
        wait.WithProgressBarToilDelay(TargetIndex.B);
        yield return wait;

        yield return Toils_General.Do(() =>
        {
            Pawn target = TargetPawn;
            Building_LivingLatexTube tube = Tube;
            if (target == null || tube == null || tube.HasOccupant || !tube.IsPowered) return;
            pawn.carryTracker?.innerContainer?.Remove(target);
            tube.TryAcceptPawn(target);
        });
    }
}
