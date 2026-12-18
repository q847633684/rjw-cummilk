using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RDF.Biomes
{
    /// <summary>
    /// Generates Rubberium only inside recognized natural host rock and chooses
    /// the ore ThingDef that visually matches that host.
    /// Runs after RocksFromGrid (200) and before Terrain (210).
    /// </summary>
    public sealed class GenStep_RDFRubberiumHostAware : GenStep
    {
        public IntRange veinsPerMap = new IntRange(16, 22);
        public IntRange veinSize = new IntRange(20, 40);
        public int edgeBuffer = 5;
        public int minVeinSpacing = 9;

        public override int SeedPart => 82934117;

        private enum HostKind
        {
            None,
            BlackRubber,
            PinkRubber,
            Granite,
            Limestone,
            Marble,
            Sandstone,
            Slate
        }

        private static readonly IntVec3[] CardinalDirections =
        {
            new IntVec3(1, 0, 0),
            new IntVec3(-1, 0, 0),
            new IntVec3(0, 0, 1),
            new IntVec3(0, 0, -1)
        };

        public override void Generate(Map map, GenStepParams parms)
        {
            if (map == null || map.Biome == null || !map.Biome.defName.StartsWith("RDF_", StringComparison.Ordinal))
            {
                return;
            }

            Dictionary<HostKind, ThingDef> oreByHost = ResolveOreDefs();
            if (oreByHost.Count == 0)
            {
                Log.Warning("[RDF Biomes] Host-aware Rubberium genstep found no Rubberium ore defs.");
                return;
            }

            List<IntVec3> eligible = CollectEligibleRockCells(map, oreByHost);
            if (eligible.Count == 0)
            {
                Log.Message("[RDF Biomes] Host-aware Rubberium found no eligible host rock on " + map.Biome.defName + ".");
                return;
            }

            int requestedVeins = veinsPerMap.RandomInRange;
            int generatedVeins = 0;
            int generatedCells = 0;
            List<IntVec3> generatedSeeds = new List<IntVec3>();

            for (int i = 0; i < requestedVeins; i++)
            {
                IntVec3 seed;
                HostKind host;
                if (!TryPickSeed(map, eligible, oreByHost, generatedSeeds, out seed, out host))
                {
                    break;
                }

                ThingDef oreDef;
                if (!oreByHost.TryGetValue(host, out oreDef) || oreDef == null)
                {
                    continue;
                }

                int targetSize = veinSize.RandomInRange;
                List<IntVec3> vein = GrowVein(map, seed, host, targetSize);
                if (vein.Count < veinSize.min)
                {
                    eligible.Remove(seed);
                    continue;
                }

                int replaced = 0;
                for (int c = 0; c < vein.Count; c++)
                {
                    IntVec3 cell = vein[c];
                    Thing oldRock = cell.GetEdifice(map);
                    if (oldRock == null || GetHostKind(oldRock.def) != host)
                    {
                        continue;
                    }

                    oldRock.Destroy(DestroyMode.Vanish);
                    Thing ore = ThingMaker.MakeThing(oreDef);
                    GenSpawn.Spawn(ore, cell, map, WipeMode.Vanish);
                    replaced++;
                }

                if (replaced > 0)
                {
                    generatedVeins++;
                    generatedCells += replaced;
                    generatedSeeds.Add(seed);
                }
            }

            Log.Message("[RDF Biomes] Host-aware Rubberium generated " + generatedVeins +
                        " vein(s), " + generatedCells + " ore cell(s) on " + map.Biome.defName + ".");
        }

        private List<IntVec3> CollectEligibleRockCells(Map map, Dictionary<HostKind, ThingDef> oreByHost)
        {
            List<IntVec3> result = new List<IntVec3>();
            int minX = Math.Max(0, edgeBuffer);
            int minZ = Math.Max(0, edgeBuffer);
            int maxX = Math.Max(minX, map.Size.x - edgeBuffer);
            int maxZ = Math.Max(minZ, map.Size.z - edgeBuffer);

            for (int x = minX; x < maxX; x++)
            {
                for (int z = minZ; z < maxZ; z++)
                {
                    IntVec3 cell = new IntVec3(x, 0, z);
                    Thing rock = cell.GetEdifice(map);
                    if (rock == null || rock.def == null || rock.def.building == null || !rock.def.building.isNaturalRock)
                    {
                        continue;
                    }

                    HostKind host = GetHostKind(rock.def);
                    if (host != HostKind.None && oreByHost.ContainsKey(host))
                    {
                        result.Add(cell);
                    }
                }
            }

            return result;
        }

        private bool TryPickSeed(Map map, List<IntVec3> eligible, Dictionary<HostKind, ThingDef> oreByHost,
                                 List<IntVec3> generatedSeeds, out IntVec3 seed, out HostKind host)
        {
            // The list can contain cells consumed by an earlier vein. Retry a bounded number of times.
            for (int attempt = 0; attempt < 320 && eligible.Count > 0; attempt++)
            {
                int index = Rand.Range(0, eligible.Count);
                IntVec3 candidate = eligible[index];
                Thing rock = candidate.GetEdifice(map);
                if (rock == null)
                {
                    eligible.RemoveAt(index);
                    continue;
                }

                HostKind candidateHost = GetHostKind(rock.def);
                if (candidateHost == HostKind.None || !oreByHost.ContainsKey(candidateHost))
                {
                    eligible.RemoveAt(index);
                    continue;
                }

                bool tooClose = false;
                int minSpacingSquared = minVeinSpacing * minVeinSpacing;
                for (int i = 0; i < generatedSeeds.Count; i++)
                {
                    IntVec3 other = generatedSeeds[i];
                    int dx = candidate.x - other.x;
                    int dz = candidate.z - other.z;
                    if (dx * dx + dz * dz < minSpacingSquared)
                    {
                        tooClose = true;
                        break;
                    }
                }

                if (tooClose)
                {
                    eligible.RemoveAt(index);
                    continue;
                }

                seed = candidate;
                host = candidateHost;
                return true;
            }

            seed = IntVec3.Invalid;
            host = HostKind.None;
            return false;
        }

        private List<IntVec3> GrowVein(Map map, IntVec3 seed, HostKind host, int targetSize)
        {
            List<IntVec3> result = new List<IntVec3>(targetSize);
            List<IntVec3> frontier = new List<IntVec3> { seed };
            HashSet<IntVec3> visited = new HashSet<IntVec3>();

            while (frontier.Count > 0 && result.Count < targetSize)
            {
                int index = Rand.Range(0, frontier.Count);
                IntVec3 cell = frontier[index];
                frontier.RemoveAt(index);

                if (!visited.Add(cell) || !cell.InBounds(map))
                {
                    continue;
                }

                Thing rock = cell.GetEdifice(map);
                if (rock == null || GetHostKind(rock.def) != host)
                {
                    continue;
                }

                result.Add(cell);

                for (int i = 0; i < CardinalDirections.Length; i++)
                {
                    IntVec3 next = cell + CardinalDirections[i];
                    if (next.InBounds(map) && !visited.Contains(next))
                    {
                        frontier.Add(next);
                    }
                }
            }

            return result;
        }

        private static Dictionary<HostKind, ThingDef> ResolveOreDefs()
        {
            Dictionary<HostKind, ThingDef> result = new Dictionary<HostKind, ThingDef>();
            AddIfFound(result, HostKind.BlackRubber, "RDF_MineableRubberium_Black");
            AddIfFound(result, HostKind.PinkRubber, "RDF_MineableRubberium_Pink");
            AddIfFound(result, HostKind.Granite, "RDF_MineableRubberium_Granite");
            AddIfFound(result, HostKind.Limestone, "RDF_MineableRubberium_Limestone");
            AddIfFound(result, HostKind.Marble, "RDF_MineableRubberium_Marble");
            AddIfFound(result, HostKind.Sandstone, "RDF_MineableRubberium_Sandstone");
            AddIfFound(result, HostKind.Slate, "RDF_MineableRubberium_Slate");
            return result;
        }

        private static void AddIfFound(Dictionary<HostKind, ThingDef> dict, HostKind host, string defName)
        {
            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            if (def != null)
            {
                dict[host] = def;
            }
        }

        private static HostKind GetHostKind(ThingDef def)
        {
            if (def == null || string.IsNullOrEmpty(def.defName))
            {
                return HostKind.None;
            }

            string name = def.defName;

            if (name == "RDF_RockBlackCrystallizedRubber" || name.StartsWith("RDF_BlackRockWeight", StringComparison.Ordinal))
                return HostKind.BlackRubber;
            if (name == "RDF_RockPinkCrystallizedRubber" || name.StartsWith("RDF_PinkRockWeight", StringComparison.Ordinal))
                return HostKind.PinkRubber;

            if (name == "Granite") return HostKind.Granite;
            if (name == "Limestone") return HostKind.Limestone;
            if (name == "Marble") return HostKind.Marble;
            if (name == "Sandstone") return HostKind.Sandstone;
            if (name == "Slate") return HostKind.Slate;

            return HostKind.None;
        }
    }
}
