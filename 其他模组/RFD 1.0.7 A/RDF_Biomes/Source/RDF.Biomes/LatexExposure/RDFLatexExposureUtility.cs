using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace RDF.Biomes.LatexExposure
{
    public enum RDFLatexExposureColor
    {
        None,
        Black,
        Pink
    }

    [DefOf]
    public static class RDFLatexExposureDefOf
    {
        public static HediffDef RDF_BlackLatexCoating;
        public static HediffDef RDF_PinkLatexCoating;
        public static WeatherDef RDF_PinkLatexRain;
        public static WeatherDef RDF_BlackLatexRain;
        public static WeatherDef RDF_MixedLatexRain;

        static RDFLatexExposureDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(RDFLatexExposureDefOf));
        }
    }

    public static class RDFLatexExposureUtility
    {
        private static readonly System.Reflection.FieldInfo CurWeatherField =
            HarmonyLib.AccessTools.Field(typeof(WeatherManager), "curWeather");
        public const string RJWPackageId = "rim.job.world";

        // Pawn.Tick is sampled once per 60 ticks.
        // Shallow exposure reaches maximum in roughly 6 in-game hours.
        // Deep/chest-deep exposure reaches maximum in roughly 2.4 in-game hours.
        public const float ShallowExposurePerSample = 0.004f;
        public const float DeepExposurePerSample = 0.010f;

        // A fully saturated coating wears off in roughly half a RimWorld day.
        public const float DecayPer250Ticks = 0.008f;

        // At full pink coating this lowers RJW's satisfaction-style Sex need by
        // roughly 0.05 per RimWorld day. Low Sex need = more aroused/horny in RJW.
        public const float PinkRJWArousalPer600TicksAtFull = 0.0005f;

        // Rain exposure is intentionally slower than standing/swimming in liquid latex.
        // A typical rain therefore leaves a noticeable residue without instantly saturating a pawn.
        public const float PureRainExposurePerSample = 0.0020f;
        public const float MixedRainExposurePerSample = 0.0010f;

        public static bool EligibleForEnvironmentalCoating(Pawn pawn)
        {
            return pawn != null
                && !pawn.Dead
                && pawn.health != null
                && pawn.RaceProps != null
                && !pawn.RaceProps.IsMechanoid
                && (pawn.RaceProps.Humanlike || pawn.RaceProps.Animal);
        }

        public static bool IsAdultForRJW(Pawn pawn)
        {
            return EligibleForEnvironmentalCoating(pawn)
                && (pawn.DevelopmentalStage & DevelopmentalStage.Adult) != 0;
        }

        public static TerrainDef CurrentTerrain(Pawn pawn)
        {
            if (pawn == null || !pawn.Spawned || pawn.Map == null)
            {
                return null;
            }

            return pawn.Position.GetTerrain(pawn.Map);
        }

        public static bool IsLatexPollutedOceanTerrain(TerrainDef terrain, out bool deep)
        {
            deep = false;
            if (terrain == null || string.IsNullOrEmpty(terrain.defName))
                return false;

            if (terrain.defName == "RDF_LatexPollutedOceanShallow")
                return true;

            if (terrain.defName == "RDF_LatexPollutedOceanDeep")
            {
                deep = true;
                return true;
            }

            return false;
        }

        public static RDFLatexExposureColor CurrentLatexColor(Pawn pawn, out bool deep)
        {
            deep = false;
            TerrainDef terrain = CurrentTerrain(pawn);
            if (terrain == null || string.IsNullOrEmpty(terrain.defName))
            {
                return RDFLatexExposureColor.None;
            }

            switch (terrain.defName)
            {
                case "RDF_BlackLatexShallow":
                case "RDF_BlackLatexMovingShallow":
                    return RDFLatexExposureColor.Black;

                case "RDF_BlackLatexDeep":
                case "RDF_BlackLatexMovingChestDeep":
                    deep = true;
                    return RDFLatexExposureColor.Black;

                case "RDF_PinkLatexShallow":
                case "RDF_PinkLatexMovingShallow":
                    return RDFLatexExposureColor.Pink;

                case "RDF_PinkLatexDeep":
                case "RDF_PinkLatexMovingChestDeep":
                    deep = true;
                    return RDFLatexExposureColor.Pink;

                default:
                    return RDFLatexExposureColor.None;
            }
        }

        public static bool IsStandingInMatchingLatex(Pawn pawn, HediffDef coatingDef)
        {
            bool pollutedDeep;
            if (IsLatexPollutedOceanTerrain(CurrentTerrain(pawn), out pollutedDeep))
            {
                return coatingDef == RDFLatexExposureDefOf.RDF_BlackLatexCoating
                    || coatingDef == RDFLatexExposureDefOf.RDF_PinkLatexCoating;
            }

            bool deep;
            RDFLatexExposureColor color = CurrentLatexColor(pawn, out deep);
            if (coatingDef == RDFLatexExposureDefOf.RDF_BlackLatexCoating)
            {
                return color == RDFLatexExposureColor.Black;
            }

            if (coatingDef == RDFLatexExposureDefOf.RDF_PinkLatexCoating)
            {
                return color == RDFLatexExposureColor.Pink;
            }

            return false;
        }

        // Public reusable entry point for terrain exposure now and rain incidents later.
        public static void ApplyExposure(Pawn pawn, RDFLatexExposureColor color, float amount)
        {
            if (!EligibleForEnvironmentalCoating(pawn) || amount <= 0f)
            {
                return;
            }

            HediffDef def = color == RDFLatexExposureColor.Black
                ? RDFLatexExposureDefOf.RDF_BlackLatexCoating
                : color == RDFLatexExposureColor.Pink
                    ? RDFLatexExposureDefOf.RDF_PinkLatexCoating
                    : null;

            if (def == null)
            {
                return;
            }

            Hediff coating = pawn.health.hediffSet.GetFirstHediffOfDef(def);
            if (coating == null)
            {
                coating = HediffMaker.MakeHediff(def, pawn);
                coating.Severity = Mathf.Clamp(amount, 0.01f, 1f);
                pawn.health.AddHediff(coating);
            }
            else
            {
                coating.Severity = Mathf.Clamp(coating.Severity + amount, 0.01f, 1f);
            }
        }

        public static void ApplyTerrainExposure(Pawn pawn)
        {
            if (!EligibleForEnvironmentalCoating(pawn) || !pawn.Spawned)
            {
                return;
            }

            bool pollutedDeep;
            if (IsLatexPollutedOceanTerrain(CurrentTerrain(pawn), out pollutedDeep))
            {
                // Mixed contamination: keep total exposure equal to ordinary latex water,
                // split evenly between the existing black and pink coating systems.
                float amount = (pollutedDeep ? DeepExposurePerSample : ShallowExposurePerSample) * 0.5f;
                ApplyExposure(pawn, RDFLatexExposureColor.Black, amount);
                ApplyExposure(pawn, RDFLatexExposureColor.Pink, amount);
                return;
            }

            bool deep;
            RDFLatexExposureColor color = CurrentLatexColor(pawn, out deep);
            if (color == RDFLatexExposureColor.None)
            {
                return;
            }

            ApplyExposure(pawn, color, deep ? DeepExposurePerSample : ShallowExposurePerSample);
        }

        public static bool IsRDFPlanetaryBiome(Map map)
        {
            if (map == null || map.Biome == null || string.IsNullOrEmpty(map.Biome.defName))
            {
                return false;
            }

            string biome = map.Biome.defName;
            return biome == "RDF_RubberizedWastes"
                || biome == "RDF_LatexMarsh"
                || biome == "RDF_RubberCrystalFields";
        }

        public static WeatherDef CurrentWeather(Map map)
        {
            if (map == null || map.weatherManager == null)
            {
                return null;
            }

            // Cached once at startup instead of performing reflection for every pawn sample.
            return CurWeatherField == null
                ? null
                : CurWeatherField.GetValue(map.weatherManager) as WeatherDef;
        }

        public static RDFLatexExposureColor RainColor(Map map, out bool mixed)
        {
            mixed = false;
            WeatherDef weather = CurrentWeather(map);
            if (weather == null || string.IsNullOrEmpty(weather.defName))
            {
                return RDFLatexExposureColor.None;
            }

            if (weather.defName == "RDF_PinkLatexRain")
            {
                return RDFLatexExposureColor.Pink;
            }

            if (weather.defName == "RDF_BlackLatexRain")
            {
                return RDFLatexExposureColor.Black;
            }

            if (weather.defName == "RDF_MixedLatexRain")
            {
                mixed = true;
                return RDFLatexExposureColor.Pink;
            }

            return RDFLatexExposureColor.None;
        }

        public static void ApplyRainExposure(Pawn pawn)
        {
            if (pawn == null || pawn.Map == null)
            {
                return;
            }

            bool mixed;
            RDFLatexExposureColor color = RainColor(pawn.Map, out mixed);
            ApplyRainExposure(pawn, color, mixed);
        }

        // Batched sampler overload: rain/weather is resolved once per map sample
        // instead of once per pawn.
        public static void ApplyRainExposure(Pawn pawn, RDFLatexExposureColor color, bool mixed)
        {
            if (!EligibleForEnvironmentalCoating(pawn)
                || !pawn.Spawned
                || pawn.Map == null
                || pawn.Position.Roofed(pawn.Map)
                || color == RDFLatexExposureColor.None)
            {
                return;
            }

            if (mixed)
            {
                ApplyExposure(pawn, RDFLatexExposureColor.Pink, MixedRainExposurePerSample);
                ApplyExposure(pawn, RDFLatexExposureColor.Black, MixedRainExposurePerSample);
            }
            else
            {
                ApplyExposure(pawn, color, PureRainExposurePerSample);
            }
        }

        public static void ApplySmallRJWArousal(Pawn pawn, float coatingSeverity)
        {
            if (!IsAdultForRJW(pawn)
                || !ModsConfig.IsActive(RJWPackageId)
                || pawn.needs == null
                || pawn.needs.AllNeeds == null)
            {
                return;
            }

            List<Need> needs = pawn.needs.AllNeeds;
            for (int i = 0; i < needs.Count; i++)
            {
                Need need = needs[i];
                if (need == null)
                {
                    continue;
                }

                string typeName = need.GetType().FullName ?? string.Empty;
                string defName = need.def == null ? string.Empty : (need.def.defName ?? string.Empty);

                bool looksLikeRJWSexNeed =
                    typeName.Equals("rjw.Need_Sex", StringComparison.Ordinal)
                    || typeName.EndsWith(".Need_Sex", StringComparison.Ordinal)
                    || defName.Equals("Sex", StringComparison.OrdinalIgnoreCase)
                    || defName.Equals("SexNeed", StringComparison.OrdinalIgnoreCase)
                    || (defName.IndexOf("RJW", StringComparison.OrdinalIgnoreCase) >= 0
                        && defName.IndexOf("Sex", StringComparison.OrdinalIgnoreCase) >= 0);

                if (!looksLikeRJWSexNeed)
                {
                    continue;
                }

                float amount = PinkRJWArousalPer600TicksAtFull * Mathf.Clamp01(coatingSeverity);
                need.CurLevel = Mathf.Max(0.01f, need.CurLevel - amount);
                return;
            }
        }
    }
}
