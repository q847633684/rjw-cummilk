using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace RDF.Creatures
{
    /// <summary>
    /// Late-installed RJW compatibility for RDF synthetic animals that are intentionally
    /// ageless and may spawn at biological age 0 while already being on an adult /
    /// reproductive life stage.
    ///
    /// IMPORTANT: this patch must NOT be discovered by RDFCreaturesMod.PatchAll().
    /// Resolving / patching rjw.xxx from the Mod constructor can trigger rjw.xxx's static
    /// field initialization before RJW defs have loaded. RJW's xxx class contains direct
    /// DefDatabase.GetNamed() initializers (including RJW_Fertility), so doing that early
    /// leaves those fields null for the entire game session and breaks pawn generation.
    ///
    /// Therefore the patch is installed from a StaticConstructorOnStartup bootstrap,
    /// which RimWorld runs after defs have been loaded.
    /// </summary>
    public static class Patch_RJW_CanDoLoving_RDFAdultEligibility
    {
        private static readonly HashSet<string> SupportedAdultAnimalDefs = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "RDF_RubberBitch",
            "RDF_Dollmare_NonSentient",
            "RDF_PillowKitten",
            "RDF_Plugtail",
            "RDF_Udderbeast",
            "RDF_Inflatail",
            "RDF_LivingDisplayDoll",
            "RDF_DollQueen",
            "RDF_Siren",
            "RDF_Jellyray"
        };

        public static void Postfix(Pawn pawn, ref bool __result)
        {
            if (__result || pawn == null || pawn.def == null || pawn.RaceProps == null || !pawn.RaceProps.Animal)
                return;

            if (!SupportedAdultAnimalDefs.Contains(pawn.def.defName))
                return;

            // RDF synthetic adulthood is life-stage based rather than biological-age based.
            // For an animal, RJW can_do_loving() returns false here only because of its
            // RaceSupportDef teenAge / growth gate. Anatomy, settings, interaction type,
            // faction, reachability, etc. are checked elsewhere by RJW and remain untouched.
            if (pawn.ageTracker == null || pawn.ageTracker.CurLifeStage == null || !pawn.ageTracker.CurLifeStage.reproductive)
                return;

            __result = true;
        }
    }

    [StaticConstructorOnStartup]
    public static class RDFRJWAdultEligibilityBootstrap
    {
        private const string HarmonyId = "rdf.creatures.rjw.adulteligibility";

        static RDFRJWAdultEligibilityBootstrap()
        {
            if (!ModsConfig.IsActive(RDFRJWAnatomyUtility.RJWPackageId))
                return;

            try
            {
                Type xxxType = AccessTools.TypeByName("rjw.xxx");
                if (xxxType == null)
                {
                    Log.Warning("[RDF Creatures] RJW adult eligibility bridge skipped: rjw.xxx not found.");
                    return;
                }

                MethodInfo target = AccessTools.Method(xxxType, "can_do_loving", new[] { typeof(Pawn) });
                MethodInfo postfix = AccessTools.Method(typeof(Patch_RJW_CanDoLoving_RDFAdultEligibility), nameof(Patch_RJW_CanDoLoving_RDFAdultEligibility.Postfix));
                if (target == null || postfix == null)
                {
                    Log.Warning("[RDF Creatures] RJW adult eligibility bridge skipped: can_do_loving target/postfix not found.");
                    return;
                }

                new Harmony(HarmonyId).Patch(target, postfix: new HarmonyMethod(postfix));
                Log.Message("[RDF Creatures] RJW adult eligibility bridge installed after def load (v0.19a1 safe init).");
            }
            catch (Exception ex)
            {
                Log.Error("[RDF Creatures] Failed to install late RJW adult eligibility bridge: " + ex);
            }
        }
    }
}
