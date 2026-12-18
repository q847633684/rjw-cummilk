using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Reflection;
using Verse;
using Verse.AI;

namespace RDF.Furniture.DBHIntegration
{
    [StaticConstructorOnStartup]
    public static class DBHCoatingShowerBridge
    {
        public const float NormalShowerRemovalAmount = 0.20f;

        static DBHCoatingShowerBridge()
        {
            try
            {
                Type showerDriver = AccessTools.TypeByName("DubsBadHygiene.JobDriver_takeShower");
                if (showerDriver == null)
                {
                    return;
                }

                MethodInfo makeNewToils = AccessTools.Method(showerDriver, "MakeNewToils");
                if (makeNewToils == null)
                {
                    Log.Warning("[RDF Furniture] DBH detected, but JobDriver_takeShower.MakeNewToils was not found. Normal DBH showers will not rinse RDF coating.");
                    return;
                }

                Harmony harmony = new Harmony("rdf.furniture.dbh.latexshower");
                HarmonyMethod postfix = new HarmonyMethod(typeof(DBHCoatingShowerBridge), "MakeNewToilsPostfix");
                harmony.Patch(makeNewToils, null, postfix, null, null);
                Log.Message("[RDF Furniture] Dubs Bad Hygiene shower coating-rinse integration active.");
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Furniture] Could not initialize DBH shower coating-rinse integration: " + ex.Message);
            }
        }

        public static void MakeNewToilsPostfix(JobDriver __instance, ref IEnumerable<Toil> __result)
        {
            if (__instance == null || __result == null)
            {
                return;
            }

            __result = AppendRDFRinse(__result, __instance);
        }

        private static IEnumerable<Toil> AppendRDFRinse(IEnumerable<Toil> original, JobDriver driver)
        {
            foreach (Toil toil in original)
            {
                yield return toil;
            }

            Toil rinse = ToilMaker.MakeToil("RDF_DBH_ShowerSmallLatexRinse");
            rinse.initAction = delegate
            {
                Pawn pawn = driver.pawn;
                if (pawn == null || pawn.health == null || pawn.RaceProps == null || !pawn.RaceProps.Humanlike)
                {
                    return;
                }

                if (RDFLatexCoatingUtility.GetCoating(pawn) == null)
                {
                    return;
                }

                if (RDFLatexCoatingUtility.RemoveAmount(pawn, NormalShowerRemovalAmount))
                {
                    if (RDFLatexCoatingUtility.GetCoating(pawn) == null)
                    {
                        RDFLatexCoatingMoodUtility.ApplyMemory(pawn, LatexCoatingMoodContext.FullRemoval);
                    }
                    else
                    {
                        RDFLatexCoatingMoodUtility.ApplyMemory(pawn, LatexCoatingMoodContext.PartialRemoval);
                    }
                }
            };
            rinse.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return rinse;
        }
    }
}
