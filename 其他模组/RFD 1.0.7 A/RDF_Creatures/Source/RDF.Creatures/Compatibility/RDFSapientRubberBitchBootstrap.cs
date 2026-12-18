using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RDF.Creatures
{
    /// <summary>
    /// Ensures every pawn generated with RDF_SapientRubberBitch PawnKind receives
    /// the finished RDF Genes package immediately after generation.
    ///
    /// This deliberately does NOT patch/alter RDF_RubberBitch animals.
    /// </summary>
    [StaticConstructorOnStartup]
    public static class RDFSapientRubberBitchBootstrap
    {
        private const string HarmonyId = "rdf.creatures.sapientrubberbitch.genes";
        private const string SapientKind = "RDF_SapientRubberBitch";

        static RDFSapientRubberBitchBootstrap()
        {
            try
            {
                var harmony = new Harmony(HarmonyId);
                MethodInfo postfix = AccessTools.Method(typeof(RDFSapientRubberBitchBootstrap), nameof(GeneratePawnPostfix));

                foreach (MethodInfo method in typeof(PawnGenerator)
                    .GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
                    .Where(m => m.Name == "GeneratePawn" && m.ReturnType == typeof(Pawn)))
                {
                    harmony.Patch(method, postfix: new HarmonyMethod(postfix));
                }

                Log.Message("[RDF Creatures] Sapient Rubber Bitch latent-gene activation hook active.");
            }
            catch (Exception ex)
            {
                Log.Error("[RDF Creatures] Failed to install Sapient Rubber Bitch generation hook: " + ex);
            }
        }

        public static void GeneratePawnPostfix(Pawn __result)
        {
            if (__result?.kindDef?.defName != SapientKind)
                return;

            __result.gender = Gender.Female;
            string status = RDFGenesBridge.ApplySentientRubberBitchGenes(__result);
            Log.Message("[RDF Creatures] Generated Sapient Rubber Bitch: " + status);
        }
    }
}
