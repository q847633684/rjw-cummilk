using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace RDF.SpermSystems.AutoFeeding
{
    [StaticConstructorOnStartup]
    public static class RDFSpermAutoFeedingBootstrap
    {
        static RDFSpermAutoFeedingBootstrap()
        {
            try
            {
                MethodInfo target = AccessTools.Method(
                    typeof(JobGiver_GetFood),
                    "TryGiveJob",
                    new Type[] { typeof(Pawn) });

                MethodInfo postfix = AccessTools.Method(
                    typeof(RDFSpermAutoFeedingBootstrap),
                    "TryGiveJobPostfix");

                if (target == null || postfix == null)
                {
                    Log.Warning("[RDF Sperm] JobGiver_GetFood.TryGiveJob was not found. Feeding-machine autofeed is disabled.");
                    return;
                }

                Harmony harmony = new Harmony("rdf.rubberdollfactory.spermsystems.autofeed");
                harmony.Patch(target, null, new HarmonyMethod(postfix), null, null);

                Log.Message("[RDF Sperm] Targeted feeding-machine autofeed bridge loaded.");
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Sperm] Could not initialize feeding-machine autofeed bridge: " + ex.Message);
            }
        }

        public static void TryGiveJobPostfix(Pawn pawn, ref Job __result)
        {
            try
            {
                if (!RDF.SpermSystems.SpermUtility.IsAdultHumanlike(pawn)
                    || pawn.Dead
                    || !pawn.Spawned
                    || pawn.Map == null
                    || pawn.Faction != Faction.OfPlayer
                    || pawn.IsPrisoner
                    || pawn.needs == null
                    || pawn.needs.food == null)
                {
                    return;
                }

                // JobGiver_GetFood can be queried while the pawn is not actually hungry.
                // Never create a machine meal in that case.
                if (pawn.needs.food.CurCategory == HungerCategory.Fed)
                {
                    return;
                }

                bool vanillaFoundFood = __result != null;
                bool replaceNormalFood = false;

                if (vanillaFoundFood)
                {
                    // Strong RDF preference may replace an ordinary self-feeding job,
                    // but never overwrite hunting or another unusual GetFood result.
                    bool ordinaryFoodJob =
                        __result.def == JobDefOf.Ingest
                        || __result.def == JobDefOf.TakeFromOtherInventory;

                    replaceNormalFood =
                        ordinaryFoodJob
                        && RDF.SpermSystems.RDFSpermFeedingPreferenceUtility.StronglyPrefersMachine(pawn);

                    if (!replaceNormalFood)
                    {
                        return;
                    }
                }

                RDF.SpermSystems.Building_SpermFeedingMachine machine =
                    RDF.SpermSystems.RDFSpermFeedingPreferenceUtility.FindAvailableMachine(pawn);

                if (machine == null)
                {
                    return;
                }

                Job machineJob = JobMaker.MakeJob(
                    RDF.SpermSystems.RDFSpermDefOf.RDF_UseFeedingMachineMeal,
                    machine);

                // count is unused by this JobDriver and serves as a tiny serialized
                // context flag:
                // 1 = pawn preferred machine despite normal food existing
                // 2 = vanilla found no food, so machine is fallback / only food option
                machineJob.count = vanillaFoundFood ? 1 : 2;
                __result = machineJob;
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Sperm] Feeding-machine autofeed decision failed safely: " + ex.Message);
            }
        }
    }
}
