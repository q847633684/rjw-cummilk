using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RDF.SpermSystems.RJWIntegration
{
    [StaticConstructorOnStartup]
    public static class RDFSpermRJWBootstrap
    {
        static RDFSpermRJWBootstrap()
        {
            try
            {
                Type driverType = AccessTools.TypeByName("rjw.JobDriver_SexBaseInitiator");
                MethodInfo target = driverType != null ? AccessTools.Method(driverType, "End") : null;
                MethodInfo postfix = AccessTools.Method(typeof(RDFSpermRJWBootstrap), "EndPostfix");

                if (target == null || postfix == null)
                {
                    Log.Warning("[RDF Sperm] RJW is active but JobDriver_SexBaseInitiator.End was not found. Filled-bag auto production is disabled.");
                    return;
                }

                Harmony harmony = new Harmony("rdf.rubberdollfactory.spermsystems.rjw.production");
                harmony.Patch(target, null, new HarmonyMethod(postfix), null, null);
                Log.Message("[RDF Sperm] RJW completed-interaction filled-bag production bridge loaded.");
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Sperm] Could not initialize RJW filled-bag production bridge: " + ex.Message);
            }
        }

        // Harmony resolves ___pawn from JobDriver's pawn field. This is the same
        // narrow interaction-end point used by other installed RJW integrations,
        // avoiding map scans or per-tick polling.
        public static void EndPostfix(Pawn ___pawn)
        {
            try
            {
                Pawn pawn = ___pawn;
                if (!RDF.SpermSystems.SpermUtility.IsAdultHumanlike(pawn))
                {
                    return;
                }

                if (!pawn.Spawned || pawn.Map == null || pawn.Dead)
                {
                    return;
                }

                Thing bag = ThingMaker.MakeThing(RDF.SpermSystems.RDFSpermDefOf.RDF_FilledBag);
                if (bag == null)
                {
                    return;
                }

                if (!GenPlace.TryPlaceThing(bag, pawn.Position, pawn.Map, ThingPlaceMode.Near))
                {
                    if (!bag.Destroyed)
                    {
                        bag.Destroy(DestroyMode.Vanish);
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Sperm] Filled-bag production after RJW interaction failed safely: " + ex.Message);
            }
        }
    }
}
