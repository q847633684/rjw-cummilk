using System;
using System.Collections.Generic;
using BodyFluid.Core;
using RimWorld;
using Verse;
using Verse.AI;

namespace BodyFluid.Gear;

/// <summary>
/// 持钥人走近穿戴者 1.5 秒（90 ticks）原地读条调整纳米衣或上锁便携泵的任务。
/// </summary>
public class JobDriver_KeyholderAdjustGear : JobDriver
{
    public const int AdjustDurationTicks = 90;

    static readonly Dictionary<int, Action> PendingActions = new();

    internal static void ClearTransientCaches() => PendingActions.Clear();

    public static bool TryGetPendingAdjuster(Pawn target, out Pawn actor)
    {
        actor = null;
        if (target?.Map?.mapPawns == null) return false;
        JobDef def = BodyFluidDefOf.BodyFluid_KeyholderAdjustGear;
        if (def == null) return false;
        IReadOnlyList<Pawn> pawns = target.Map.mapPawns.AllPawnsSpawned;
        for (int i = 0; i < pawns.Count; i++)
        {
            Pawn p = pawns[i];
            if (p?.jobs == null) continue;
            if (IsAdjustJob(p.CurJob, def, target))
            {
                actor = p;
                return true;
            }
            if (p.jobs.jobQueue == null) continue;
            foreach (QueuedJob queued in p.jobs.jobQueue)
            {
                if (!IsAdjustJob(queued?.job, def, target)) continue;
                actor = p;
                return true;
            }
        }
        return false;
    }

    static bool IsAdjustJob(Job job, JobDef def, Pawn target)
        => job != null && job.def == def && job.targetA.Thing == target;

    public static bool QueueAction(Pawn actor, Pawn target, Action onComplete)
    {
        if (actor == null || target == null || onComplete == null) return false;
        if (actor.Dead || target.Dead || !actor.Spawned || !target.Spawned) return false;
        if (!actor.CanReach(target, PathEndMode.Touch, Danger.Some)) return false;

        JobDef def = BodyFluidDefOf.BodyFluid_KeyholderAdjustGear;
        if (def == null || actor.jobs == null)
            return false;

        PruneOrphanedActions();
        Job job = JobMaker.MakeJob(def, target);
        PendingActions[job.loadID] = onComplete;
        if (!actor.jobs.TryTakeOrderedJob(job, JobTag.Misc))
        {
            PendingActions.Remove(job.loadID);
            return false;
        }
        return true;
    }

    public static bool QueueThingAction(Pawn actor, Thing target, Action onComplete)
    {
        if (actor == null || target == null || onComplete == null) return false;
        if (actor.Dead || target.Destroyed || !actor.Spawned || !target.Spawned) return false;
        if (!actor.CanReach(target, PathEndMode.ClosestTouch, Danger.Some)) return false;

        JobDef def = BodyFluidDefOf.BodyFluid_KeyholderAdjustGear;
        if (def == null || actor.jobs == null)
            return false;

        PruneOrphanedActions();
        Job job = JobMaker.MakeJob(def, target);
        PendingActions[job.loadID] = onComplete;
        if (!actor.jobs.TryTakeOrderedJob(job, JobTag.Misc))
        {
            PendingActions.Remove(job.loadID);
            return false;
        }
        return true;
    }

    internal static void PruneOrphanedActions()
    {
        if (PendingActions.Count == 0) return;
        var live = new HashSet<int>();
        if (Find.Maps != null)
        {
            for (int m = 0; m < Find.Maps.Count; m++)
            {
                Map map = Find.Maps[m];
                if (map?.mapPawns == null) continue;
                foreach (Pawn p in map.mapPawns.AllPawnsSpawned)
                    CollectLiveJobIds(p, live);
            }
        }

        var stale = new List<int>();
        foreach (int id in PendingActions.Keys)
        {
            if (!live.Contains(id)) stale.Add(id);
        }
        for (int i = 0; i < stale.Count; i++)
            PendingActions.Remove(stale[i]);
    }

    static void CollectLiveJobIds(Pawn pawn, HashSet<int> live)
    {
        if (pawn?.jobs == null) return;
        if (pawn.CurJob != null) live.Add(pawn.CurJob.loadID);
        if (pawn.jobs.jobQueue == null) return;
        foreach (QueuedJob queued in pawn.jobs.jobQueue)
        {
            if (queued?.job != null) live.Add(queued.job.loadID);
        }
    }

    public override bool TryMakePreToilReservations(bool errorOnFailed)
    {
        return TargetA.Thing == pawn
               || pawn.Reserve(TargetA, job, 1, -1, null, errorOnFailed);
    }

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedOrNull(TargetIndex.A);
        this.FailOn(() => TargetA.Thing is Pawn tp && tp.Dead);

        AddFinishAction(_ => { if (job != null) PendingActions.Remove(job.loadID); });

        if (TargetA.Thing is Pawn targetPawn)
        {
            if (targetPawn != pawn)
                yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
        }
        else
        {
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.ClosestTouch);
        }

        Toil wait = Toils_General.Wait(AdjustDurationTicks, TargetIndex.A);
        wait.FailOn(() => job == null || !PendingActions.ContainsKey(job.loadID));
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
            if (job != null && PendingActions.TryGetValue(job.loadID, out Action action))
            {
                PendingActions.Remove(job.loadID);
                action?.Invoke();
            }
        });
    }
}
