using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RDF.Biomes.Creatures
{
    /// <summary>
    /// Special spawning for native RDF creatures that should not use Core's ordinary land-animal spawner.
    /// Regular RDF animals are integrated through optional wildAnimals XML patches.
    ///
    /// This class references RDF Creatures only by DefName strings, so RDF Biomes keeps no hard assembly
    /// dependency on the creature mod.
    /// </summary>
    public sealed class GenStep_RDFNativeCreatureSpecialSpawns : GenStep
    {
        public override int SeedPart => 70492113;

        private static readonly HashSet<string> LatexWaterTerrains = new HashSet<string>(StringComparer.Ordinal)
        {
            "RDF_BlackLatexShallow",
            "RDF_BlackLatexDeep",
            "RDF_BlackLatexMovingShallow",
            "RDF_BlackLatexMovingChestDeep",
            "RDF_PinkLatexShallow",
            "RDF_PinkLatexDeep",
            "RDF_PinkLatexMovingShallow",
            "RDF_PinkLatexMovingChestDeep",
            "RDF_LatexPollutedOceanShallow",
            "RDF_LatexPollutedOceanDeep"
        };

        public override void Generate(Map map, GenStepParams parms)
        {
            if (map == null || map.Biome == null)
                return;

            string biome = map.Biome.defName;
            if (biome != "RDF_RubberizedWastes" &&
                biome != "RDF_LatexMarsh" &&
                biome != "RDF_RubberCrystalFields")
                return;

            List<IntVec3> waterCells = CollectLatexWaterCells(map);

            if (biome == "RDF_RubberizedWastes")
            {
                TrySpawnAquaticGroup(map, waterCells, "RDF_Siren", 0.15f, 1, 2);
                TrySpawnAquaticGroup(map, waterCells, "RDF_Jellyray", 0.10f, 1, 3);
                TrySpawnRareLandGroup(map, "RDF_LatexMaw", 0.08f, 1, 1);
            }
            else if (biome == "RDF_LatexMarsh")
            {
                TrySpawnAquaticGroup(map, waterCells, "RDF_Siren", 0.55f, 1, 3);
                TrySpawnAquaticGroup(map, waterCells, "RDF_Jellyray", 0.70f, 2, 4);

                // Exceptionally wet marshes can support a second small Jellyray school.
                if (waterCells.Count >= 450)
                    TrySpawnAquaticGroup(map, waterCells, "RDF_Jellyray", 0.28f, 1, 3);

                TrySpawnRareLandGroup(map, "RDF_LatexMaw", 0.15f, 1, 2);
            }
            else
            {
                TrySpawnAquaticGroup(map, waterCells, "RDF_Siren", 0.22f, 1, 2);
                TrySpawnAquaticGroup(map, waterCells, "RDF_Jellyray", 0.28f, 1, 3);
                TrySpawnRareLandGroup(map, "RDF_LatexMaw", 0.10f, 1, 1);
            }
        }

        private static List<IntVec3> CollectLatexWaterCells(Map map)
        {
            List<IntVec3> result = new List<IntVec3>();

            for (int x = 2; x < map.Size.x - 2; x++)
            {
                for (int z = 2; z < map.Size.z - 2; z++)
                {
                    IntVec3 c = new IntVec3(x, 0, z);
                    TerrainDef terrain = c.GetTerrain(map);
                    if (terrain != null && LatexWaterTerrains.Contains(terrain.defName))
                        result.Add(c);
                }
            }

            return result;
        }

        private static void TrySpawnAquaticGroup(
            Map map,
            List<IntVec3> waterCells,
            string pawnKindDefName,
            float chance,
            int minGroup,
            int maxGroup)
        {
            if (waterCells == null || waterCells.Count < 12 || !Rand.Chance(chance))
                return;

            PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(pawnKindDefName);
            if (kind == null)
                return;

            IntVec3 center = waterCells[Rand.Range(0, waterCells.Count)];
            int count = Rand.RangeInclusive(minGroup, maxGroup);
            int spawned = 0;

            for (int i = 0; i < count; i++)
            {
                IntVec3 cell;
                if (!TryFindNearbyWaterCell(map, waterCells, center, 8, out cell))
                    break;

                Pawn pawn = PawnGenerator.GeneratePawn(kind, null);
                if (pawn == null)
                    continue;

                GenSpawn.Spawn(pawn, cell, map, WipeMode.VanishOrMoveAside);
                spawned++;
            }

            if (spawned > 0)
                Log.Message("[RDF Biomes] Spawned " + spawned + " " + pawnKindDefName + " in " + map.Biome.defName + ".");
        }

        private static bool TryFindNearbyWaterCell(
            Map map,
            List<IntVec3> allWater,
            IntVec3 center,
            int radius,
            out IntVec3 result)
        {
            int radiusSq = radius * radius;

            for (int attempt = 0; attempt < 160; attempt++)
            {
                IntVec3 c = allWater[Rand.Range(0, allWater.Count)];
                int dx = c.x - center.x;
                int dz = c.z - center.z;
                if (dx * dx + dz * dz > radiusSq)
                    continue;

                if (CellHasPawn(map, c))
                    continue;

                result = c;
                return true;
            }

            // If a chosen water body is tiny, allow any safe latex-water cell rather than failing the group.
            for (int attempt = 0; attempt < 80; attempt++)
            {
                IntVec3 c = allWater[Rand.Range(0, allWater.Count)];
                if (!CellHasPawn(map, c))
                {
                    result = c;
                    return true;
                }
            }

            result = IntVec3.Invalid;
            return false;
        }

        private static bool CellHasPawn(Map map, IntVec3 cell)
        {
            List<Thing> things = cell.GetThingList(map);
            for (int i = 0; i < things.Count; i++)
            {
                if (things[i] is Pawn)
                    return true;
            }
            return false;
        }

        private static void TrySpawnRareLandGroup(
            Map map,
            string pawnKindDefName,
            float chance,
            int minGroup,
            int maxGroup)
        {
            if (!Rand.Chance(chance))
                return;

            PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(pawnKindDefName);
            if (kind == null)
                return;

            List<IntVec3> candidates = new List<IntVec3>();
            for (int x = 6; x < map.Size.x - 6; x++)
            {
                for (int z = 6; z < map.Size.z - 6; z++)
                {
                    IntVec3 c = new IntVec3(x, 0, z);
                    TerrainDef terrain = c.GetTerrain(map);
                    if (terrain != null && LatexWaterTerrains.Contains(terrain.defName))
                        continue;
                    if (!c.Standable(map) || c.GetEdifice(map) != null)
                        continue;
                    if (CellHasPawn(map, c))
                        continue;
                    candidates.Add(c);
                }
            }

            if (candidates.Count == 0)
                return;

            IntVec3 center = candidates[Rand.Range(0, candidates.Count)];
            int count = Rand.RangeInclusive(minGroup, maxGroup);
            int spawned = 0;

            for (int i = 0; i < count; i++)
            {
                IntVec3 cell = center;
                for (int attempt = 0; attempt < 80; attempt++)
                {
                    IntVec3 c = candidates[Rand.Range(0, candidates.Count)];
                    int dx = c.x - center.x;
                    int dz = c.z - center.z;
                    if (dx * dx + dz * dz <= 64 && !CellHasPawn(map, c))
                    {
                        cell = c;
                        break;
                    }
                }

                Pawn pawn = PawnGenerator.GeneratePawn(kind, null);
                if (pawn == null)
                    continue;

                GenSpawn.Spawn(pawn, cell, map, WipeMode.VanishOrMoveAside);
                spawned++;
            }

            if (spawned > 0)
                Log.Message("[RDF Biomes] Spawned rare " + pawnKindDefName + " group (" + spawned + ") in " + map.Biome.defName + ".");
        }
    }
}
