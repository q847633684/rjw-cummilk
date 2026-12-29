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

public class JobDriver_SemiAssimAttachSterileBag : JobDriver
{
    Thing Bag => job.targetA.Thing;

    public override bool TryMakePreToilReservations(bool errorOnFailed)
        => pawn.Reserve(Bag, job, 1, -1, null, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedOrNull(TargetIndex.A);
        this.FailOn(() => !FluidPhysiologyUtility.NeedsAssimResupply(pawn, out _));
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
        yield return Toils_General.Do(AttachAndHang);
    }

    void AttachAndHang()
    {
        Thing bag = Bag;
        if (bag == null) return;
        if (!CatheterUtility.TryGetActiveCatheter(pawn, out _, out _, out _, out _))
            return;
        if (bag.Spawned && pawn.inventory?.innerContainer != null
            && !pawn.inventory.innerContainer.TryAdd(bag))
            return;
        if (CatheterUtility.TryAttachBag(pawn, bag, byKeyholder: false, out _, notifyManual: false))
            CatheterUtility.TrySetHang(pawn, BagHangPosition.HighInfuse, byKeyholder: false);
    }
}