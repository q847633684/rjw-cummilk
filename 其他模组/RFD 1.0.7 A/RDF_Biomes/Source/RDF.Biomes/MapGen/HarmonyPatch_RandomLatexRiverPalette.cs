using HarmonyLib;
using RimWorld;
using Verse;

namespace RDF.Biomes.MapGen
{
    /// <summary>
    /// Gives every newly generated RDF planetary map one coherent latex-river palette.
    /// The choice is made once after vanilla GenStep_Terrain has generated the map:
    /// 50% black moving latex, 50% pink moving latex.
    /// Still-water lakes/pools are deliberately left untouched.
    /// </summary>
    [HarmonyPatch(typeof(GenStep_Terrain), "Generate")]
    internal static class HarmonyPatch_RandomLatexRiverPalette
    {
        [HarmonyPriority(Priority.Last)]
        [HarmonyPostfix]
        private static void Postfix(Map map)
        {
            if (map == null || map.Biome == null || !IsRDFPlanetaryBiome(map.Biome.defName))
            {
                return;
            }

            TerrainDef blackShallow = DefDatabase<TerrainDef>.GetNamedSilentFail("RDF_BlackLatexMovingShallow");
            TerrainDef blackDeep = DefDatabase<TerrainDef>.GetNamedSilentFail("RDF_BlackLatexMovingChestDeep");
            TerrainDef pinkShallow = DefDatabase<TerrainDef>.GetNamedSilentFail("RDF_PinkLatexMovingShallow");
            TerrainDef pinkDeep = DefDatabase<TerrainDef>.GetNamedSilentFail("RDF_PinkLatexMovingChestDeep");

            if (blackShallow == null || blackDeep == null || pinkShallow == null || pinkDeep == null)
            {
                Log.Warning("[RDF Biomes] Random latex river palette skipped because one or more moving-latex TerrainDefs are missing.");
                return;
            }

            bool usePink = Rand.Chance(0.5f);
            TerrainDef targetShallow = usePink ? pinkShallow : blackShallow;
            TerrainDef targetDeep = usePink ? pinkDeep : blackDeep;
            int riverCells = 0;
            int changedCells = 0;

            for (int x = 0; x < map.Size.x; x++)
            {
                for (int z = 0; z < map.Size.z; z++)
                {
                    IntVec3 cell = new IntVec3(x, 0, z);
                    TerrainDef current = cell.GetTerrain(map);

                    if (current == blackShallow || current == pinkShallow)
                    {
                        riverCells++;
                        if (current != targetShallow)
                        {
                            map.terrainGrid.SetTerrain(cell, targetShallow);
                            changedCells++;
                        }
                    }
                    else if (current == blackDeep || current == pinkDeep)
                    {
                        riverCells++;
                        if (current != targetDeep)
                        {
                            map.terrainGrid.SetTerrain(cell, targetDeep);
                            changedCells++;
                        }
                    }
                }
            }

            if (riverCells > 0)
            {
                Log.Message("[RDF Biomes] Map latex river palette: " + (usePink ? "PINK" : "BLACK") +
                    " (" + riverCells + " river cells, " + changedCells + " recolored).");
            }
        }

        private static bool IsRDFPlanetaryBiome(string defName)
        {
            return defName == "RDF_RubberizedWastes" ||
                   defName == "RDF_LatexMarsh" ||
                   defName == "RDF_RubberCrystalFields";
        }
    }
}
