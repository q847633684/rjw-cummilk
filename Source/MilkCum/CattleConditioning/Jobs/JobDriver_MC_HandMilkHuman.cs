using System.Collections.Generic;
using MilkCum.Core;
using MilkCum.Core.Settings;
using MilkCum.Fluids.Lactation.Comps;
using MilkCum.Fluids.Lactation.Helpers;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace MilkCum.CattleConditioning.Jobs;

/// <summary>畜化总闸下的人类手挤：等待后一次性按乳池流速排空整瓶量，并写社交/历史；不经 HC HediffComp_MilkedTracker。</summary>
public class JobDriver_MC_HandMilkHuman : JobDriver
{
    private int MilkingTicks => Mathf.Max(60, Mathf.FloorToInt(2500f * Mathf.Clamp(MilkCumSettings.cattleConditioningHandMilkDurationFactor, 0.1f, 4f)));

    private Pawn Target => job.GetTarget(TargetIndex.A).Thing as Pawn;

    private readonly List<string> drainScratch = new();
    private readonly HashSet<string> sessionKeys = new();

    public override bool TryMakePreToilReservations(bool errorOnFailed) =>
        pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        Pawn target = Target;
        if (target == null)
            yield break;

        bool self = pawn == target;
        if (!self)
        {
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch)
                .FailOnDespawnedOrNull(TargetIndex.A)
                .FailOn(() => target.Drafted)
                .FailOn(() => !MilkPermissionExtensions.IsAllowedHandMilking(target, pawn));

            var waitToil = Toils_General.Wait(MilkingTicks, TargetIndex.A)
                .WithProgressBarToilDelay(TargetIndex.A)
                .FailOnDespawnedOrNull(TargetIndex.A)
                .FailOnCannotTouch(TargetIndex.A, PathEndMode.Touch)
                .FailOn(() => target.Drafted)
                .FailOn(() => !MilkPermissionExtensions.IsAllowedHandMilking(target, pawn));
            waitToil.initAction = delegate
            {
                pawn.pather.StopDead();
                PawnUtility.ForceWait(target, MilkingTicks, null, true, true);
            };
            yield return waitToil;
        }
        else
        {
            var selfWait = Toils_General.Wait(MilkingTicks, TargetIndex.A)
                .FailOnDespawnedOrNull(TargetIndex.A);
            selfWait.initAction = delegate
            {
                if (target.CompEquallyMilkable() is not { } comp || Mathf.Floor(comp.Fullness) < 1f)
                    pawn.jobs.EndCurrentJob(JobCondition.Incompletable);
            };
            yield return selfWait;
        }

        yield return Toils_General.Do(delegate
        {
            if (!MilkCumSettings.cattleConditioningSystemEnabled)
            {
                // 结算前总闸复核：等待期间被关闭时不再排空/写 MC_* 记忆（见 记忆库/design/代码审阅-畜化调教-2026-07）。
                pawn.jobs.EndCurrentJob(JobCondition.Incompletable);
                return;
            }
            if (target.CompEquallyMilkable() is not { ActiveAndFull: true })
            {
                pawn.jobs.EndCurrentJob(JobCondition.Incompletable);
                return;
            }
            float drained = McHandMilkingPoolSession.DrainHandMilkPoolBurst(target, pawn, drainScratch, sessionKeys);
            if (drained <= 0f)
            {
                pawn.jobs.EndCurrentJob(JobCondition.Incompletable);
                return;
            }
            McHandMilkingSocial.NotifyAfterHandMilking(pawn, target);
        });
    }
}
