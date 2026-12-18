using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace RDF.Creatures
{
    /// <summary>
    /// Optional RJW bridge for Doll Queen brood production.
    ///
    /// The Queen always has a slow native production cycle. RJW is only an accelerator:
    /// completed Queen interactions refresh the accelerated-production window, while a Queen
    /// with a small brood can autonomously ask RJW to run its normal Breed job against a
    /// suitable adult pawn/animal. All RJW calls are reflected so RDF Creatures remains
    /// buildable and playable without a hard RJW assembly reference.
    /// </summary>
    public static class RDFDollQueenBroodRJWUtility
    {
        private const string QueenDefName = "RDF_DollQueen";
        private const string LivingDollDefName = "RDF_LivingDisplayDoll";
        private const string BreedJobDefName = "Breed";
        private const float SearchRadius = 60f;

        private static Type sexUtilityType;
        private static Type breederHelperType;
        private static Type xxxType;
        private static MethodInfo readyForLovinMethod;
        private static MethodInfo isBreedableForMethod;
        private static MethodInfo isHealthyMethod;
        private static MethodInfo canRapeMethod;
        private static bool reflectionResolved;

        public static bool RJWActive => ModsConfig.IsActive(RDFRJWAnatomyUtility.RJWPackageId);

        public static bool IsEligibleAdultPartner(Pawn pawn)
        {
            if (pawn == null || pawn.Dead || pawn.Downed || !pawn.Spawned || pawn.RaceProps == null)
                return false;
            if (pawn.def?.defName == QueenDefName || pawn.def?.defName == LivingDollDefName)
                return false;
            if (pawn.RaceProps.IsMechanoid)
                return false;

            if (pawn.RaceProps.Humanlike)
                return pawn.DevelopmentalStage == DevelopmentalStage.Adult;

            if (pawn.RaceProps.Animal)
                return pawn.ageTracker?.CurLifeStage != null && pawn.ageTracker.CurLifeStage.reproductive;

            return false;
        }

        public static bool TryStartBroodInteraction(Pawn queen)
        {
            if (!RJWActive || queen == null || queen.Dead || queen.Downed || !queen.Spawned || queen.Map == null || queen.jobs == null)
                return false;
            if (queen.def?.defName != QueenDefName || queen.Drafted || queen.InMentalState)
                return false;
            if (queen.GetLord() != null)
                return false;
            if (!CanInterruptForSeeking(queen.CurJob))
                return false;
            if (!ResolveRJWReflection())
                return false;

            if (!InvokeBool(readyForLovinMethod, null, queen))
                return false;
            if (!InvokeBool(isHealthyMethod, null, queen))
                return false;
            if (!InvokeBool(canRapeMethod, null, queen, false))
                return false;

            JobDef breedJob = DefDatabase<JobDef>.GetNamedSilentFail(BreedJobDefName);
            if (breedJob == null)
                return false;

            Pawn target = FindBestPartner(queen);
            if (target == null)
                return false;

            Job job = JobMaker.MakeJob(breedJob, target);
            job.playerForced = false;
            queen.jobs.TryTakeOrderedJob(job);
            return queen.CurJobDef == breedJob && queen.CurJob?.targetA.Pawn == target;
        }

        private static Pawn FindBestPartner(Pawn queen)
        {
            float maxDistanceSq = SearchRadius * SearchRadius;

            return queen.Map.mapPawns.AllPawnsSpawned
                .Where(p => p != queen && IsEligibleAdultPartner(p))
                .Where(p => p.Map == queen.Map && !p.Drafted && !p.InMentalState)
                .Where(p => p.Position.DistanceToSquared(queen.Position) <= maxDistanceSq)
                .Where(p => queen.CanReach(p, PathEndMode.Touch, Danger.Some))
                .Where(p => IsRJWBreedableFor(queen, p))
                .OrderBy(p => PartnerPriority(queen, p))
                .ThenBy(p => p.Position.DistanceToSquared(queen.Position))
                .FirstOrDefault();
        }

        private static int PartnerPriority(Pawn queen, Pawn target)
        {
            bool playerTarget = target.Faction == Faction.OfPlayer;
            bool humanlike = target.RaceProps?.Humanlike == true;

            // Tamed Queens prefer their colony's adult pawns/animals. Wild Queens prefer
            // adult humanlikes first, then animals. Other non-hostile eligible targets remain
            // a fallback so wild maps do not require a colony pawn to function.
            if (queen.Faction == Faction.OfPlayer)
            {
                if (playerTarget && humanlike) return 0;
                if (playerTarget) return 1;
                if (humanlike) return 2;
                return 3;
            }

            return humanlike ? 0 : 1;
        }

        private static bool IsRJWBreedableFor(Pawn queen, Pawn target)
        {
            try
            {
                return isBreedableForMethod != null &&
                       (bool)isBreedableForMethod.Invoke(null, new object[] { queen, target });
            }
            catch
            {
                return false;
            }
        }

        private static bool ResolveRJWReflection()
        {
            if (reflectionResolved)
                return readyForLovinMethod != null && isBreedableForMethod != null && isHealthyMethod != null && canRapeMethod != null;

            reflectionResolved = true;
            try
            {
                sexUtilityType = AccessTools.TypeByName("rjw.SexUtility");
                breederHelperType = AccessTools.TypeByName("rjw.BreederHelper");
                xxxType = AccessTools.TypeByName("rjw.xxx");

                readyForLovinMethod = sexUtilityType == null
                    ? null
                    : AccessTools.Method(sexUtilityType, "ReadyForLovin", new[] { typeof(Pawn) });
                isBreedableForMethod = breederHelperType == null
                    ? null
                    : AccessTools.Method(breederHelperType, "IsBreedableFor", new[] { typeof(Pawn), typeof(Pawn) });
                isHealthyMethod = xxxType == null
                    ? null
                    : AccessTools.Method(xxxType, "is_healthy", new[] { typeof(Pawn) });
                canRapeMethod = xxxType == null
                    ? null
                    : AccessTools.Method(xxxType, "can_rape", new[] { typeof(Pawn), typeof(bool) });
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Creatures] Doll Queen RJW brood reflection could not be resolved: " + ex.Message);
            }

            return readyForLovinMethod != null && isBreedableForMethod != null && isHealthyMethod != null && canRapeMethod != null;
        }

        private static bool InvokeBool(MethodInfo method, object instance, params object[] args)
        {
            try
            {
                return method != null && (bool)method.Invoke(instance, args);
            }
            catch
            {
                return false;
            }
        }

        private static bool CanInterruptForSeeking(Job currentJob)
        {
            if (currentJob == null)
                return true;
            if (currentJob.playerForced || currentJob.def == null)
                return false;

            string defName = currentJob.def.defName ?? string.Empty;
            return defName == "Wait" ||
                   defName == "Wait_MaintainPosture" ||
                   defName == "GotoWander" ||
                   defName == "Wander" ||
                   defName == "Wait_Wander" ||
                   defName.Contains("Wander");
        }
    }

    /// <summary>
    /// Installs only after defs are loaded. The chosen hook is RJW SexUtility.ProcessSex,
    /// which is called by RJW after the interaction toil completes, so merely selecting or
    /// approaching a target never grants a production boost.
    /// </summary>
    [StaticConstructorOnStartup]
    internal static class RDFDollQueenBroodRJWHarmony
    {
        private const string HarmonyId = "rdf.creatures.dollqueen.brood.rjw";

        static RDFDollQueenBroodRJWHarmony()
        {
            if (!RDFDollQueenBroodRJWUtility.RJWActive)
                return;

            try
            {
                Type sexUtility = AccessTools.TypeByName("rjw.SexUtility");
                Type sexProps = AccessTools.TypeByName("rjw.SexProps");
                MethodInfo processSex = sexUtility == null || sexProps == null
                    ? null
                    : AccessTools.Method(sexUtility, "ProcessSex", new[] { sexProps });
                MethodInfo postfix = AccessTools.Method(typeof(RDFDollQueenBroodRJWHarmony), nameof(ProcessSexPostfix));

                if (processSex == null || postfix == null)
                {
                    Log.Warning("[RDF Creatures] Doll Queen brood RJW completion hook skipped: ProcessSex not found.");
                    return;
                }

                new Harmony(HarmonyId).Patch(processSex, postfix: new HarmonyMethod(postfix));
                Log.Message("[RDF Creatures] Doll Queen brood RJW completion hook installed.");
            }
            catch (Exception ex)
            {
                Log.Error("[RDF Creatures] Failed installing Doll Queen brood RJW completion hook: " + ex);
            }
        }

        public static void ProcessSexPostfix(object __0)
        {
            if (__0 == null)
                return;

            try
            {
                Type propsType = __0.GetType();
                FieldInfo pawnField = AccessTools.Field(propsType, "pawn");
                FieldInfo partnerField = AccessTools.Field(propsType, "partner");
                Pawn a = pawnField?.GetValue(__0) as Pawn;
                Pawn b = partnerField?.GetValue(__0) as Pawn;

                NotifyQueen(a, b);
                NotifyQueen(b, a);
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Creatures] Doll Queen RJW completion notification failed: " + ex.Message);
            }
        }

        private static void NotifyQueen(Pawn possibleQueen, Pawn other)
        {
            if (possibleQueen?.def?.defName != "RDF_DollQueen")
                return;
            if (!RDFDollQueenBroodRJWUtility.IsEligibleAdultPartner(other))
                return;

            possibleQueen.TryGetComp<CompRDFDollQueen>()?.NotifyCompletedRJWInteraction(other);
        }
    }
}
