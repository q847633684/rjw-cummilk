using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RDF.OdysseyEvents.Biomes
{
    /// <summary>
    /// Direct RimWorld 1.6 AmbrosiaSprout-style adaptation for RDF Rubberium roots.
    /// It runs only when the incident fires; there is no MapComponent, polling or tick loop.
    /// </summary>
    public sealed class IncidentWorker_RDFRubberiumRootBloom : IncidentWorker
    {
        private static readonly IntRange CountRange = new IntRange(6, 10);
        private const int MinRoomCells = 64;
        private const int SpawnRadius = 6;
        private ThingDef cachedRootDef;

        private ThingDef RootDef => cachedRootDef ??= DefDatabase<ThingDef>.GetNamedSilentFail("RDF_Plant_RubberiumRoot");

        protected override bool CanFireNowSub(IncidentParms parms)
        {
            if (!base.CanFireNowSub(parms))
            {
                return false;
            }

            if (!(parms.target is Map map) || RootDef == null || !IsPlanetMap(map))
            {
                return false;
            }

            if (!PlantUtility.GrowthSeasonNow(map, RootDef))
            {
                return false;
            }

            return TryFindRootCell(map, out _);
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            if (!(parms.target is Map map) || RootDef == null || !IsPlanetMap(map))
            {
                return false;
            }

            if (!TryFindRootCell(map, out IntVec3 root))
            {
                return false;
            }

            Thing firstSpawned = null;
            int wanted = CountRange.RandomInRange;

            for (int i = 0; i < wanted; i++)
            {
                if (!CellFinder.TryRandomClosewalkCellNear(root, map, SpawnRadius, out IntVec3 cell, c => CanSpawnAt(c, map)))
                {
                    break;
                }

                cell.GetPlant(map)?.Destroy();
                Thing spawned = GenSpawn.Spawn(RootDef, cell, map);
                firstSpawned ??= spawned;
            }

            if (firstSpawned == null)
            {
                return false;
            }

            SendStandardLetter(parms, firstSpawned);
            return true;
        }

        private bool TryFindRootCell(Map map, out IntVec3 cell)
        {
            return CellFinderLoose.TryFindRandomNotEdgeCellWith(
                10,
                c => CanSpawnAt(c, map) && c.GetRoom(map).CellCount >= MinRoomCells,
                map,
                out cell);
        }

        private bool CanSpawnAt(IntVec3 cell, Map map)
        {
            ThingDef rootDef = RootDef;
            if (rootDef?.plant == null)
            {
                return false;
            }

            if (!cell.Standable(map)
                || cell.Fogged(map)
                || map.fertilityGrid.FertilityAt(cell) < rootDef.plant.fertilityMin
                || !cell.GetRoom(map).PsychologicallyOutdoors
                || cell.GetEdifice(map) != null
                || !PlantUtility.GrowthSeasonNow(cell, map, rootDef))
            {
                return false;
            }

            Plant plant = cell.GetPlant(map);
            if (plant != null && plant.def.plant.growDays > 10f)
            {
                return false;
            }

            List<Thing> things = cell.GetThingList(map);
            for (int i = 0; i < things.Count; i++)
            {
                if (things[i].def == rootDef)
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsPlanetMap(Map map)
        {
            string biome = map.Biome?.defName;
            return biome != "Space" && biome != "Orbit";
        }
    }
}
