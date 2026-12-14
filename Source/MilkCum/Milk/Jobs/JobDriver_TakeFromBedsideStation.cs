using System.Collections.Generic;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.Jobs;

/// <summary>
/// 从床边集液站内置储存取出一份（A=集液站，B=站内物品）。
/// MilkCum_TakeFromBedsideStation 取进背包；MilkCum_EatFromBedsideStation 取出可吃份量后接 Ingest。
/// </summary>
public class JobDriver_TakeFromBedsideStation : JobDriver
{
    const int TakeDuration = 60;

    Thing Station => TargetA.Thing;
    Thing Stored => TargetB.Thing;

    bool IsEat => job.def == MilkCumDefOf.MilkCum_EatFromBedsideStation;

    public override bool TryMakePreToilReservations(bool errorOnFailed)
    {
        // BUG-10：补上并发预约，避免多 Pawn 同时取同一站内物品。
        Thing station = Station;
        Thing stored = Stored;
        if (station != null && !pawn.Reserve(station, job, 1, -1, null, errorOnFailed))
            return false;
        if (stored != null && !pawn.Reserve(stored, job, 1, -1, null, errorOnFailed))
            return false;
        return true;
    }

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        this.FailOn(() => !StillStored());
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
        Toil wait = Toils_General.Wait(TakeDuration);
        wait.WithProgressBarToilDelay(TargetIndex.A);
        yield return wait;
        yield return Toils_General.Do(TakeOut);
    }

    bool StillStored()
    {
        var storage = Station?.TryGetComp<Comp_BedsideStationStorage>();
        return storage?.Container != null && Stored != null && storage.Container.Contains(Stored);
    }

    void TakeOut()
    {
        if (!StillStored() || pawn.inventory == null)
            return;
        var storage = Station.TryGetComp<Comp_BedsideStationStorage>();
        Thing stored = Stored;

        int count;
        if (IsEat)
        {
            float nutrition = stored.GetStatValue(StatDefOf.Nutrition);
            count = FoodUtility.WillIngestStackCountOf(pawn, stored.def, nutrition);
        }
        else
            count = job.count > 0 ? job.count : stored.stackCount;
        count = Mathf.Clamp(count, 1, stored.stackCount);

        if (storage.Container.TryTransferToContainer(stored, pawn.inventory.innerContainer, count, out Thing taken) <= 0 || taken == null)
            return;

        if (IsEat)
        {
            Job ingest = JobMaker.MakeJob(JobDefOf.Ingest, taken);
            ingest.count = count;
            pawn.jobs.jobQueue.EnqueueFirst(ingest, JobTag.SatisfyingNeeds);
        }
    }
}
