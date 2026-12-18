using System;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace RDF.Biomes.WorldGen
{
    /// <summary>
    /// Final standalone world-placement logic for the three RDF planetary biomes.
    ///
    /// Each RDF biome first asks its closest vanilla biome worker whether the tile
    /// is climatically appropriate. A deterministic smooth world-space field then
    /// selects clustered subsets of those eligible tiles. This preserves the
    /// corresponding vanilla biome instead of replacing it globally.
    ///
    /// No Rand state is consumed, so identical world seeds remain deterministic.
    /// </summary>
    public static class RDFBiomePlacement
    {
        public static bool InCluster(PlanetTile planetTile, int salt, float threshold)
        {
            if (!planetTile.Valid || Find.WorldGrid == null)
            {
                return false;
            }

            Vector2 longLat = Find.WorldGrid.LongLatOf(planetTile);
            double lon = longLat.x;
            double lat = longLat.y;

            // Smooth low-frequency field. Salt shifts each RDF biome's patches
            // so Wastes/Marsh/Fields do not all choose the same world regions.
            double phaseA = (salt & 255) * 0.73;
            double phaseB = ((salt >> 8) & 255) * 0.51;
            double phaseC = ((salt >> 16) & 255) * 0.37;

            double field =
                Math.Sin((lon + phaseA) * 0.095) +
                Math.Cos((lat - phaseB) * 0.135) +
                0.55 * Math.Sin((lon + lat + phaseC) * 0.055);

            // Tiny deterministic boundary jitter prevents perfectly smooth edges.
            field += HashSigned(planetTile.tileId ^ salt) * 0.12;

            return field > threshold;
        }

        private static float HashSigned(int value)
        {
            unchecked
            {
                uint x = (uint)value;
                x ^= x << 13;
                x ^= x >> 17;
                x ^= x << 5;
                float zeroToOne = (x & 0x00FFFFFFu) / 16777215f;
                return zeroToOne * 2f - 1f;
            }
        }
    }

    public sealed class BiomeWorker_RDFRubberizedWastes : BiomeWorker_Desert
    {
        private const int Salt = 0x52DF1101;

        public override float GetScore(BiomeDef biome, Tile tile, PlanetTile planetTile)
        {
            float parentScore = base.GetScore(biome, tile, planetTile);
            if (parentScore <= 0f || tile.WaterCovered)
            {
                return 0f;
            }

            // Roughly one tenth of Desert-compatible regions, in broad clusters.
            if (!RDFBiomePlacement.InCluster(planetTile, Salt, 1.45f))
            {
                return 0f;
            }

            return parentScore + 1.5f;
        }
    }

    public sealed class BiomeWorker_RDFLatexMarsh : BiomeWorker_TemperateSwamp
    {
        private const int Salt = 0x52DF2202;

        public override float GetScore(BiomeDef biome, Tile tile, PlanetTile planetTile)
        {
            float parentScore = base.GetScore(biome, tile, planetTile);
            if (parentScore <= 0f || tile.WaterCovered)
            {
                return 0f;
            }

            // Swamps are naturally less common, so Latex Marsh gets a slightly
            // wider clustered share of swamp-compatible climate.
            if (!RDFBiomePlacement.InCluster(planetTile, Salt, 1.35f))
            {
                return 0f;
            }

            return parentScore + 1.5f;
        }
    }

    public sealed class BiomeWorker_RDFRubberCrystalFields : BiomeWorker_AridShrubland
    {
        private const int Salt = 0x52DF3303;

        public override float GetScore(BiomeDef biome, Tile tile, PlanetTile planetTile)
        {
            float parentScore = base.GetScore(biome, tile, planetTile);
            if (parentScore <= 0f || tile.WaterCovered)
            {
                return 0f;
            }

            // Roughly one tenth of Arid Shrubland-compatible regions.
            if (!RDFBiomePlacement.InCluster(planetTile, Salt, 1.40f))
            {
                return 0f;
            }

            return parentScore + 1.5f;
        }
    }
}
