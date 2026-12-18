using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RDF.SpermSystems.ShowerIntegration
{
    [StaticConstructorOnStartup]
    public static class RDFSpermShowerBootstrap
    {
        static RDFSpermShowerBootstrap()
        {
            Harmony harmony = new Harmony("rdf.rubberdollfactory.spermsystems.shower");

            try
            {
                PatchRDFShower(harmony);
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Sperm] Could not initialize RDF shower integration: " + ex.Message);
            }

            try
            {
                PatchDBHShower(harmony);
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Sperm] Could not initialize DBH shower integration: " + ex.Message);
            }

            try
            {
                PatchSpermRinsePawnDrawPosition(harmony);
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Sperm] Could not initialize sperm-rinse pawn draw offset: " + ex.Message);
            }
        }

        private static void PatchRDFShower(Harmony harmony)
        {
            Type showerType = AccessTools.TypeByName("RDF.Furniture.Building_RDFShower");
            if (showerType == null)
            {
                Log.Warning("[RDF Sperm] RDF Furniture shower type was not found. Sperm rinse option is disabled.");
                return;
            }

            MethodInfo options = AccessTools.Method(showerType, "GetFloatMenuOptions", new Type[] { typeof(Pawn) });
            MethodInfo optionsPostfix = AccessTools.Method(typeof(RDFSpermShowerBootstrap), "RDFShowerOptionsPostfix");
            if (options != null && optionsPostfix != null)
            {
                harmony.Patch(options, null, new HarmonyMethod(optionsPostfix), null, null);
            }

            // Current RDF Furniture calls FinishVisualCycle only after the 1500-tick
            // shower cycle successfully reaches its removal toil. Cleaning here is
            // narrower and safer than appending another toil to the existing job,
            // whose own fail condition changes after the last coating stage is removed.
            MethodInfo finishVisual = AccessTools.Method(showerType, "FinishVisualCycle", Type.EmptyTypes);
            MethodInfo finishPrefix = AccessTools.Method(typeof(RDFSpermShowerBootstrap), "RDFShowerFinishVisualPrefix");
            if (finishVisual != null && finishPrefix != null)
            {
                harmony.Patch(finishVisual, new HarmonyMethod(finishPrefix), null, null, null);
            }

            // The current RDF shower's private visual predicate recognizes only its
            // native liquid-latex job. Extend it narrowly so our sperm-only rinse job
            // can reuse the proven shower water animation and apparel strip/restore path.
            MethodInfo stillUsing = AccessTools.Method(showerType, "PawnStillUsingThisShower", new Type[] { typeof(Pawn) });
            MethodInfo stillUsingPostfix = AccessTools.Method(typeof(RDFSpermShowerBootstrap), "PawnStillUsingThisShowerPostfix");
            if (stillUsing != null && stillUsingPostfix != null)
            {
                harmony.Patch(stillUsing, null, new HarmonyMethod(stillUsingPostfix), null, null);
            }

            Log.Message("[RDF Sperm] Targeted RDF shower cleanup integration active.");
        }

        private static void PatchDBHShower(Harmony harmony)
        {
            Type dbhDriver = AccessTools.TypeByName("DubsBadHygiene.JobDriver_takeShower");
            if (dbhDriver == null)
            {
                return;
            }

            MethodInfo makeNewToils = AccessTools.Method(dbhDriver, "MakeNewToils");
            MethodInfo postfix = AccessTools.Method(typeof(RDFSpermShowerBootstrap), "DBHShowerMakeNewToilsPostfix");
            if (makeNewToils == null || postfix == null)
            {
                Log.Warning("[RDF Sperm] DBH detected, but its normal shower job could not be patched.");
                return;
            }

            harmony.Patch(makeNewToils, null, new HarmonyMethod(postfix), null, null);
            Log.Message("[RDF Sperm] Targeted Dubs Bad Hygiene sperm cleanup integration active.");
        }

        private static void PatchSpermRinsePawnDrawPosition(Harmony harmony)
        {
            MethodInfo getter = AccessTools.PropertyGetter(typeof(Pawn), "DrawPos");
            MethodInfo postfix = AccessTools.Method(typeof(RDFSpermShowerBootstrap), "SpermRinsePawnDrawPosPostfix");
            if (getter != null && postfix != null)
            {
                harmony.Patch(getter, null, new HarmonyMethod(postfix), null, null);
                Log.Message("[RDF Sperm] Sperm-rinse pawn visual positioning active.");
            }
        }

        public static void SpermRinsePawnDrawPosPostfix(Pawn __instance, ref Vector3 __result)
        {
            if (__instance == null || __instance.CurJob == null || __instance.CurJob.def == null)
            {
                return;
            }

            if (__instance.CurJob.def == RDF.SpermSystems.RDFSpermDefOf.RDF_RinseCreamInRDFShower)
            {
                // Keep the pawn slightly south/lower in the shower, but less than v0.1a7c.
                // v0.1a7c used -0.26 and was visually too low.
                __result.z -= 0.16f;
            }
        }

        public static void RDFShowerOptionsPostfix(
            object __instance,
            Pawn selPawn,
            ref IEnumerable<FloatMenuOption> __result)
        {
            Building shower = __instance as Building;
            __result = AppendRDFShowerOption(__result, shower, selPawn);
        }

        private static IEnumerable<FloatMenuOption> AppendRDFShowerOption(
            IEnumerable<FloatMenuOption> original,
            Building shower,
            Pawn selectedPawn)
        {
            if (original != null)
            {
                foreach (FloatMenuOption option in original)
                {
                    yield return option;
                }
            }

            if (shower == null || !RDF.SpermSystems.SpermUtility.IsAdultHumanlike(selectedPawn)
                || !RDF.SpermSystems.SpermUtility.HasSplash(selectedPawn))
            {
                yield break;
            }

            if (!RDF.SpermSystems.SpermUtility.Powered(shower))
            {
                yield return new FloatMenuOption("Rinse off sperm coating (no power)", null);
                yield break;
            }

            if (!selectedPawn.CanReserveAndReach(shower, PathEndMode.OnCell, Danger.Some))
            {
                yield return new FloatMenuOption("Rinse off sperm coating (no path)", null);
                yield break;
            }

            yield return new FloatMenuOption(
                "Rinse off sperm coating",
                delegate
                {
                    Job job = JobMaker.MakeJob(RDF.SpermSystems.RDFSpermDefOf.RDF_RinseCreamInRDFShower, shower);
                    selectedPawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
                });
        }

        public static void RDFShowerFinishVisualPrefix(object __instance)
        {
            if (__instance == null)
            {
                return;
            }

            try
            {
                Pawn pawn = Traverse.Create(__instance).Field("visualPawn").GetValue<Pawn>();
                RDF.SpermSystems.SpermUtility.CleanSplash(pawn);
            }
            catch
            {
            }
        }

        public static void DBHShowerMakeNewToilsPostfix(
            JobDriver __instance,
            ref IEnumerable<Toil> __result)
        {
            if (__instance == null || __result == null)
            {
                return;
            }

            __result = AppendCompletedDBHShowerClean(__result, __instance);
        }

        private static IEnumerable<Toil> AppendCompletedDBHShowerClean(
            IEnumerable<Toil> original,
            JobDriver driver)
        {
            foreach (Toil toil in original)
            {
                yield return toil;
            }

            Toil clean = ToilMaker.MakeToil("RDF_Sperm_AfterDBHShower");
            clean.defaultCompleteMode = ToilCompleteMode.Instant;
            clean.initAction = delegate
            {
                RDF.SpermSystems.SpermUtility.CleanSplash(driver.pawn);
            };
            yield return clean;
        }

        public static void PawnStillUsingThisShowerPostfix(
            object __instance,
            Pawn pawn,
            ref bool __result)
        {
            if (__result || __instance == null || pawn == null || pawn.CurJob == null || pawn.CurJob.def == null)
            {
                return;
            }

            Building shower = __instance as Building;
            if (shower == null)
            {
                return;
            }

            if (pawn.CurJob.def == RDF.SpermSystems.RDFSpermDefOf.RDF_RinseCreamInRDFShower
                && pawn.CurJob.GetTarget(TargetIndex.A).Thing == shower)
            {
                __result = true;
            }
        }
    }
}
