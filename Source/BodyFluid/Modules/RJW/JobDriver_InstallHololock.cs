using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.RJW;

/// <summary>
/// 原地安装全息锁任务（90 ticks / 1.5 秒读条）：
/// TargetA = 穿戴者 Pawn 或地面目标衣物 Apparel；
/// TargetB = 待消耗的 Hololock（地面 / 背包 / 手持）；
/// TargetC = 目标衣物 Apparel 实例。
/// </summary>
public class JobDriver_InstallHololock : JobDriver
{
    public const int InstallDurationTicks = 90;

    public override bool TryMakePreToilReservations(bool errorOnFailed)
    {
        if (TargetA.Thing is Pawn targetPawn && targetPawn != pawn)
        {
            if (!pawn.Reserve(TargetA, job, 1, -1, null, errorOnFailed))
                return false;
        }
        else if (TargetA.Thing is Apparel groundApp && groundApp.Spawned)
        {
            if (!pawn.Reserve(TargetA, job, 1, -1, null, errorOnFailed))
                return false;
        }

        if (TargetB.Thing is Thing hololock && hololock.Spawned)
        {
            int maxPawns = hololock.def.stackLimit > 1 ? 10 : 1;
            int stackCount = hololock.def.stackLimit > 1 ? 1 : -1;
            if (!pawn.Reserve(hololock, job, maxPawns, stackCount, null, errorOnFailed))
                return false;
        }

        return true;
    }

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOn(() =>
        {
            if (TargetC.Thing is not Apparel targetApp || targetApp.Destroyed)
                return true;
            Comp_LockableApparel lockComp = targetApp.TryGetComp<Comp_LockableApparel>();
            if (lockComp == null || lockComp.IsLocked)
                return true;
            if (TargetA.Thing is Pawn tp)
                return tp.Dead || !tp.Spawned || tp.apparel?.WornApparel?.Contains(targetApp) != true;
            if (TargetA.Thing is Apparel ga)
                return !ga.Spawned || ga.Wearer != null;
            return true;
        });

        if (TargetB.Thing is Thing lockGround && lockGround.Spawned)
        {
            yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.ClosestTouch)
                .FailOnDespawnedNullOrForbidden(TargetIndex.B);
            yield return Toils_Haul.StartCarryThing(TargetIndex.B);
        }
        else if (TargetB.Thing != null && pawn.inventory?.Contains(TargetB.Thing) == true)
        {
            yield return Toils_Misc.TakeItemFromInventoryToCarrier(pawn, TargetIndex.B);
        }

        if (TargetA.Thing is Pawn targetPawn && targetPawn != pawn)
        {
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
        }
        else if (TargetA.Thing is Apparel)
        {
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.ClosestTouch)
                .FailOnDespawnedNullOrForbidden(TargetIndex.A);
        }

        Toil wait = Toils_General.Wait(InstallDurationTicks, TargetIndex.A);
        wait.WithProgressBarToilDelay(TargetIndex.A);
        wait.PlaySoundAtEnd(SoundDefOf.Click);
        if (TargetA.Thing is Pawn otherPawn && otherPawn != pawn)
        {
            wait.AddPreInitAction(() =>
            {
                if (!otherPawn.Dead && !otherPawn.Downed && !otherPawn.InBed())
                    PawnUtility.ForceWait(otherPawn, InstallDurationTicks, null, true, true);
            });
            wait.FailOn(() => !pawn.Position.AdjacentTo8WayOrInside(otherPawn.Position));
        }
        yield return wait;

        yield return Toils_General.Do(() =>
        {
            Apparel targetApp = TargetC.Thing as Apparel;
            Comp_LockableApparel lockComp = targetApp?.TryGetComp<Comp_LockableApparel>();
            if (lockComp == null || lockComp.IsLocked) return;

            ThingDef lockDef = RjwBondageHelper.HololockDef;
            Thing hololock = pawn.carryTracker?.CarriedThing?.def == lockDef
                ? pawn.carryTracker.CarriedThing
                : (TargetB.Thing is { Destroyed: false } tb && tb.def == lockDef
                    ? tb
                    : Comp_LockableApparel.FindThingOfDefOnPawn(pawn, lockDef));
            if (hololock == null || hololock.Destroyed) return;

            lockComp.LockWithNewKey(pawn, hololock);
        });
    }
}
