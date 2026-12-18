using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RDF.Clothes
{
    internal static class RDFAnythingOutfitFixUtility
    {
        private static readonly string[] AnythingTokens = new string[] { "anything", "alles" };

        internal static void ApplyToCurrentGame()
        {
            try
            {
                if (Current.Game == null || Current.Game.outfitDatabase == null || Current.Game.outfitDatabase.AllOutfits == null) return;
                List<ApparelPolicy> outfits = Current.Game.outfitDatabase.AllOutfits;
                for (int i = 0; i < outfits.Count; i++)
                    TryApplyToOutfit(outfits[i]);
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Clothes] Anything outfit auto-allow pass failed: " + ex.Message);
            }
        }

        internal static void TryApplyToOutfit(ApparelPolicy outfit)
        {
            if (outfit == null || outfit.filter == null) return;
            string label = (outfit.label ?? string.Empty).ToLowerInvariant();
            bool isAnything = false;
            for (int i = 0; i < AnythingTokens.Length; i++)
            {
                if (label.Contains(AnythingTokens[i]))
                {
                    isAnything = true;
                    break;
                }
            }
            if (!isAnything) return;

            List<ThingDef> defs = DefDatabase<ThingDef>.AllDefsListForReading;
            for (int i = 0; i < defs.Count; i++)
            {
                ThingDef def = defs[i];
                if (def == null || !def.IsApparel || string.IsNullOrEmpty(def.defName)) continue;
                if (!def.defName.StartsWith("RDF_", StringComparison.Ordinal)) continue;
                outfit.filter.SetAllow(def, true);
            }
        }
    }

    [HarmonyPatch(typeof(Game), "FinalizeInit")]
    internal static class Patch_RDFAnythingOutfitFix_GameFinalizeInit
    {
        static void Postfix()
        {
            RDFAnythingOutfitFixUtility.ApplyToCurrentGame();
        }
    }

    [HarmonyPatch(typeof(OutfitDatabase), "MakeNewOutfit")]
    internal static class Patch_RDFAnythingOutfitFix_MakeNewOutfit
    {
        static void Postfix(ApparelPolicy __result)
        {
            RDFAnythingOutfitFixUtility.TryApplyToOutfit(__result);
        }
    }
}
