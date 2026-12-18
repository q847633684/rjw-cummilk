using System;
using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace RDF.Biomes.WorldGen
{
    /// <summary>
    /// Final world-generation pass for coast-connected latex-polluted ocean.
    ///
    /// It runs after vanilla Features, so lakes, rivers, coast mutators, roads and
    /// world features all see ordinary Ocean during their own generation. It then
    /// replaces only Ocean tiles that are connected to a coastline of one of the
    /// three RDF planetary land biomes.
    ///
    /// Expansion is deterministic and never consumes Rand state.
    /// </summary>
    public sealed class WorldGenStep_RDFLatexPollutedOcean : WorldGenStep
    {
        private const string PollutedOceanDefName = "RDF_LatexPollutedOcean";
        private const int HashSalt = unchecked((int)0x52DF0CEA);
        private const int MaxDepth = 6;

        // Index = distance in world hexes from an RDF coast. Rings 1 and 2 are
        // guaranteed; outer rings become progressively more irregular.
        private static readonly float[] KeepChanceByDepth =
        {
            0f,
            1.00f,
            1.00f,
            0.96f,
            0.82f,
            0.62f,
            0.38f
        };

        public override int SeedPart => 1390341354;

        public override void GenerateFresh(string seed, PlanetLayer layer)
        {
            if (layer == null || Find.WorldGrid == null || layer != Find.WorldGrid.Surface || layer.Tiles.Count == 0)
                return;

            BiomeDef vanillaOcean = BiomeDefOf.Ocean;
            BiomeDef pollutedOcean = DefDatabase<BiomeDef>.GetNamedSilentFail(PollutedOceanDefName);
            if (vanillaOcean == null || pollutedOcean == null)
                return;

            int tileCount = layer.Tiles.Count;
            int[] depth = new int[tileCount];
            bool[] visited = new bool[tileCount];
            for (int i = 0; i < depth.Length; i++)
                depth[i] = -1;

            Queue<PlanetTile> queue = new Queue<PlanetTile>();
            List<PlanetTile> neighbors = new List<PlanetTile>(8);
            int coastalSeeds = 0;

            // Seed only from actual Ocean hexes directly touching an RDF land biome.
            for (int i = 0; i < tileCount; i++)
            {
                if (layer[i].PrimaryBiome != vanillaOcean)
                    continue;

                PlanetTile oceanTile = new PlanetTile(i, layer);
                neighbors.Clear();
                layer.GetTileNeighbors(oceanTile, neighbors);

                bool touchesRdfLand = false;
                for (int n = 0; n < neighbors.Count; n++)
                {
                    if (RDFLatexPollutedOceanUtility.IsRDFLandBiome(layer[neighbors[n]].PrimaryBiome))
                    {
                        touchesRdfLand = true;
                        break;
                    }
                }

                if (!touchesRdfLand)
                    continue;

                depth[i] = 1;
                visited[i] = true;
                queue.Enqueue(oceanTile);
                coastalSeeds++;
            }

            if (coastalSeeds == 0)
                return;

            // Grow one connected, ragged belt into contiguous vanilla Ocean only.
            while (queue.Count > 0)
            {
                PlanetTile current = queue.Dequeue();
                int currentDepth = depth[current.tileId];
                if (currentDepth >= MaxDepth)
                    continue;

                neighbors.Clear();
                layer.GetTileNeighbors(current, neighbors);
                int nextDepth = currentDepth + 1;

                for (int n = 0; n < neighbors.Count; n++)
                {
                    PlanetTile candidate = neighbors[n];
                    int id = candidate.tileId;
                    if (id < 0 || id >= tileCount || visited[id])
                        continue;

                    visited[id] = true;
                    if (layer[id].PrimaryBiome != vanillaOcean)
                        continue;

                    if (!KeepAtDepth(id, nextDepth))
                        continue;

                    depth[id] = nextDepth;
                    queue.Enqueue(candidate);
                }
            }

            int converted = 0;
            for (int i = 0; i < tileCount; i++)
            {
                if (depth[i] <= 0)
                    continue;

                layer[i].PrimaryBiome = pollutedOcean;
                converted++;
            }

            if (converted > 0)
                Log.Message("[RDF Biomes] Latex-polluted ocean generated: " + converted +
                    " ocean tile(s) from " + coastalSeeds + " RDF coastal seed tile(s).");
        }

        private static bool KeepAtDepth(int tileId, int depth)
        {
            if (depth <= 0 || depth >= KeepChanceByDepth.Length)
                return false;

            float chance = KeepChanceByDepth[depth];
            if (chance >= 0.9999f)
                return true;

            return Hash01(tileId) <= chance;
        }

        private static float Hash01(int tileId)
        {
            unchecked
            {
                uint x = (uint)(tileId ^ HashSalt ^ (Find.World == null ? 0 : Find.World.info.Seed));
                x ^= x << 13;
                x ^= x >> 17;
                x ^= x << 5;
                return (x & 0x00FFFFFFu) / 16777215f;
            }
        }
    }

    public static class RDFLatexPollutedOceanUtility
    {
        public const string PollutedOceanDefName = "RDF_LatexPollutedOcean";

        public static bool IsRDFLandBiome(BiomeDef biome)
        {
            if (biome == null || string.IsNullOrEmpty(biome.defName))
                return false;

            string name = biome.defName;
            return name == "RDF_RubberizedWastes"
                || name == "RDF_LatexMarsh"
                || name == "RDF_RubberCrystalFields";
        }

        public static bool IsLatexPollutedOcean(BiomeDef biome)
        {
            return biome != null && biome.defName == PollutedOceanDefName;
        }

        public static bool IsOceanLike(BiomeDef biome)
        {
            return biome == BiomeDefOf.Ocean || IsLatexPollutedOcean(biome);
        }
    }
}
