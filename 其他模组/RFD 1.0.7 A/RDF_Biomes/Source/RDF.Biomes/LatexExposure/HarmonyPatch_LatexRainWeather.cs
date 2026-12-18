using HarmonyLib;
using RimWorld;
using Verse;

namespace RDF.Biomes.LatexExposure
{
    [HarmonyPatch(typeof(WeatherManager), "TransitionTo")]
    public static class Patch_WeatherManager_TransitionTo_RDFLatexRain
    {
        private static readonly System.Reflection.FieldInfo MapField =
            AccessTools.Field(typeof(WeatherManager), "map");

        public static void Prefix(WeatherManager __instance, ref WeatherDef __0)
        {
            if (__instance == null || __0 == null || __0.defName != "Rain")
            {
                return;
            }

            Map map = MapField == null ? null : MapField.GetValue(__instance) as Map;
            if (!RDFLatexExposureUtility.IsRDFPlanetaryBiome(map))
            {
                return;
            }

            WeatherDef replacement = ChooseForBiome(map.Biome.defName);
            if (replacement != null)
            {
                __0 = replacement;
            }
        }

        private static WeatherDef ChooseForBiome(string biomeDefName)
        {
            float roll = Rand.Value;

            // Rubberized Wastes: black-dominant.
            if (biomeDefName == "RDF_RubberizedWastes")
            {
                if (roll < 0.60f)
                    return RDFLatexExposureDefOf.RDF_BlackLatexRain;
                if (roll < 0.80f)
                    return RDFLatexExposureDefOf.RDF_PinkLatexRain;
                return RDFLatexExposureDefOf.RDF_MixedLatexRain;
            }

            // Latex Marsh: pink-dominant.
            if (biomeDefName == "RDF_LatexMarsh")
            {
                if (roll < 0.65f)
                    return RDFLatexExposureDefOf.RDF_PinkLatexRain;
                if (roll < 0.80f)
                    return RDFLatexExposureDefOf.RDF_BlackLatexRain;
                return RDFLatexExposureDefOf.RDF_MixedLatexRain;
            }

            // Rubber Crystal Fields: balanced.
            if (biomeDefName == "RDF_RubberCrystalFields")
            {
                if (roll < 0.40f)
                    return RDFLatexExposureDefOf.RDF_PinkLatexRain;
                if (roll < 0.80f)
                    return RDFLatexExposureDefOf.RDF_BlackLatexRain;
                return RDFLatexExposureDefOf.RDF_MixedLatexRain;
            }

            return null;
        }
    }
}
