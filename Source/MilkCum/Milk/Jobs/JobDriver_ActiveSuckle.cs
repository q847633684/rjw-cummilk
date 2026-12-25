using System.Collections.Generic;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.Jobs;
public class JobDriver_ActiveSuckle : JobDriver
{
    private const float MaxChaseDistance = 45f;
    // 仅 FailOn 中断门槛；出发门槛在 JobGiver（0.2）。吸奶中途水位跌破 0.2 仍应继续吸完
    private const float MinFullness = 0.01f;
    private const int PartnerWaitTicks = 800;

    private Pawn Target => (Pawn)TargetA.Thing;
    private bool HasPrivateSpot => TargetB.IsValid && !TargetB.HasThing;

    public override bool TryMakePreToilReservations(bool errorOnFailed)
    {
        return this.pawn.Reserve(Target, this.job, 1, -1, null, errorOnFailed, false) && this.pawn.Reserve(pawn, this.job, 1, -1, null, errorOnFailed, false);
    }
    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDestroyedOrNull(TargetIndex.A);
        this.FailOn(() => (pawn.RaceProps.Humanlike && !pawn.IsAdult())
            || (Target?.RaceProps.Humanlike == true && !Target.IsAdult()));
        this.FailOn(() => TargetUnavailableOrTooFar());
        this.FailOn(() => !MilkCum.Milk.Permissions.AccessPolicy.CanUsePort(pawn, Target, MilkCum.Milk.Data.UnifiedBodyPort.Breasts, out _, actorPort: MilkCum.Milk.Data.UnifiedBodyPort.Head));
        this.FailOn(() => !NanoBodysuitUtility.CanQueryMouth(pawn));
        if (HasPrivateSpot)
        {
            yield return SendPartnerToPrivateSpot();
            // 自己走向约会点期间也要钉住对方，否则对方 Goto 结束后会 Idle 被别的工作拉走
            Toil gotoSpot = Toils_Goto.GotoCell(TargetIndex.B, PathEndMode.OnCell)
                .FailOn(() => TargetUnavailableOrTooFar());
            gotoSpot.tickIntervalAction = delegate { KeepPartnerWaitingAtSpot(); };
            yield return gotoSpot;
            yield return AwaitPartnerNearPrivateSpot();
        }
        else
        {
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.ClosestTouch)
                .FailOnDestroyedNullOrForbidden(TargetIndex.A)
                .FailOnSomeonePhysicallyInteracting(TargetIndex.A)
                .FailOn(() => TargetUnavailableOrTooFar());
        }
        foreach (Toil prep in MilkCum.Milk.Permissions.AccessExecutor.PreparePortToils(pawn, Target, MilkCum.Milk.Data.UnifiedBodyPort.Breasts, this, actorPort: MilkCum.Milk.Data.UnifiedBodyPort.Head))
            yield return prep;
        yield return ChildcareHelper.ActiveSuckle(Target, this.pawn, ReadyForNextToil);
    }

    private Toil SendPartnerToPrivateSpot()
    {
        Toil toil = ToilMaker.MakeToil("SendPartnerToPrivateSpot");
        toil.initAction = delegate
        {
            IntVec3 dest = TargetB.Cell;
            if (!dest.IsValid || Target == null) return;
            if (!Target.CanReach(dest, PathEndMode.OnCell, Danger.Some)) return;
            // 已在约会点：直接原地等，避免 Goto 结束立刻 Idle 走开
            if (Target.Position.DistanceTo(dest) <= 2f)
            {
                PawnUtility.ForceWait(Target, PartnerWaitTicks, pawn, true);
                return;
            }
            Job go = JobMaker.MakeJob(JobDefOf.Goto, dest);
            go.locomotionUrgency = LocomotionUrgency.Jog;
            Target.jobs.StartJob(go, JobCondition.InterruptForced, null, false, true, null, null, false, false);
        };
        toil.defaultCompleteMode = ToilCompleteMode.Instant;
        return toil;
    }

    private Toil AwaitPartnerNearPrivateSpot()
    {
        int awaitStart = 0;
        Toil toil = ToilMaker.MakeToil("AwaitPartnerNearPrivateSpot");
        toil.initAction = delegate
        {
            // 必须在本 toil 开始时计时；写在 MakeNewToils 会把 Goto B 的路程算进 600 tick
            awaitStart = Find.TickManager.TicksGame;
        };
        toil.tickIntervalAction = delegate
        {
            if (Target == null) return;
            KeepPartnerWaitingAtSpot();
            bool nearEachOther = Target.Position.DistanceTo(pawn.Position) <= 2f;
            bool bothNearSpot = Target.Position.DistanceTo(TargetB.Cell) <= 2f
                && pawn.Position.DistanceTo(TargetB.Cell) <= 2f;
            bool timedOut = Find.TickManager.TicksGame - awaitStart > 600;
            if (nearEachOther || bothNearSpot || timedOut)
                ReadyForNextToil();
        };
        toil.FailOn(() => TargetUnavailableOrTooFar());
        toil.defaultCompleteMode = ToilCompleteMode.Never;
        return toil;
    }

    /// <summary>目标先到约会点后 Goto 会结束变 Idle；改为短等，避免被别的工作拉走。</summary>
    private void KeepPartnerWaitingAtSpot()
    {
        Pawn t = Target;
        if (t == null || !TargetB.IsValid) return;
        if (t.Position.DistanceTo(TargetB.Cell) > 2f) return;
        JobDef cur = t.CurJobDef;
        if (cur == JobDefOf.Wait_MaintainPosture || cur == JobDefOf.Wait)
            return;
        if (cur == JobDefOf.Goto) return; // 仍在走完最后一格
        PawnUtility.ForceWait(t, PartnerWaitTicks, pawn, true);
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
        if (t.LactatingHediffComp() is not HediffComp_MilkCumLactating lactating || !lactating.CanActivate)
            return true;
        if ((t.CompMilkCumMilkable()?.TotalPoolEquivalent() ?? t.LactatingHediffComp()?.Charge ?? 0f) < MinFullness)
            return true;
        if (HasPrivateSpot)
        {
            IntVec3 b = TargetB.Cell;
            if (pawn.Position.DistanceTo(b) > MaxChaseDistance && t.Position.DistanceTo(b) > MaxChaseDistance)
                return true;
            return false;
        }
        return pawn.Position.DistanceTo(t.Position) > MaxChaseDistance;
    }
}
