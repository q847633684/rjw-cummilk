using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace RDF.Biomes.WorldGen
{
    /// <summary>
    /// A normal land biome may border an RDF_LatexPollutedOcean world tile.
    /// Vanilla local coast generation normally chooses ocean terrain from the
    /// LAND biome (MapGenUtility.*OceanWaterTerrainAt), which would otherwise
    /// produce ordinary blue ocean on that map.
    ///
    /// If the map's world tile touches at least one RDF latex-polluted ocean
    /// tile, every ocean-water cell generated for that map is forced to use
    /// the RDF polluted-ocean terrain. Rivers/lakes are untouched because they
    /// use the separate fresh/moving-water helpers.
    /// </summary>
    public static class RDFLatexPollutedOceanMapTerrainUtility
    {
        private const string ShallowDefName = "RDF_LatexPollutedOceanShallow";
        private const string DeepDefName = "RDF_LatexPollutedOceanDeep";

        public static bool MapTouchesLatexPollutedOcean(Map map)
        {
            if (map == null || Find.WorldGrid == null || !map.Tile.Valid)
                return false;

            List<PlanetTile> neighbors = new List<PlanetTile>(8);
            Find.WorldGrid.GetTileNeighbors(map.Tile, neighbors);
            for (int i = 0; i < neighbors.Count; i++)
            {
                Tile tile = neighbors[i].Tile;
                if (tile != null && RDFLatexPollutedOceanUtility.IsLatexPollutedOcean(tile.PrimaryBiome))
                    return true;
            }

            return false;
        }

        public static TerrainDef ShallowTerrain => DefDatabase<TerrainDef>.GetNamedSilentFail(ShallowDefName);
        public static TerrainDef DeepTerrain => DefDatabase<TerrainDef>.GetNamedSilentFail(DeepDefName);
    }

    [HarmonyPatch(typeof(MapGenUtility), nameof(MapGenUtility.ShallowOceanWaterTerrainAt))]
    public static class HarmonyPatch_RDFLatexOcean_ShallowOceanTerrainAt
    {
        [HarmonyPostfix]
        public static void Postfix(Map map, ref TerrainDef __result)
        {
            if (!RDFLatexPollutedOceanMapTerrainUtility.MapTouchesLatexPollutedOcean(map))
                return;

            TerrainDef terrain = RDFLatexPollutedOceanMapTerrainUtility.ShallowTerrain;
            if (terrain != null)
                __result = terrain;
        }
    }

    [HarmonyPatch(typeof(MapGenUtility), nameof(MapGenUtility.DeepOceanWaterTerrainAt))]
    public static class HarmonyPatch_RDFLatexOcean_DeepOceanTerrainAt
    {
        [HarmonyPostfix]
        public static void Postfix(Map map, ref TerrainDef __result)
        {
            if (!RDFLatexPollutedOceanMapTerrainUtility.MapTouchesLatexPollutedOcean(map))
                return;

            TerrainDef terrain = RDFLatexPollutedOceanMapTerrainUtility.DeepTerrain;
            if (terrain != null)
                __result = terrain;
        }
    }
}
