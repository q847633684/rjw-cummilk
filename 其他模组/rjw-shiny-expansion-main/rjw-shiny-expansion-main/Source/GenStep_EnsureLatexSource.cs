using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace ShinyExpansion
{
    /// <summary>
    /// During new colony map gen: if a starting colonist has Latex lover and the map
    /// has no latex source, place rubber trees (when the biome supports them),
    /// otherwise a small pre-damaged latex-stuffed ruin, otherwise a latex loot stack.
    /// </summary>
    public class GenStep_EnsureLatexSource : GenStep
    {
        private const int TreeCountMin = 2;
        private const int TreeCountMax = 4;
        private const int LootLatexCount = 45;

        public override int SeedPart => 874293341;

        public override void Generate(Map map, GenStepParams parms)
        {
            if (Find.GameInitData == null)
                return;

            if (!AnyStartingLatexLover())
                return;

            ThingDef latexDef = DefDatabase<ThingDef>.GetNamedSilentFail("Latex");
            ThingDef treeDef = DefDatabase<ThingDef>.GetNamedSilentFail("Latex_Plant_RubberTree");
            if (latexDef == null)
                return;

            if (MapHasLatexSource(map, latexDef, treeDef))
                return;

            if (treeDef != null && BiomeSupportsRubberTree(map, treeDef))
            {
                if (TryScatterRubberTrees(map, treeDef))
                    return;
            }

            if (TryPlaceLatexRuin(map, latexDef))
                return;

            TryPlaceLatexLoot(map, latexDef);
        }

        private static bool AnyStartingLatexLover()
        {
            var pawns = Find.GameInitData?.startingAndOptionalPawns;
            if (pawns == null)
                return false;
            for (int i = 0; i < pawns.Count; i++)
            {
                if (Need_LatexLover.HasLatexLoverQuirk(pawns[i]))
                    return true;
            }
            return false;
        }

        private static bool MapHasLatexSource(Map map, ThingDef latexDef, ThingDef treeDef)
        {
            if (treeDef != null && map.listerThings.ThingsOfDef(treeDef).Count > 0)
                return true;
            if (map.listerThings.ThingsOfDef(latexDef).Count > 0)
                return true;

            List<Thing> all = map.listerThings.AllThings;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].Stuff == latexDef)
                    return true;
            }
            return false;
        }

        private static bool BiomeSupportsRubberTree(Map map, ThingDef treeDef)
        {
            if (treeDef.plant?.wildBiomes == null || map.Biome == null)
                return false;
            for (int i = 0; i < treeDef.plant.wildBiomes.Count; i++)
            {
                PlantBiomeRecord rec = treeDef.plant.wildBiomes[i];
                if (rec != null && rec.biome == map.Biome)
                    return true;
            }
            return false;
        }

        private static bool TryScatterRubberTrees(Map map, ThingDef treeDef)
        {
            int want = Rand.RangeInclusive(TreeCountMin, TreeCountMax);
            int placed = 0;
            for (int attempt = 0; attempt < 80 && placed < want; attempt++)
            {
                if (!CellFinderLoose.TryGetRandomCellWith(
                        c => CanPlantRubberTreeAt(c, map, treeDef),
                        map,
                        1000,
                        out IntVec3 cell))
                    break;

                Plant plant = GenSpawn.Spawn(treeDef, cell, map) as Plant;
                if (plant == null)
                    continue;
                plant.Growth = Rand.Range(0.55f, 1f);
                placed++;
            }
            return placed > 0;
        }

        private static bool CanPlantRubberTreeAt(IntVec3 c, Map map, ThingDef treeDef)
        {
            if (!c.InBounds(map) || c.Fogged(map))
                return false;
            if (c.GetEdifice(map) != null)
                return false;
            return PlantUtility.CanEverPlantAt(treeDef, c, map);
        }

        private static bool TryPlaceLatexRuin(Map map, ThingDef latexDef)
        {
            ThingDef wallDef = ThingDefOf.Wall;
            if (wallDef == null || !wallDef.MadeFromStuff)
                return false;
            if (latexDef.stuffProps == null)
                return false;
            if (!GenStuff.AllowedStuffsFor(wallDef).Contains(latexDef))
                return false;

            ThingDef doorDef = ThingDefOf.Door;

            for (int attempt = 0; attempt < 40; attempt++)
            {
                if (!CellFinderLoose.TryGetRandomCellWith(
                        c => c.Standable(map) && c.GetEdifice(map) == null && !c.Fogged(map)
                             && c.DistanceToEdge(map) > 8,
                        map,
                        1000,
                        out IntVec3 origin))
                    return false;

                IntVec3[] wallOffsets =
                {
                    new IntVec3(0, 0, 0), new IntVec3(1, 0, 0), new IntVec3(2, 0, 0),
                    new IntVec3(0, 0, 1),                       new IntVec3(2, 0, 1),
                    new IntVec3(0, 0, 2), new IntVec3(1, 0, 2), new IntVec3(2, 0, 2),
                };
                IntVec3 doorOffset = new IntVec3(1, 0, 0);

                bool clear = true;
                foreach (IntVec3 off in wallOffsets)
                {
                    IntVec3 cell = origin + off;
                    if (!cell.InBounds(map) || cell.GetEdifice(map) != null || cell.Fogged(map))
                    {
                        clear = false;
                        break;
                    }
                }
                if (!clear)
                    continue;

                foreach (IntVec3 off in wallOffsets)
                {
                    IntVec3 cell = origin + off;
                    if (off == doorOffset && doorDef != null && doorDef.MadeFromStuff
                        && GenStuff.AllowedStuffsFor(doorDef).Contains(latexDef))
                        SpawnDamagedStuffBuilding(doorDef, latexDef, cell, map);
                    else
                        SpawnDamagedStuffBuilding(wallDef, latexDef, cell, map);
                }
                return true;
            }
            return false;
        }

        private static void SpawnDamagedStuffBuilding(ThingDef def, ThingDef stuff, IntVec3 cell, Map map)
        {
            Thing thing = ThingMaker.MakeThing(def, stuff);
            GenSpawn.Spawn(thing, cell, map, WipeMode.VanishOrMoveAside);
            int max = thing.MaxHitPoints;
            if (max > 1)
                thing.HitPoints = Rand.RangeInclusive(
                    System.Math.Max(1, max * 15 / 100),
                    System.Math.Max(1, max * 45 / 100));
        }

        private static void TryPlaceLatexLoot(Map map, ThingDef latexDef)
        {
            if (!CellFinderLoose.TryGetRandomCellWith(
                    c => c.Standable(map) && c.GetFirstItem(map) == null && !c.Fogged(map)
                         && c.DistanceToEdge(map) > 5,
                    map,
                    1000,
                    out IntVec3 cell))
                return;

            Thing stack = ThingMaker.MakeThing(latexDef);
            stack.stackCount = LootLatexCount;
            GenPlace.TryPlaceThing(stack, cell, map, ThingPlaceMode.Near);
        }
    }
}
