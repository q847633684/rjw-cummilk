using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;
using UnityEngine;

namespace BodyFluid.Lactation;

[StaticConstructorOnStartup]
public class JobDriver_InjectLactatingDrug : JobDriver
{
    private const TargetIndex IngestableInd = TargetIndex.A;
    private const TargetIndex DelivereeInd = TargetIndex.B;

    protected Thing Food => job.targetA.Thing;
    protected Pawn Deliveree => (Pawn)job.targetB.Thing;

    public override bool TryMakePreToilReservations(bool errorOnFailed)
    {
        if (!pawn.Reserve(Deliveree, job, 1, -1, null, errorOnFailed, false))
            return false;
        // 背包内的药不需预约；地图上堆叠药按单份分堆预约，避免整堆独占导致任务秒断。
        if (Food != null && Food.Spawned)
        {
            int maxPawns = Food.def.stackLimit > 1 ? 10 : 1;
            int stackCount = Food.def.stackLimit > 1 ? 1 : -1;
            if (!pawn.Reserve(Food, job, maxPawns, stackCount, null, errorOnFailed, false))
                return false;
        }
        return true;
    }

    protected override IEnumerable<Toil> MakeNewToils()
    {
        Thing platform = null;
        if (Deliveree == null)
        {
            this.FailOnDespawnedNullOrForbidden(DelivereeInd);
            yield break;
        }
        if (Deliveree.IsEntity)
        {
            this.AddFailCondition(() => !Deliveree.IsOnHoldingPlatform);
            platform = (Deliveree.ParentHolder as Thing);
        }
        else
        {
            this.FailOnDespawnedNullOrForbidden(DelivereeInd);
        }

        if (pawn.inventory != null && pawn.inventory.Contains(base.TargetThingA))
        {
            yield return Toils_Misc.TakeItemFromInventoryToCarrier(pawn, IngestableInd);
        }
        else
        {
            yield return Toils_Goto.GotoThing(IngestableInd, PathEndMode.ClosestTouch, false).FailOnForbidden(IngestableInd);
            yield return Toils_Ingest.PickupIngestible(IngestableInd, Deliveree);
        }

        if (platform != null)
            yield return Toils_Goto.GotoCell(platform.Position, PathEndMode.Touch);
        else
            yield return Toils_Goto.GotoThing(DelivereeInd, PathEndMode.Touch, true);

        yield return InjectIngestible(Deliveree);
        yield return Toils_Ingest.FinalizeIngest(Deliveree, IngestableInd);
    }

    private Toil InjectIngestible(Pawn patient)
    {
        Toil toil = ToilMaker.MakeToil("InjectIngestible");
        toil.initAction = delegate
        {
            Pawn actor = toil.actor;
            Thing thing = actor.CurJob.GetTarget(IngestableInd).Thing;
            if (thing == null || !thing.IngestibleNow)
            {
                actor.jobs.EndCurrentJob(JobCondition.Incompletable, true, true);
                return;
            }
            actor.pather.StopDead();
            actor.jobs.curDriver.ticksLeftThisToil = Mathf.RoundToInt(thing.def.ingestible.baseIngestTicks);
            if (thing.Spawned)
                thing.Map.physicalInteractionReservationManager.Reserve(actor, actor.CurJob, thing);
            if (!patient.IsEntity)
                PawnUtility.ForceWait(patient, actor.jobs.curDriver.ticksLeftThisToil, null, true, true);
        };
        toil.tickIntervalAction = delegate (int interval)
        {
            Pawn actor = toil.actor;
            if (patient != actor)
            {
                IntVec3 face = patient.Spawned ? patient.Position : patient.PositionHeld;
                actor.rotationTracker.FaceCell(face);
            }
            else
            {
                Thing thing2 = actor.CurJob.GetTarget(IngestableInd).Thing;
                if (thing2 != null && thing2.Spawned)
                    actor.rotationTracker.FaceCell(thing2.Position);
            }
            actor.GainComfortFromCellIfPossible(interval);
        };
        toil.WithProgressBar(IngestableInd, delegate
        {
            Thing thing3 = toil.actor.CurJob.GetTarget(IngestableInd).Thing;
            if (thing3 == null) return 1f;
            return 1f - (float)toil.actor.jobs.curDriver.ticksLeftThisToil / Mathf.Round(thing3.def.ingestible.baseIngestTicks);
        }, false, -0.5f, false);
        toil.defaultCompleteMode = ToilCompleteMode.Delay;
        toil.FailOnDestroyedOrNull(IngestableInd);
        toil.AddFinishAction(delegate
        {
            Pawn actor = toil.actor;
            Thing thing5 = actor?.CurJob?.GetTarget(IngestableInd).Thing;
            Map map = thing5?.Map ?? actor?.Map;
            if (thing5 == null || map == null) return;
            if (map.physicalInteractionReservationManager.IsReservedBy(actor, thing5))
                map.physicalInteractionReservationManager.Release(actor, actor.CurJob, thing5);
        });
        toil.handlingFacing = true;
        Toils_Ingest.AddIngestionEffects(toil, patient, IngestableInd, TargetIndex.None);
        return toil;
    }
}
