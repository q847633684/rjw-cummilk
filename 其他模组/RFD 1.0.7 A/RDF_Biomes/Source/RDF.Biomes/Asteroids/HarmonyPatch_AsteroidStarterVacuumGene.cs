using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RDF.Biomes.Asteroids
{
    /// <summary>
    /// Adds RDF Genes' finished Vacuum-Proof Doll gene to every player-starting pawn
    /// whenever the current scenario contains RDF's Asteroid Start Map part.
    ///
    /// The gene is added as a xenogene so a pawn's normal xenotype/endogenes remain intact.
    /// </summary>
    [HarmonyPatch(typeof(PawnGenerator), nameof(PawnGenerator.GeneratePawn), new[] { typeof(PawnGenerationRequest) })]
    public static class Patch_PawnGenerator_RDFAsteroidStarterVacuumGene
    {
        private const string VacuumGeneDefName = "RDF_Gene_VacuumProofDoll";
        private static bool missingGeneWarned;

        [HarmonyPostfix]
        public static void Postfix(PawnGenerationRequest request, ref Pawn __result)
        {
            if (__result == null || request.Context != PawnGenerationContext.PlayerStarter)
                return;

            if (!AsteroidStartActive())
                return;

            AddVacuumGene(__result);
        }

        private static bool AsteroidStartActive()
        {
            Scenario scenario = Find.Scenario;
            if (scenario == null || scenario.AllParts == null)
                return false;

            return scenario.AllParts.Any(part => part is ScenPart_RDFAsteroidStartMap);
        }

        private static void AddVacuumGene(Pawn pawn)
        {
            if (pawn == null || pawn.genes == null || !ModsConfig.BiotechActive)
                return;

            GeneDef geneDef = DefDatabase<GeneDef>.GetNamedSilentFail(VacuumGeneDefName);
            if (geneDef == null)
            {
                if (!missingGeneWarned)
                {
                    missingGeneWarned = true;
                    Log.Error("[RDF Biomes] Asteroid start requires RDF Genes gene '" +
                              VacuumGeneDefName + "', but the GeneDef is not loaded.");
                }
                return;
            }

            if (pawn.genes.GenesListForReading.Any(g => g != null && g.def == geneDef))
                return;

            pawn.genes.AddGene(geneDef, xenogene: true);
        }
    }
}
