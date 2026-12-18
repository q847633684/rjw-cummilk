using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RDF.Creatures
{
    /// <summary>
    /// If an infected corpse reaches a butcher table before mature young escaped,
    /// the internal cluster is recovered as hatchable Facehugger eggs.
    /// </summary>
    [HarmonyPatch]
    public static class RDFFacehuggerButcherPatch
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

            HediffDef eggHediffDef = DefDatabase<HediffDef>.GetNamedSilentFail("RDF_FacehuggerEggs");
            if (eggHediffDef == null)
                yield break;

            Hediff_RDFFacehuggerEggs eggs =
                innerPawn.health.hediffSet.GetFirstHediffOfDef(eggHediffDef) as Hediff_RDFFacehuggerEggs;
            if (eggs == null)
                yield break;

            int count = eggs.ClaimForButchering();
            if (count <= 0)
                yield break;

            ThingDef eggThingDef = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_FacehuggerEgg");
            if (eggThingDef == null)
            {
                Log.Warning("[RDF Creatures] Could not recover Facehugger eggs while butchering: RDF_FacehuggerEgg ThingDef missing.");
                yield break;
            }

            Thing recovered = ThingMaker.MakeThing(eggThingDef);
            recovered.stackCount = count > recovered.def.stackLimit ? recovered.def.stackLimit : count;
            yield return recovered;
        }
    }
}
