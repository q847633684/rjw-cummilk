using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace RDF.Events.Pulses
{
    /// <summary>
    /// Map-local behavioral pulse inspired by NurseryFly's inspected direct
    /// RapeEnemyByAnimal job handoff. The pulse never creates a parallel RJW sex system:
    /// it only selects adult animals + adult humanlikes, then starts RJW's native job.
    /// </summary>
    public class GameCondition_RDFFeralPulse : GameCondition
    {
        private const int ScanIntervalTicks = 300;
        private const float TriggerChancePerScan = 0.32f;
        private const string RJWAnimalJobDefName = "RapeEnemyByAnimal";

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

            if (!RDFFeralPulseRJWBridge.IsBestialityEnabled())
            {
                return;
            }

            JobDef animalJob = DefDatabase<JobDef>.GetNamedSilentFail(RJWAnimalJobDefName);
            if (animalJob == null)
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
                Pawn animal = pawns[i];
                if (!EligibleAdultAnimal(animal, map, animalJob))
                {
                    continue;
                }

                if (!Rand.Chance(TriggerChancePerScan))
                {
                    continue;
                }

                Pawn target = FindNearestReachableAdultTarget(animal, targets);
                if (target == null)
                {
                    continue;
                }

                try
                {
                    if (animal.CurJob != null)
                    {
                        animal.jobs.EndCurrentJob(JobCondition.InterruptForced);
                    }

                    Job job = JobMaker.MakeJob(animalJob, target);
                    animal.jobs.StartJob(job, JobCondition.InterruptForced);
                }
                catch (Exception ex)
                {
                    Log.Warning("[RDF Events] Feral Pulse could not start RJW animal interaction for "
                        + animal.LabelShort + ": " + ex.Message);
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

                if (!RDFFeralPulseRJWBridge.CanBeRJWTarget(pawn))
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
            if (curJob != null && IsRJWSexJob(curJob))
            {
                return false;
            }

            return true;
        }

        private static bool EligibleAdultAnimal(Pawn pawn, Map map, JobDef animalJob)
        {
            if (pawn == null
                || pawn.Dead
                || pawn.Downed
                || !pawn.Spawned
                || pawn.Map != map
                || pawn.health == null
                || pawn.jobs == null
                || pawn.RaceProps == null
                || !pawn.RaceProps.Animal
                || pawn.RaceProps.IsMechanoid
                || pawn.RaceProps.FleshType == FleshTypeDefOf.Insectoid
                || !IsAdultAnimal(pawn))
            {
                return false;
            }

            JobDef curJob = pawn.CurJobDef;
            if (curJob == animalJob || (curJob != null && IsRJWSexJob(curJob)))
            {
                return false;
            }

            return true;
        }

        private static bool IsAdultAnimal(Pawn pawn)
        {
            if (pawn == null || pawn.ageTracker == null)
            {
                return false;
            }

            // RDF synthetic creatures can be biologically age 0 while already occupying
            // an adult reproductive life stage, so reproductive life-stage status is the
            // primary gate. Vanilla ageTracker.Adult remains the fallback.
            if (pawn.ageTracker.CurLifeStage != null && pawn.ageTracker.CurLifeStage.reproductive)
            {
                return true;
            }

            return pawn.ageTracker.Adult;
        }

        private static Pawn FindNearestReachableAdultTarget(Pawn animal, List<Pawn> targets)
        {
            Pawn best = null;
            int bestDistance = int.MaxValue;

            for (int i = 0; i < targets.Count; i++)
            {
                Pawn target = targets[i];
                if (target == null || target == animal)
                {
                    continue;
                }

                int distance = animal.Position.DistanceToSquared(target.Position);
                if (distance >= bestDistance)
                {
                    continue;
                }

                if (!animal.CanReserveAndReach(target, PathEndMode.OnCell, Danger.Some, 1, 0))
                {
                    continue;
                }

                best = target;
                bestDistance = distance;
            }

            return best;
        }

        private static bool IsRJWSexJob(JobDef jobDef)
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
