using System.Collections.Generic;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.Jobs;
public class JobDriver_ActiveSuckle : JobDriver
{
    private const float MaxChaseDistance = 45f;
    private const float MinFullness = 0.01f;

    private Pawn Target => (Pawn)TargetA.Thing;
    private bool HasPrivateSpot => TargetB.IsValid && !TargetB.HasThing;

    public override bool TryMakePreToilReservations(bool errorOnFailed)
    {
        return this.pawn.Reserve(Target, this.job, 1, -1, null, errorOnFailed, false) && this.pawn.Reserve(pawn, this.job, 1, -1, null, errorOnFailed, false);
    }
    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDestroyedOrNull(TargetIndex.A);
        this.FailOn(() => TargetUnavailableOrTooFar());
        if (HasPrivateSpot)
        {
            yield return SendPartnerToPrivateSpot();
            yield return Toils_Goto.GotoCell(TargetIndex.B, PathEndMode.OnCell)
                .FailOn(() => TargetUnavailableOrTooFar());
            yield return AwaitPartnerNearPrivateSpot();
        }
        else
        {
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.ClosestTouch)
                .FailOnDestroyedNullOrForbidden(TargetIndex.A)
                .FailOnSomeonePhysicallyInteracting(TargetIndex.A)
                .FailOn(() => TargetUnavailableOrTooFar());
        }
        yield return ChildcareHelper.ActiveSuckle(Target, this.pawn, ReadyForNextToil);
    }

    private Toil SendPartnerToPrivateSpot()
    {
        Toil toil = ToilMaker.MakeToil("SendPartnerToPrivateSpot");
        toil.initAction = delegate
        {
            IntVec3 dest = TargetB.Cell;
            if (!dest.IsValid || Target == null) return;
            if (!Target.CanReach(dest, PathEndMode.OnCell, Danger.Deadly)) return;
            Job go = JobMaker.MakeJob(JobDefOf.Goto, dest);
            go.locomotionUrgency = LocomotionUrgency.Jog;
            Target.jobs.StartJob(go, JobCondition.InterruptForced, null, false, true, null, null, false, false);
        };
        toil.defaultCompleteMode = ToilCompleteMode.Instant;
        return toil;
    }

    private Toil AwaitPartnerNearPrivateSpot()
    {
        int awaitStart = Find.TickManager.TicksGame;
        Toil toil = ToilMaker.MakeToil("AwaitPartnerNearPrivateSpot");
        toil.tickIntervalAction = delegate
        {
            if (Target == null) return;
            bool nearEachOther = Target.Position.DistanceTo(pawn.Position) <= 2f;
            bool bothNearSpot = Target.Position.DistanceTo(TargetB.Cell) <= 2f
                && pawn.Position.DistanceTo(TargetB.Cell) <= 2f;
            // 约 10 秒仍汇合不上则就地开始，避免卡死
            bool timedOut = Find.TickManager.TicksGame - awaitStart > 600;
            if (nearEachOther || bothNearSpot || timedOut)
                ReadyForNextToil();
        };
        toil.FailOn(() => TargetUnavailableOrTooFar());
        toil.defaultCompleteMode = ToilCompleteMode.Never;
        return toil;
    }

    private bool TargetUnavailableOrTooFar()
    {
        Pawn t = Target;
        if (t == null || t.Destroyed)
            return true;
        if (t.IsHardBusyForCasualNursing())
            return true;
        bool allowSleep = pawn.IsLovePartnerOf(t);
        if (t.CurrentBed() != null && t.InBed() && !allowSleep)
            return true;
        if (t.LactatingHediffComp() is not HediffComp_EqualMilkingLactating lactating || !lactating.CanActivate)
            return true;
        if ((t.CompEquallyMilkable()?.Fullness ?? 0f) < MinFullness)
            return true;
        if (HasPrivateSpot)
        {
            IntVec3 b = TargetB.Cell;
            // 约会点行程中：任一方远离 B 过远才中止（避免双方分头走时误判互距）
            if (pawn.Position.DistanceTo(b) > MaxChaseDistance && t.Position.DistanceTo(b) > MaxChaseDistance)
                return true;
            return false;
        }
        return pawn.Position.DistanceTo(t.Position) > MaxChaseDistance;
    }
}
