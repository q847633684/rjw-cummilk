using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RDF.OdysseyEvents.Biomes
{
    /// <summary>
    /// Space/asteroid-only one-shot geology transformation. A bounded contiguous patch
    /// of existing Vacstone becomes RDF crystallized rubber and receives a few small
    /// Rubberium veins. No persistent spread system, ticking component or map scanner.
    /// </summary>
    public sealed class IncidentWorker_RDFRubberiumLatticeGrowth : IncidentWorker
    {
        private static readonly IntRange PatchSizeRange = new IntRange(36, 64);
        private static readonly IntRange VeinCountRange = new IntRange(2, 4);
        private static readonly IntRange VeinSizeRange = new IntRange(2, 4);
        private const int MinimumPatchSize = 28;
        private const int SeedAttempts = 80;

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

            return TryFindPatch(map, out _);
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            if (!(parms.target is Map map) || !DefsReady || !RDFAsteroidIncidentUtility.IsAsteroidMap(map))
            {
                return false;
            }

            if (!TryFindPatch(map, out List<IntVec3> patch) || patch.Count < MinimumPatchSize)
            {
                return false;
            }

            bool pink = Rand.Bool;
            ThingDef replacementRock = pink ? PinkRock : BlackRock;
            ThingDef replacementOre = pink ? PinkOre : BlackOre;
            HashSet<IntVec3> transformed = new HashSet<IntVec3>();

            using (map.pathing.DisableIncrementalScope())
            {
                for (int i = 0; i < patch.Count; i++)
                {
                    IntVec3 cell = patch[i];
                    Thing oldRock = cell.GetEdifice(map);
                    if (oldRock == null || oldRock.def != Vacstone)
                    {
                        continue;
                    }

                    oldRock.Destroy(DestroyMode.Vanish);
                    GenSpawn.Spawn(ThingMaker.MakeThing(replacementRock), cell, map, WipeMode.Vanish);
                    transformed.Add(cell);
                }

                EmbedVeins(map, transformed, replacementRock, replacementOre);
            }

            if (transformed.Count == 0)
            {
                return false;
            }

            IntVec3 lookTarget = patch[patch.Count / 2];
            SendStandardLetter(parms, new TargetInfo(lookTarget, map));
            return true;
        }

        private bool TryFindPatch(Map map, out List<IntVec3> patch)
        {
            patch = null;
            List<Thing> vacstoneThings = map.listerThings.ThingsOfDef(Vacstone);
            if (vacstoneThings == null || vacstoneThings.Count < MinimumPatchSize)
            {
                return false;
            }

            int wanted = PatchSizeRange.RandomInRange;

            for (int attempt = 0; attempt < SeedAttempts; attempt++)
            {
                Thing seedThing = vacstoneThings[Rand.Range(0, vacstoneThings.Count)];
                if (seedThing == null || !seedThing.Spawned || seedThing.def != Vacstone)
                {
                    continue;
                }

                List<IntVec3> candidate = GrowVacstonePatch(map, seedThing.Position, wanted);
                if (candidate.Count >= MinimumPatchSize)
                {
                    patch = candidate;
                    return true;
                }
            }

            return false;
        }

        private List<IntVec3> GrowVacstonePatch(Map map, IntVec3 seed, int target)
        {
            List<IntVec3> result = new List<IntVec3>(target);
            List<IntVec3> frontier = new List<IntVec3> { seed };
            HashSet<IntVec3> visited = new HashSet<IntVec3>();

            while (frontier.Count > 0 && result.Count < target)
            {
                int index = Rand.Range(0, frontier.Count);
                IntVec3 cell = frontier[index];
                frontier.RemoveAt(index);

                if (!cell.InBounds(map) || !visited.Add(cell))
                {
                    continue;
                }

                Thing rock = cell.GetEdifice(map);
                if (rock == null || rock.def != Vacstone)
                {
                    continue;
                }

                result.Add(cell);

                for (int i = 0; i < RDFAsteroidIncidentUtility.Cardinal.Length; i++)
                {
                    IntVec3 next = cell + RDFAsteroidIncidentUtility.Cardinal[i];
                    if (next.InBounds(map) && !visited.Contains(next))
                    {
                        frontier.Add(next);
                    }
                }
            }

            return result;
        }

        private void EmbedVeins(Map map, HashSet<IntVec3> transformed, ThingDef host, ThingDef ore)
        {
            if (transformed.Count == 0)
            {
                return;
            }

            HashSet<IntVec3> available = new HashSet<IntVec3>(transformed);
            int veinCount = VeinCountRange.RandomInRange;

            for (int v = 0; v < veinCount && available.Count > 0; v++)
            {
                IntVec3 seed = RandomCellFromSet(available);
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

        private bool DefsReady => Vacstone != null
            && BlackRock != null
            && PinkRock != null
            && BlackOre != null
            && PinkOre != null;
    }
}
