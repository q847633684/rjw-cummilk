using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RDF.OdysseyEvents.Biomes
{
    /// <summary>
    /// Space/asteroid-only one-shot incident. A small new asteroid fragment becomes
    /// physically attached to the existing asteroid mass. The floor/roof setup follows
    /// Odyssey's GenStep_Asteroid: Vacstone natural terrain plus RoofRockThin.
    /// No persistent component or ticking logic remains after execution.
    /// </summary>
    public sealed class IncidentWorker_RDFRubberiumFragmentCollision : IncidentWorker
    {
        private static readonly IntRange RadiusRange = new IntRange(5, 7);
        private static readonly IntRange VeinCountRange = new IntRange(2, 5);
        private static readonly IntRange VeinSizeRange = new IntRange(2, 4);

        private const int MinimumNewTerrainCells = 28;
        private const int MinimumNewRockCells = 16;
        private const int CandidateAttempts = 160;

        private ThingDef cachedVacstone;
        private ThingDef cachedBlackRock;
        private ThingDef cachedPinkRock;
        private ThingDef cachedBlackOre;
        private ThingDef cachedPinkOre;

        private ThingDef Vacstone => cachedVacstone ??= DefDatabase<ThingDef>.GetNamedSilentFail("Vacstone");
        private ThingDef BlackRock => cachedBlackRock ??= DefDatabase<ThingDef>.GetNamedSilentFail("RDF_RockBlackCrystallizedRubber");
        private ThingDef PinkRock => cachedPinkRock ??= DefDatabase<ThingDef>.GetNamedSilentFail("RDF_RockPinkCrystallizedRubber");
        private ThingDef BlackOre => cachedBlackOre ??= DefDatabase<ThingDef>.GetNamedSilentFail("RDF_MineableRubberium_Black");
        private ThingDef PinkOre => cachedPinkOre ??= DefDatabase<ThingDef>.GetNamedSilentFail("RDF_MineableRubberium_Pink");

        protected override bool CanFireNowSub(IncidentParms parms)
        {
            if (!(parms.target is Map map) || !DefsReady || !RDFAsteroidIncidentUtility.IsAsteroidMap(map))
            {
                return false;
            }

            return TryPlanFragment(map, out _);
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            if (!(parms.target is Map map) || !DefsReady || !RDFAsteroidIncidentUtility.IsAsteroidMap(map))
            {
                return false;
            }

            if (!TryPlanFragment(map, out FragmentPlan plan))
            {
                return false;
            }

            List<IntVec3> spawnedRdfRockCells = new List<IntVec3>();

            using (map.pathing.DisableIncrementalScope())
            {
                for (int i = 0; i < plan.terrainCells.Count; i++)
                {
                    IntVec3 cell = plan.terrainCells[i];
                    map.terrainGrid.SetTerrain(cell, Vacstone.building.naturalTerrain);
                    map.roofGrid.SetRoof(cell, RoofDefOf.RoofRockThin);
                }

                for (int i = 0; i < plan.rockCells.Count; i++)
                {
                    IntVec3 cell = plan.rockCells[i];
                    if (cell.GetEdifice(map) != null)
                    {
                        continue;
                    }

                    ThingDef rock = PickRockDef(plan.pinkDominant);
                    GenSpawn.Spawn(ThingMaker.MakeThing(rock), cell, map, WipeMode.Vanish);

                    if (rock == BlackRock || rock == PinkRock)
                    {
                        spawnedRdfRockCells.Add(cell);
                    }
                }

                EmbedRubberiumVeins(map, spawnedRdfRockCells, plan.pinkDominant);
            }

            SendStandardLetter(parms, new TargetInfo(plan.lookTarget, map));
            return true;
        }

        private ThingDef PickRockDef(bool pinkDominant)
        {
            float roll = Rand.Value;
            if (roll < 0.22f)
            {
                return Vacstone;
            }

            if (roll < 0.90f)
            {
                return pinkDominant ? PinkRock : BlackRock;
            }

            return pinkDominant ? BlackRock : PinkRock;
        }

        private void EmbedRubberiumVeins(Map map, List<IntVec3> rdfRockCells, bool pinkDominant)
        {
            if (rdfRockCells == null || rdfRockCells.Count == 0)
            {
                return;
            }

            HashSet<IntVec3> available = new HashSet<IntVec3>(rdfRockCells);
            int veins = VeinCountRange.RandomInRange;

            for (int v = 0; v < veins && available.Count > 0; v++)
            {
                IntVec3 seed = RandomCellFromSet(available);
                Thing seedRock = seed.GetEdifice(map);
                if (seedRock == null || (seedRock.def != BlackRock && seedRock.def != PinkRock))
                {
                    available.Remove(seed);
                    v--;
                    continue;
                }

                ThingDef host = seedRock.def;
                ThingDef ore = host == PinkRock ? PinkOre : BlackOre;
                List<IntVec3> vein = GrowSmallVein(map, seed, host, available, VeinSizeRange.RandomInRange);

                for (int i = 0; i < vein.Count; i++)
                {
                    IntVec3 cell = vein[i];
                    Thing oldRock = cell.GetEdifice(map);
                    if (oldRock == null || oldRock.def != host)
                    {
                        continue;
                    }

                    oldRock.Destroy(DestroyMode.Vanish);
                    GenSpawn.Spawn(ThingMaker.MakeThing(ore), cell, map, WipeMode.Vanish);
                    available.Remove(cell);
                }
            }
        }

        private List<IntVec3> GrowSmallVein(
            Map map,
            IntVec3 seed,
            ThingDef host,
            HashSet<IntVec3> available,
            int target)
        {
            List<IntVec3> result = new List<IntVec3>(target);
            List<IntVec3> frontier = new List<IntVec3> { seed };
            HashSet<IntVec3> visited = new HashSet<IntVec3>();

            while (frontier.Count > 0 && result.Count < target)
            {
                int index = Rand.Range(0, frontier.Count);
                IntVec3 cell = frontier[index];
                frontier.RemoveAt(index);

                if (!visited.Add(cell) || !available.Contains(cell))
                {
                    continue;
                }

                Thing rock = cell.GetEdifice(map);
                if (rock == null || rock.def != host)
                {
                    continue;
                }

                result.Add(cell);

                for (int i = 0; i < RDFAsteroidIncidentUtility.Cardinal.Length; i++)
                {
                    IntVec3 next = cell + RDFAsteroidIncidentUtility.Cardinal[i];
                    if (next.InBounds(map) && !visited.Contains(next) && available.Contains(next))
                    {
                        frontier.Add(next);
                    }
                }
            }

            return result;
        }

        private bool TryPlanFragment(Map map, out FragmentPlan plan)
        {
            plan = null;

            List<Thing> existingRocks = CollectExistingAsteroidRocks(map);
            if (existingRocks.Count == 0)
            {
                return false;
            }

            GetCentroid(existingRocks, out float centerX, out float centerZ);

            for (int attempt = 0; attempt < CandidateAttempts; attempt++)
            {
                Thing rimRock = existingRocks[Rand.Range(0, existingRocks.Count)];
                if (rimRock == null || !rimRock.Spawned)
                {
                    continue;
                }

                IntVec3 rim = rimRock.Position;
                IntVec3 direction = PickOutwardOpenDirection(map, rim, centerX, centerZ);
                if (!direction.IsValid)
                {
                    continue;
                }

                int radius = RadiusRange.RandomInRange;
                IntVec3 fragmentCenter = rim + direction * Math.Max(3, radius - 1);
                if (!fragmentCenter.InBounds(map)
                    || fragmentCenter.x < radius + 2
                    || fragmentCenter.z < radius + 2
                    || fragmentCenter.x >= map.Size.x - radius - 2
                    || fragmentCenter.z >= map.Size.z - radius - 2)
                {
                    continue;
                }

                BuildBlobCells(map, fragmentCenter, radius, out List<IntVec3> terrainCells, out List<IntVec3> rockCells);
                if (terrainCells.Count < MinimumNewTerrainCells || rockCells.Count < MinimumNewRockCells)
                {
                    continue;
                }

                if (!TouchesCell(terrainCells, rim))
                {
                    continue;
                }

                plan = new FragmentPlan
                {
                    terrainCells = terrainCells,
                    rockCells = rockCells,
                    lookTarget = fragmentCenter,
                    pinkDominant = Rand.Bool
                };
                return true;
            }

            return false;
        }

        private List<Thing> CollectExistingAsteroidRocks(Map map)
        {
            List<Thing> result = new List<Thing>();
            RDFAsteroidIncidentUtility.AddThingsOfDef(map, Vacstone, result);
            RDFAsteroidIncidentUtility.AddThingsOfDef(map, BlackRock, result);
            RDFAsteroidIncidentUtility.AddThingsOfDef(map, PinkRock, result);
            return result;
        }

        private static void GetCentroid(List<Thing> rocks, out float x, out float z)
        {
            long sumX = 0;
            long sumZ = 0;
            int count = 0;

            for (int i = 0; i < rocks.Count; i++)
            {
                Thing rock = rocks[i];
                if (rock == null || !rock.Spawned)
                {
                    continue;
                }

                sumX += rock.Position.x;
                sumZ += rock.Position.z;
                count++;
            }

            if (count == 0)
            {
                x = 0f;
                z = 0f;
                return;
            }

            x = (float)sumX / count;
            z = (float)sumZ / count;
        }

        private IntVec3 PickOutwardOpenDirection(Map map, IntVec3 rim, float centroidX, float centroidZ)
        {
            List<IntVec3> candidates = new List<IntVec3>(4);
            float rimDist = DistSq(rim, centroidX, centroidZ);

            for (int i = 0; i < RDFAsteroidIncidentUtility.Cardinal.Length; i++)
            {
                IntVec3 dir = RDFAsteroidIncidentUtility.Cardinal[i];
                IntVec3 adjacent = rim + dir;

                if (!adjacent.InBounds(map)
                    || DistSq(adjacent, centroidX, centroidZ) <= rimDist
                    || !IsPristineSpaceCell(adjacent, map)
                    || !HasOpenRay(rim, dir, map, 7))
                {
                    continue;
                }

                candidates.Add(dir);
            }

            return candidates.Count == 0 ? IntVec3.Invalid : candidates.RandomElement();
        }

        private static float DistSq(IntVec3 cell, float x, float z)
        {
            float dx = cell.x - x;
            float dz = cell.z - z;
            return dx * dx + dz * dz;
        }

        private bool HasOpenRay(IntVec3 start, IntVec3 direction, Map map, int length)
        {
            for (int i = 1; i <= length; i++)
            {
                IntVec3 cell = start + direction * i;
                if (!cell.InBounds(map) || !IsPristineSpaceCell(cell, map))
                {
                    return false;
                }
            }

            return true;
        }

        private void BuildBlobCells(
            Map map,
            IntVec3 center,
            int radius,
            out List<IntVec3> terrainCells,
            out List<IntVec3> rockCells)
        {
            terrainCells = new List<IntVec3>();
            rockCells = new List<IntVec3>();
            int radiusSq = radius * radius;
            int coreRadius = Math.Max(2, radius - 1);
            int coreRadiusSq = coreRadius * coreRadius;

            for (int dx = -radius; dx <= radius; dx++)
            {
                for (int dz = -radius; dz <= radius; dz++)
                {
                    int d2 = dx * dx + dz * dz;
                    if (d2 > radiusSq)
                    {
                        continue;
                    }

                    IntVec3 cell = new IntVec3(center.x + dx, 0, center.z + dz);
                    if (!cell.InBounds(map) || !IsPristineSpaceCell(cell, map))
                    {
                        continue;
                    }

                    // Irregular outer edge, while keeping the inner mass solid.
                    if (d2 > radiusSq * 0.72f && Rand.Value < 0.28f)
                    {
                        continue;
                    }

                    terrainCells.Add(cell);

                    if (d2 <= coreRadiusSq || Rand.Value < 0.42f)
                    {
                        rockCells.Add(cell);
                    }
                }
            }
        }

        private bool IsPristineSpaceCell(IntVec3 cell, Map map)
        {
            if (!cell.InBounds(map)
                || cell.GetTerrain(map) != TerrainDefOf.Space
                || map.roofGrid.Roofed(cell))
            {
                return false;
            }

            return cell.GetThingList(map).Count == 0;
        }

        private static bool TouchesCell(List<IntVec3> cells, IntVec3 target)
        {
            for (int i = 0; i < cells.Count; i++)
            {
                if (RDFAsteroidIncidentUtility.DistSq(cells[i], target) <= 1)
                {
                    return true;
                }
            }

            return false;
        }

        private static IntVec3 RandomCellFromSet(HashSet<IntVec3> cells)
        {
            int wanted = Rand.Range(0, cells.Count);
            int index = 0;
            foreach (IntVec3 cell in cells)
            {
                if (index++ == wanted)
                {
                    return cell;
                }
            }

            return IntVec3.Invalid;
        }

        private bool DefsReady => Vacstone?.building?.naturalTerrain != null
            && BlackRock != null
            && PinkRock != null
            && BlackOre != null
            && PinkOre != null;

        private sealed class FragmentPlan
        {
            public List<IntVec3> terrainCells;
            public List<IntVec3> rockCells;
            public IntVec3 lookTarget;
            public bool pinkDominant;
        }
    }
}
