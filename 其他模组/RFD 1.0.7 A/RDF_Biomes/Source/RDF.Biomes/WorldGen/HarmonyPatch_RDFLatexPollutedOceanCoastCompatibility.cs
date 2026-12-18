using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace RDF.Biomes.WorldGen
{
    /// <summary>
    /// Vanilla coast helpers compare neighboring biome defs directly against Ocean.
    /// Because the final RDF worldgen pass changes those neighboring Ocean defs to
    /// RDF_LatexPollutedOcean, teach the two runtime coast helpers that the custom
    /// water biome is still ocean for coastline geometry.
    /// </summary>
    [HarmonyPatch(typeof(World), nameof(World.CoastAngleAt))]
    public static class HarmonyPatch_RDFLatexOcean_CoastAngleAt
    {
        [HarmonyPrefix]
        public static bool Prefix(PlanetTile tile, BiomeDef waterBiome, ref float? __result)
        {
            if (waterBiome != BiomeDefOf.Ocean || Find.WorldGrid == null)
                return true;

            List<PlanetTile> neighbors = new List<PlanetTile>(8);
            Find.WorldGrid.GetTileNeighbors(tile, neighbors);

            List<PlanetTile> oceanNeighbors = neighbors
                .Where(t => RDFLatexPollutedOceanUtility.IsOceanLike(t.Tile.PrimaryBiome))
                .ToList();

            if (oceanNeighbors.Count == 0)
            {
                __result = null;
                return false;
            }

            float mean = GenMath.MeanAngle(oceanNeighbors
                .Select(t => Find.WorldGrid.GetHeadingFromTo(t, tile))
                .ToList());
            __result = (450f - mean) % 360f;
            return false;
        }
    }

    [HarmonyPatch(typeof(World), nameof(World.CoastDirectionAt))]
    public static class HarmonyPatch_RDFLatexOcean_CoastDirectionAt
    {
        [HarmonyPrefix]
        public static bool Prefix(PlanetTile tile, ref Rot4 __result)
        {
            if (!tile.Valid || Find.WorldGrid == null || tile.Tile.PrimaryBiome == null || !tile.Tile.PrimaryBiome.canBuildBase)
                return true;

            List<PlanetTile> neighbors = new List<PlanetTile>(8);
            List<Rot4> oceanDirections = new List<Rot4>(4);
            Find.WorldGrid.GetTileNeighbors(tile, neighbors);

            for (int i = 0; i < neighbors.Count; i++)
            {
                if (!RDFLatexPollutedOceanUtility.IsOceanLike(neighbors[i].Tile.PrimaryBiome))
                    continue;

                Rot4 rot = Find.WorldGrid.GetRotFromTo(tile, neighbors[i]);
                if (!oceanDirections.Contains(rot))
                    oceanDirections.Add(rot);
            }

            if (oceanDirections.Count == 0)
                return true; // preserve vanilla result/path if this is not an RDF-polluted coast.

            Rand.PushState();
            Rand.Seed = tile.GetHashCode();
            __result = oceanDirections[Rand.Range(0, oceanDirections.Count)];
            Rand.PopState();
            return false;
        }
    }
}
