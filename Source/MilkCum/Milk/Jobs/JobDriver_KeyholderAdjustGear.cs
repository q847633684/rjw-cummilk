using System;
using System.Collections.Generic;
using MilkCum.Core;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.Jobs;

/// <summary>
/// 持钥人走近穿戴者 1.5 秒（90 ticks）原地读条调整纳米衣或上锁便携泵的任务。
/// </summary>
public class JobDriver_KeyholderAdjustGear : JobDriver
{
    public const int AdjustDurationTicks = 90;

    static readonly Dictionary<int, Action> PendingActions = new();

    public static bool QueueAction(Pawn actor, Pawn target, Action onComplete)
    {
        if (actor == null || target == null || onComplete == null) return false;
        if (actor.Dead || target.Dead || !actor.Spawned || !target.Spawned) return false;
        if (!actor.CanReach(target, PathEndMode.Touch, Danger.Some)) return false;

        JobDef def = MilkCumDefOf.MilkCum_KeyholderAdjustGear;
        if (def == null || actor.jobs == null)
            return false;

        PendingActions[actor.thingIDNumber] = onComplete;
        Job job = JobMaker.MakeJob(def, target);
        if (!actor.jobs.TryTakeOrderedJob(job, JobTag.Misc))
        {
            PendingActions.Remove(actor.thingIDNumber);
            return false;
        }
        return true;
    }

    public override bool TryMakePreToilReservations(bool errorOnFailed)
    {
        return TargetA.Thing is not Pawn targetPawn
               || targetPawn == pawn
               || pawn.Reserve(TargetA, job, 1, -1, null, errorOnFailed);
    }

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedOrNull(TargetIndex.A);
        this.FailOn(() => TargetA.Pawn == null || TargetA.Pawn.Dead);

        AddFinishAction(_ => PendingActions.Remove(pawn.thingIDNumber));

        if (TargetA.Pawn != pawn)
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);

        Toil wait = Toils_General.Wait(AdjustDurationTicks, TargetIndex.A);
        wait.WithProgressBarToilDelay(TargetIndex.A);
        wait.PlaySoundAtEnd(SoundDefOf.Click);
        if (TargetA.Pawn is Pawn other && other != pawn)
        {
            wait.AddPreInitAction(() =>
            {
                if (!other.Dead && !other.Downed && !other.InBed())
                    PawnUtility.ForceWait(other, AdjustDurationTicks, null, true, true);
            });
            wait.FailOn(() => !pawn.Position.AdjacentTo8WayOrInside(other.Position));
        }
        yield return wait;

        yield return Toils_General.Do(() =>
        {
            if (PendingActions.TryGetValue(pawn.thingIDNumber, out Action action))
            {
                PendingActions.Remove(pawn.thingIDNumber);
                action?.Invoke();
            }
        });
    }
}
