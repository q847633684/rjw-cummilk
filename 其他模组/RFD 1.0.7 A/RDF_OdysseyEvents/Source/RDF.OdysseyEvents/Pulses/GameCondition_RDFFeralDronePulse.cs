using System;
using System.Collections.Generic;
using RimWorld;
using RDF.OdysseyEvents.RJW;
using Verse;
using Verse.AI;

namespace RDF.OdysseyEvents.Pulses
{
    /// <summary>
    /// Mechanical counterpart to RDF Events' proven Feral Pulse.
    /// All spawned mechanoids are treated identically; no RDF role/tier split exists here.
    /// Every 300 ticks eligible mechs may receive RJW's existing RapeEnemyByAnimal job.
    /// </summary>
    public class GameCondition_RDFFeralDronePulse : GameCondition
    {
        private const int ScanIntervalTicks = 300;
        private const float TriggerChancePerScan = 0.32f;
        private const string RJWInteractionJobDefName = "RapeEnemyByAnimal";

        public override void GameConditionTick()
        {
            base.GameConditionTick();

            Map map = SingleMap;
            if (map == null || Find.TickManager == null)
            {
                return;
            }

            if (Find.TickManager.TicksGame % ScanIntervalTicks != 0)
            {
                return;
            }

            if (!RDFOdysseyRJWBridge.IsBestialityEnabled())
            {
                return;
            }

            JobDef interactionJob = DefDatabase<JobDef>.GetNamedSilentFail(RJWInteractionJobDefName);
            if (interactionJob == null)
            {
                return;
            }

            List<Pawn> targets = BuildAdultHumanlikeTargets(map);
            if (targets.Count == 0)
            {
                return;
            }

            IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn mech = pawns[i];
                if (!EligibleMech(mech, map, interactionJob))
                {
                    continue;
                }

                if (!Rand.Chance(TriggerChancePerScan))
                {
                    continue;
                }

                Pawn target = FindNearestReachableAdultTarget(mech, targets);
                if (target == null)
                {
                    continue;
                }

                try
                {
                    if (mech.CurJob != null)
                    {
                        mech.jobs.EndCurrentJob(JobCondition.InterruptForced);
                    }

                    Job job = JobMaker.MakeJob(interactionJob, target);
                    mech.jobs.StartJob(job, JobCondition.InterruptForced);
                }
                catch (Exception ex)
                {
                    Log.Warning("[RDF Odyssey Events] Feral Drone Pulse could not start RJW interaction for "
                        + mech.LabelShort + ": " + ex.Message);
                }
            }
        }

        private static List<Pawn> BuildAdultHumanlikeTargets(Map map)
        {
            List<Pawn> result = new List<Pawn>();
            IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;

            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn pawn = pawns[i];
                if (!EligibleAdultHumanlike(pawn, map))
                {
                    continue;
                }

                if (!RDFOdysseyRJWBridge.CanBeRJWTarget(pawn))
                {
                    continue;
                }

                result.Add(pawn);
            }

            return result;
        }

        private static bool EligibleAdultHumanlike(Pawn pawn, Map map)
        {
            if (pawn == null
                || pawn.Dead
                || !pawn.Spawned
                || pawn.Map != map
                || pawn.health == null
                || pawn.jobs == null
                || pawn.RaceProps == null
                || !pawn.RaceProps.Humanlike
                || pawn.RaceProps.IsMechanoid
                || (pawn.DevelopmentalStage & DevelopmentalStage.Adult) == 0
                || pawn.IsBurning())
            {
                return false;
            }

            JobDef curJob = pawn.CurJobDef;
            return curJob == null || !IsRJWSexJob(curJob);
        }

        private static bool EligibleMech(Pawn pawn, Map map, JobDef interactionJob)
        {
            if (pawn == null
                || pawn.Dead
                || pawn.Downed
                || !pawn.Spawned
                || pawn.Map != map
                || pawn.health == null
                || pawn.jobs == null
                || pawn.RaceProps == null
                || !pawn.RaceProps.IsMechanoid)
            {
                return false;
            }

            JobDef curJob = pawn.CurJobDef;
            if (curJob == interactionJob || (curJob != null && IsRJWSexJob(curJob)))
            {
                return false;
            }

            return true;
        }

        private static Pawn FindNearestReachableAdultTarget(Pawn mech, List<Pawn> targets)
        {
            Pawn best = null;
            int bestDistance = int.MaxValue;

            for (int i = 0; i < targets.Count; i++)
            {
                Pawn target = targets[i];
                if (target == null || target == mech)
                {
                    continue;
                }

                int distance = mech.Position.DistanceToSquared(target.Position);
                if (distance >= bestDistance)
                {
                    continue;
                }

                if (!mech.CanReserveAndReach(target, PathEndMode.OnCell, Danger.Some, 1, 0))
                {
                    continue;
                }

                best = target;
                bestDistance = distance;
            }

            return best;
        }

        internal static bool IsRJWSexJob(JobDef jobDef)
        {
            if (jobDef == null || string.IsNullOrEmpty(jobDef.defName))
            {
                return false;
            }

            string name = jobDef.defName;
            return name == "RapeEnemyByAnimal"
                || name == "GettinRaped"
                || name == "GettinLoved"
                || name == "GettinLicked"
                || name == "GettinSucked"
                || name == "GettinBred"
                || name == "Bestiality"
                || name == "BestialityForFemale"
                || name == "GettingQuickie";
        }
    }
}
