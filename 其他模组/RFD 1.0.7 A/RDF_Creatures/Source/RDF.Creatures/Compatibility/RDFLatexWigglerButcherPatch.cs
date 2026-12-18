using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RDF.Creatures
{
    /// <summary>
    /// Early Latex Wiggler colonies remain inside a corpse. If the corpse is butchered
    /// before the colony was mature enough to escape on death, the live Wigglers spill out.
    /// </summary>
    [HarmonyPatch]
    public static class RDFLatexWigglerButcherPatch
    {
        private static MethodBase TargetMethod()
        {
            return AccessTools.Method(typeof(Corpse), "ButcherProducts", new[] { typeof(Pawn), typeof(float) });
        }

        private static IEnumerable<Thing> Postfix(IEnumerable<Thing> __result, Corpse __instance)
        {
            foreach (Thing product in __result)
                yield return product;

            Pawn innerPawn = __instance?.InnerPawn;
            if (innerPawn?.health == null)
                yield break;

            HediffDef colonyDef = DefDatabase<HediffDef>.GetNamedSilentFail("RDF_LatexWigglerColony");
            if (colonyDef == null)
                yield break;

            Hediff_RDFLatexWigglerColony colony =
                innerPawn.health.hediffSet.GetFirstHediffOfDef(colonyDef) as Hediff_RDFLatexWigglerColony;
            if (colony == null)
                yield break;

            int count = colony.ClaimForButchering();
            if (count <= 0)
                yield break;

            Map map = __instance.MapHeld;
            IntVec3 cell = __instance.PositionHeld;
            if (map == null || !cell.IsValid)
                yield break;

            int spawned = RDFLatexWigglerLifecycleUtility.SpawnWildWigglers(cell, map, count);
            if (spawned > 0)
            {
                RDFCreatureThoughtUtility.GiveNearbyAdultColonistsMemory(
                    map,
                    cell,
                    9f,
                    "RDF_WitnessedWigglerRelease",
                    innerPawn);

                Messages.Message(
                    "A latex wiggler colony spills out during butchering.",
                    new TargetInfo(cell, map),
                    MessageTypeDefOf.ThreatSmall);
            }
        }
    }
}
