using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace BodyFluid.Lactation;

/// <summary>4.2 将单产主极优母乳装入恒温熟成乳桶。</summary>
public class JobDriver_FillMilkAgingCask : JobDriver
{
    const TargetIndex CaskInd = TargetIndex.A;
    const TargetIndex MilkInd = TargetIndex.B;
    const int WorkTicks = 180;

    Thing CaskThing => job.GetTarget(CaskInd).Thing;
    Comp_MilkAgingCask Cask => CaskThing?.TryGetComp<Comp_MilkAgingCask>();
    Thing Milk => job.GetTarget(MilkInd).Thing;

    public override bool TryMakePreToilReservations(bool errorOnFailed)
    {
        return pawn.Reserve(CaskThing, job, 1, -1, null, errorOnFailed)
            && pawn.Reserve(Milk, job, 1, -1, null, errorOnFailed);
    }

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(CaskInd);
        this.FailOnBurningImmobile(CaskInd);
        this.FailOn(() => Cask == null || Cask.ReadyToHarvest || Cask.SpaceLeft <= 0);

        yield return Toils_General.DoAtomic(() =>
        {
            if (Cask != null)
                job.count = Cask.SpaceLeft;
        });

        Toil reserveMilk = Toils_Reserve.Reserve(MilkInd);
        yield return reserveMilk;
        yield return Toils_Goto.GotoThing(MilkInd, PathEndMode.ClosestTouch)
            .FailOnDespawnedNullOrForbidden(MilkInd)
            .FailOnSomeonePhysicallyInteracting(MilkInd);
        yield return Toils_Haul.StartCarryThing(MilkInd, putRemainderInQueue: false, subtractNumTakenFromJobCount: true)
            .FailOnDestroyedNullOrForbidden(MilkInd);
        yield return Toils_Goto.GotoThing(CaskInd, PathEndMode.Touch);
        yield return Toils_General.Wait(WorkTicks)
            .FailOnDestroyedNullOrForbidden(MilkInd)
            .FailOnDestroyedNullOrForbidden(CaskInd)
            .FailOnCannotTouch(CaskInd, PathEndMode.Touch)
            .WithProgressBarToilDelay(CaskInd);
        yield return Toils_General.DoAtomic(() =>
        {
            if (Cask == null || Milk == null || Milk.Destroyed) return;
            Cask.AddMilk(Milk);
        });
    }
}

/// <summary>4.2 从恒温熟成乳桶取出熟成臻选乳品并搬运入库。</summary>
public class JobDriver_TakeAgedMilkFromCask : JobDriver
{
    const TargetIndex CaskInd = TargetIndex.A;
    const TargetIndex ProductInd = TargetIndex.B;
    const TargetIndex StorageCellInd = TargetIndex.C;
    const int WorkTicks = 180;

    Thing CaskThing => job.GetTarget(CaskInd).Thing;
    Comp_MilkAgingCask Cask => CaskThing?.TryGetComp<Comp_MilkAgingCask>();

    public override bool TryMakePreToilReservations(bool errorOnFailed)
    {
        return pawn.Reserve(CaskThing, job, 1, -1, null, errorOnFailed);
    }

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(CaskInd);
        this.FailOnBurningImmobile(CaskInd);

        yield return Toils_Goto.GotoThing(CaskInd, PathEndMode.Touch);
        yield return Toils_General.Wait(WorkTicks)
            .FailOnDestroyedNullOrForbidden(CaskInd)
            .FailOnCannotTouch(CaskInd, PathEndMode.Touch)
            .FailOn(() => Cask == null || !Cask.ReadyToHarvest)
            .WithProgressBarToilDelay(CaskInd);

        Toil takeOut = ToilMaker.MakeToil("TakeOutAgedMilk");
        takeOut.initAction = () =>
        {
            Thing product = Cask?.TakeOutAgedProduct();
            if (product == null)
            {
                EndJobWith(JobCondition.Incompletable);
                return;
            }
            GenPlace.TryPlaceThing(product, pawn.Position, Map, ThingPlaceMode.Near);
            StoragePriority curPrio = StoreUtility.CurrentStoragePriorityOf(product);
            if (StoreUtility.TryFindBestBetterStoreCellFor(product, pawn, Map, curPrio, pawn.Faction, out IntVec3 cell))
            {
                job.SetTarget(StorageCellInd, cell);
                job.SetTarget(ProductInd, product);
                job.count = product.stackCount;
            }
            else
            {
                EndJobWith(JobCondition.Succeeded);
            }
        };
        takeOut.defaultCompleteMode = ToilCompleteMode.Instant;
        yield return takeOut;

        yield return Toils_Reserve.Reserve(ProductInd);
        yield return Toils_Reserve.Reserve(StorageCellInd);
        yield return Toils_Goto.GotoThing(ProductInd, PathEndMode.ClosestTouch);
        yield return Toils_Haul.StartCarryThing(ProductInd);
        Toil carry = Toils_Haul.CarryHauledThingToCell(StorageCellInd);
        yield return carry;
        yield return Toils_Haul.PlaceHauledThingInCell(StorageCellInd, carry, storageMode: true);
    }
}
