using System;
using System.Collections.Generic;
using RimWorld;
using RDF.OdysseyEvents.Pulses;
using RDF.OdysseyEvents.RJW;
using Verse;
using Verse.AI;

namespace RDF.OdysseyEvents.Robotics
{
    /// <summary>
    /// Tracks only Comfort drones created by RDF_DroneRaid. Normal raid drones remain
    /// completely under Vanilla AssaultColony AI. Every 300 ticks tracked Comfort drones
    /// may hand off to RJW's existing interaction job for a nearby adult player pawn.
    /// </summary>
    public class MapComponent_RDFDroneRaid : MapComponent
    {
        private const string RJWPackageId = "rim.job.world";
        private const string RJWInteractionJobDefName = "RapeEnemyByAnimal";
        private const int InteractionCheckInterval = 300;
        private const float TargetRadius = 10.9f;
        private const float TargetRadiusSquared = TargetRadius * TargetRadius;

        private List<Pawn> comfortRaiders = new List<Pawn>();
        private int nextInteractionCheckTick;

        public MapComponent_RDFDroneRaid(Map map) : base(map)
        {
        }

        internal void Begin(List<Pawn> pawns)
        {
            comfortRaiders = pawns != null ? new List<Pawn>(pawns) : new List<Pawn>();
            nextInteractionCheckTick = Find.TickManager.TicksGame + InteractionCheckInterval;
        }

        public override void MapComponentTick()
        {
            base.MapComponentTick();

            if (comfortRaiders == null || comfortRaiders.Count == 0)
            {
                return;
            }

            int ticksGame = Find.TickManager.TicksGame;
            if (ticksGame % 60 == 0)
            {
                PruneRaiders();
            }

            if (comfortRaiders.Count == 0
                || ticksGame < nextInteractionCheckTick
                || !ModsConfig.IsActive(RJWPackageId))
            {
                return;
            }

            nextInteractionCheckTick = ticksGame + InteractionCheckInterval;
            TryComfortInteractions();
        }

        private void PruneRaiders()
        {
            for (int i = comfortRaiders.Count - 1; i >= 0; i--)
            {
                Pawn pawn = comfortRaiders[i];
                if (pawn == null
                    || pawn.Destroyed
                    || pawn.Dead
                    || !pawn.Spawned
                    || pawn.Map != map
                    || pawn.Faction == Faction.OfPlayer)
                {
                    comfortRaiders.RemoveAt(i);
                }
            }
        }

        private void TryComfortInteractions()
        {
            JobDef interactionJob = DefDatabase<JobDef>.GetNamedSilentFail(RJWInteractionJobDefName);
            if (interactionJob == null || !RDFOdysseyRJWBridge.AllowsRaidInteraction())
            {
                return;
            }

            for (int i = 0; i < comfortRaiders.Count; i++)
            {
                Pawn drone = comfortRaiders[i];
                if (drone == null
                    || !drone.Spawned
                    || drone.Map != map
                    || drone.Dead
                    || drone.Downed
                    || drone.jobs == null)
                {
                    continue;
                }

                JobDef curJob = drone.CurJobDef;
                if (curJob == interactionJob || (curJob != null && GameCondition_RDFFeralDronePulse.IsRJWSexJob(curJob)))
                {
                    continue;
                }

                Pawn target = FindNearbyAdultPlayerTarget(drone);
                if (target == null)
                {
                    continue;
                }

                try
                {
                    if (drone.CurJob != null)
                    {
                        drone.jobs.EndCurrentJob(JobCondition.InterruptForced);
                    }

                    Job job = JobMaker.MakeJob(interactionJob, target);
                    drone.jobs.StartJob(job, JobCondition.InterruptForced);
                }
                catch (Exception ex)
                {
                    Log.Warning("[RDF Odyssey Events] Comfort raid drone could not start RJW interaction: " + ex.Message);
                }
            }
        }

        private Pawn FindNearbyAdultPlayerTarget(Pawn drone)
        {
            IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
            Pawn best = null;
            int bestDistance = int.MaxValue;

            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn target = pawns[i];
                if (!IsValidTarget(drone, target))
                {
                    continue;
                }

                int distance = drone.Position.DistanceToSquared(target.Position);
                if (distance < bestDistance)
                {
                    best = target;
                    bestDistance = distance;
                }
            }

            return best;
        }

        private bool IsValidTarget(Pawn drone, Pawn target)
        {
            if (target == null
                || target == drone
                || target.Dead
                || !target.Spawned
                || target.Map != map
                || target.Faction != Faction.OfPlayer
                || target.RaceProps == null
                || !target.RaceProps.Humanlike
                || target.RaceProps.IsMechanoid
                || (target.DevelopmentalStage & DevelopmentalStage.Adult) == 0
                || drone.Position.DistanceToSquared(target.Position) > TargetRadiusSquared
                || !target.HostileTo(drone)
                || !GenSight.LineOfSight(drone.Position, target.Position, map))
            {
                return false;
            }

            if (!drone.CanReserveAndReach(target, PathEndMode.OnCell, Danger.Some, 1, 0))
            {
                return false;
            }

            JobDef targetJob = target.CurJobDef;
            if (targetJob != null && GameCondition_RDFFeralDronePulse.IsRJWSexJob(targetJob))
            {
                return false;
            }

            return RDFOdysseyRJWBridge.CanBeRJWTarget(target);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref comfortRaiders, "rdfOdysseyComfortRaiders", LookMode.Reference);
            Scribe_Values.Look(ref nextInteractionCheckTick, "rdfOdysseyComfortRaidNextCheck", 0);

            if (Scribe.mode == LoadSaveMode.PostLoadInit && comfortRaiders == null)
            {
                comfortRaiders = new List<Pawn>();
            }
        }
    }
}
