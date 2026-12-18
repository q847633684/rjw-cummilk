using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RDFRobotics
{
    [DefOf]
    public static class RDFMechHandlingJobDefOf
    {
        public static JobDef RDF_MechTrainAnimal;
        public static JobDef RDF_MechTameAnimal;

        static RDFMechHandlingJobDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(RDFMechHandlingJobDefOf));
        }
    }

    internal static class RDFMechHandlingUtility
    {
        // RimWorld 1.6 keeps these two Vanilla helpers internal.  RDF lives in a
        // separate assembly, so use narrowly-scoped reflection instead of
        // bypassing the Vanilla bookkeeping they provide.
        private static readonly MethodInfo GetTrainingStepsMethod =
            AccessTools.Method(typeof(Pawn_TrainingTracker), "GetSteps");
        private static readonly MethodInfo CheckRecruitAttemptMentalStateMethod =
            AccessTools.Method(typeof(Pawn_MindState), "CheckStartMentalStateBecauseRecruitAttempted");

        public static int GetTrainingSteps(Pawn_TrainingTracker training, TrainableDef trainable)
        {
            if (training == null || trainable == null || GetTrainingStepsMethod == null) return 0;
            try
            {
                object value = GetTrainingStepsMethod.Invoke(training, new object[] { trainable });
                return value is int ? (int)value : 0;
            }
            catch (Exception ex)
            {
                Log.WarningOnce("[RDF Robotics] Could not read Vanilla animal training step count: " + ex.Message, 0x52DFA101);
                return 0;
            }
        }

        public static void CheckTameFailureMentalState(Pawn animal, Pawn tamer)
        {
            if (animal == null || animal.mindState == null || CheckRecruitAttemptMentalStateMethod == null) return;
            try
            {
                CheckRecruitAttemptMentalStateMethod.Invoke(animal.mindState, new object[] { tamer });
            }
            catch (Exception ex)
            {
                Log.WarningOnce("[RDF Robotics] Could not run Vanilla tame-failure mental-state check: " + ex.Message, 0x52DFA102);
            }
        }
        public static int FixedHandlingLevel(Pawn pawn)
        {
            if (pawn == null || pawn.RaceProps == null) return 0;
            return Mathf.Max(0, pawn.RaceProps.mechFixedSkillLevel);
        }

        public static bool CanSafelyInteract(Pawn worker, Pawn animal, bool forced, out string reason)
        {
            reason = null;
            if (worker == null || animal == null || worker.Map == null || animal.Map != worker.Map) return false;
            if (!worker.CanReserve(animal, 1, -1, null, forced)) return false;
            if (animal.Downed || !animal.Awake() || !animal.CanCasuallyInteractNow(false, false, false)) return false;
            int minimum = TrainableUtility.MinimumHandlingSkill(animal);
            if (minimum > FixedHandlingLevel(worker))
            {
                reason = "AnimalsSkillTooLow".Translate(minimum);
                return false;
            }
            return true;
        }

        public static float TrainChance(Pawn worker, Pawn animal)
        {
            float chance = 0.10f + 0.05f * FixedHandlingLevel(worker);
            chance *= GenMath.LerpDouble(0f, 1f, 1.5f, 0.5f, animal.GetStatValue(StatDefOf.Wildness));
            if (worker.relations != null && worker.relations.DirectRelationExists(PawnRelationDefOf.Bond, animal)) chance *= 5f;
            return Mathf.Clamp01(chance);
        }

        public static float TameChance(Pawn worker, Pawn animal)
        {
            float chance = 0.04f + 0.03f * FixedHandlingLevel(worker);
            float wildness = Mathf.Clamp01(animal.GetStatValue(StatDefOf.Wildness));
            chance *= Mathf.Lerp(2f, 0f, wildness);
            if (animal.IsPrisonerInPrisonCell()) chance *= 0.6f;
            if (worker.relations != null && worker.relations.DirectRelationExists(PawnRelationDefOf.Bond, animal)) chance *= 4f;
            if (worker.Ideo != null && worker.Ideo.IsVeneratedAnimal(animal)) chance *= 2f;
            return Mathf.Clamp01(chance);
        }

        public static void SetLastInteractTime(Pawn animal)
        {
            if (animal != null && animal.mindState != null && Find.TickManager != null)
                animal.mindState.lastAssignedInteractTime = Find.TickManager.TicksGame;
        }
    }

    [HarmonyPatch(typeof(WorkGiver_Train), "JobOnThing")]
    public static class Patch_RDFMech_WorkGiverTrain
    {
        public static bool Prefix(Pawn pawn, Thing t, bool forced, ref Job __result)
        {
            if (!RDFDroneUtility.IsRDFDrone(pawn)) return true;
            __result = null;
            Pawn animal = t as Pawn;
            if (animal == null || !animal.IsAnimal || animal.RaceProps.animalType == AnimalType.Dryad) return false;
            if (animal.Faction != pawn.Faction || animal.training == null || animal.training.NextTrainableToTrain() == null) return false;
            string reason;
            if (!RDFMechHandlingUtility.CanSafelyInteract(pawn, animal, forced, out reason))
            {
                if (!reason.NullOrEmpty()) JobFailReason.Is(reason);
                return false;
            }
            if (TrainableUtility.TrainedTooRecently(animal)) return false;
            __result = JobMaker.MakeJob(RDFMechHandlingJobDefOf.RDF_MechTrainAnimal, animal);
            return false;
        }
    }

    [HarmonyPatch(typeof(WorkGiver_Tame), "JobOnThing")]
    public static class Patch_RDFMech_WorkGiverTame
    {
        public static bool Prefix(Pawn pawn, Thing t, bool forced, ref Job __result)
        {
            if (!RDFDroneUtility.IsRDFDrone(pawn)) return true;
            __result = null;
            Pawn animal = t as Pawn;
            if (animal == null || !TameUtility.CanTame(animal)) return false;
            if (pawn.Map.designationManager.DesignationOn(animal, DesignationDefOf.Tame) == null) return false;
            string reason;
            if (!RDFMechHandlingUtility.CanSafelyInteract(pawn, animal, forced, out reason))
            {
                if (!reason.NullOrEmpty()) JobFailReason.Is(reason);
                return false;
            }
            if (TameUtility.TriedToTameTooRecently(animal)) return false;
            __result = JobMaker.MakeJob(RDFMechHandlingJobDefOf.RDF_MechTameAnimal, animal);
            return false;
        }
    }

    public abstract class JobDriver_RDFMechHandleAnimal : JobDriver
    {
        protected Pawn Animal { get { return job.targetA.Thing as Pawn; } }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return Animal != null && pawn.Reserve(Animal, job, 1, -1, null, errorOnFailed);
        }

        protected IEnumerable<Toil> SafeApproachToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            this.FailOnDowned(TargetIndex.A);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            Toil interactDelay = Toils_General.Wait(180, TargetIndex.A);
            interactDelay.socialMode = RandomSocialMode.Off;
            yield return interactDelay;
        }
    }

    public class JobDriver_RDFMechTrainAnimal : JobDriver_RDFMechHandleAnimal
    {
        protected override IEnumerable<Toil> MakeNewToils()
        {
            foreach (Toil toil in SafeApproachToils()) yield return toil;
            Toil train = ToilMaker.MakeToil("RDFMechTrainAnimal");
            train.initAction = delegate
            {
                Pawn actor = train.actor;
                Pawn animal = Animal;
                if (actor == null || animal == null || animal.training == null) return;
                TrainableDef td = animal.training.NextTrainableToTrain();
                if (td == null) return;
                float chance = RDFMechHandlingUtility.TrainChance(actor, animal);
                string text;
                if (Rand.Chance(chance))
                {
                    animal.training.Train(td, actor);
                    if (animal.caller != null) animal.caller.DoCall();
                    text = "TextMote_TrainSuccess".Translate(td.LabelCap, chance.ToStringPercent());
                    if (actor.relations != null && animal.relations != null)
                        RelationsUtility.TryDevelopBondRelation(actor, animal, 0.007f);
                    TaleRecorder.RecordTale(TaleDefOf.TrainedAnimal, actor, animal, td);
                }
                else
                {
                    text = "TextMote_TrainFail".Translate(td.LabelCap, chance.ToStringPercent());
                }
                text = text + "\n" + RDFMechHandlingUtility.GetTrainingSteps(animal.training, td) + " / " + td.steps;
                if (actor.Spawned && animal.Spawned) MoteMaker.ThrowText((actor.DrawPos + animal.DrawPos) / 2f, actor.Map, text, 5f);
                RDFMechHandlingUtility.SetLastInteractTime(animal);
            };
            train.defaultCompleteMode = ToilCompleteMode.Delay;
            train.defaultDuration = 100;
            train.socialMode = RandomSocialMode.Off;
            yield return train;
        }
    }

    public class JobDriver_RDFMechTameAnimal : JobDriver_RDFMechHandleAnimal
    {
        protected override IEnumerable<Toil> MakeNewToils()
        {
            Func<bool> noLongerDesignated = delegate
            {
                return Animal == null || Map.designationManager.DesignationOn(Animal, DesignationDefOf.Tame) == null;
            };
            foreach (Toil toil in SafeApproachToils())
            {
                toil.FailOn(noLongerDesignated);
                yield return toil;
            }
            Toil tame = ToilMaker.MakeToil("RDFMechTameAnimal");
            tame.FailOn(noLongerDesignated);
            tame.initAction = delegate
            {
                Pawn actor = tame.actor;
                Pawn animal = Animal;
                if (actor == null || animal == null) return;
                float chance = RDFMechHandlingUtility.TameChance(actor, animal);
                if (Rand.Chance(chance))
                {
                    // RecruitUtility owns the animal-side taming/faction/training bookkeeping.
                    // Passing the RDF mech as recruiter keeps the owning faction and normal tame naming.
                    RecruitUtility.Recruit(animal, actor.Faction ?? Faction.OfPlayer, actor);
                    if (animal.caller != null) animal.caller.DoCall();
                    if (actor.Spawned && animal.Spawned)
                        MoteMaker.ThrowText((actor.DrawPos + animal.DrawPos) / 2f, actor.Map, "TextMote_TameSuccess".Translate(), 8f);
                }
                else
                {
                    if (actor.Spawned && animal.Spawned)
                        MoteMaker.ThrowText((actor.DrawPos + animal.DrawPos) / 2f, actor.Map, "TextMote_TameFail".Translate(chance.ToStringPercent()), 8f);
                    RDFMechHandlingUtility.CheckTameFailureMentalState(animal, actor);
                }
                RDFMechHandlingUtility.SetLastInteractTime(animal);
            };
            tame.defaultCompleteMode = ToilCompleteMode.Delay;
            tame.defaultDuration = 100;
            tame.socialMode = RandomSocialMode.Off;
            yield return tame;
        }
    }
}
