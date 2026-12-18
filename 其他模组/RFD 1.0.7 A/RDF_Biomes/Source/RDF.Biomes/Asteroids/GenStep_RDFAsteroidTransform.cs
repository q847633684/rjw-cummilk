using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RDF.Biomes.Asteroids
{
    /// <summary>
    /// Runs immediately after Odyssey's native GenStep_Asteroid (order 200).
    /// It deliberately transforms only Vacstone natural rock cells and never
    /// replaces Odyssey's ordinary resource mineables, preserving vanilla asteroid loot.
    /// </summary>
    public sealed class GenStep_RDFAsteroidTransform : GenStep
    {
        public bool latexCore;
        public float pinkThreshold = 1.10f;

        public IntRange vacstonePatches = new IntRange(3, 5);
        public IntRange vacstonePatchRadius = new IntRange(5, 9);

        public IntRange rubberiumVeins = new IntRange(26, 36);
        public IntRange rubberiumVeinSize = new IntRange(16, 32);

        // Rubberium Asteroid: small solidified/hardened latex chambers.
        public IntRange latexPockets = new IntRange(3, 6);
        public IntRange latexPocketRadius = new IntRange(2, 4);

        // Latex Core Asteroid: true internal liquid latex caverns.
        public IntRange cavernCount = new IntRange(4, 7);
        public IntRange cavernRadius = new IntRange(5, 10);
        public float cavernRimOreChance = 0.20f;

        public override int SeedPart => latexCore ? 95813161 : 95813117;

        private static readonly IntVec3[] Cardinal =
        {
            new IntVec3(1, 0, 0),
            new IntVec3(-1, 0, 0),
            new IntVec3(0, 0, 1),
            new IntVec3(0, 0, -1)
        };

        public override void Generate(Map map, GenStepParams parms)
        {
            if (map == null)
            {
                return;
            }

            ThingDef vacstone = DefDatabase<ThingDef>.GetNamedSilentFail("Vacstone");
            ThingDef blackRock = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_RockBlackCrystallizedRubber");
            ThingDef pinkRock = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_RockPinkCrystallizedRubber");

            if (vacstone == null || blackRock == null || pinkRock == null)
            {
                Log.Warning("[RDF Biomes] RDF asteroid transform could not resolve Vacstone/RDF rock defs.");
                return;
            }

            List<IntVec3> originalVacstone = CollectCellsWithEdifice(map, vacstone);
            if (originalVacstone.Count == 0)
            {
                Log.Warning("[RDF Biomes] RDF asteroid transform found no Odyssey Vacstone cells.");
                return;
            }

            // Keep a few contiguous native Vacstone islands so ordinary asteroid geology
            // remains visible, while the great majority becomes RDF crystallized rubber.
            List<IntVec3> nativePatchSeeds = PickSpacedSeeds(
                originalVacstone,
                vacstonePatches.RandomInRange,
                18);

            int transformedBlack = 0;
            int transformedPink = 0;
            int retainedVacstone = 0;

            for (int i = 0; i < originalVacstone.Count; i++)
            {
                IntVec3 cell = originalVacstone[i];
                Thing oldRock = cell.GetEdifice(map);
                if (oldRock == null || oldRock.def != vacstone)
                {
                    continue;
                }

                if (InsideAnyNativePatch(cell, nativePatchSeeds))
                {
                    retainedVacstone++;
                    continue;
                }

                ThingDef replacement = IsPinkRegion(cell, map) ? pinkRock : blackRock;
                oldRock.Destroy(DestroyMode.Vanish);
                GenSpawn.Spawn(ThingMaker.MakeThing(replacement), cell, map, WipeMode.Vanish);

                if (replacement == pinkRock)
                    transformedPink++;
                else
                    transformedBlack++;
            }

            List<CavernRecord> caverns = new List<CavernRecord>();

            if (latexCore)
            {
                caverns = CarveLiquidLatexCaverns(map);
            }
            else
            {
                CarveHardenedLatexPockets(map);
            }

            int rubberiumCells = GenerateRubberiumVeins(map);

            if (latexCore && caverns.Count > 0 && cavernRimOreChance > 0f)
            {
                rubberiumCells += EnrichCavernRims(map, caverns);
            }

            Log.Message(
                "[RDF Biomes] " + (latexCore ? "Latex Core" : "Rubberium") +
                " asteroid generated: black rock=" + transformedBlack +
                ", pink rock=" + transformedPink +
                ", native vacstone retained=" + retainedVacstone +
                ", Rubberium ore cells=" + rubberiumCells +
                (latexCore ? ", liquid caverns=" + caverns.Count : "") + ".");
        }

        private List<IntVec3> CollectCellsWithEdifice(Map map, ThingDef def)
        {
            List<IntVec3> cells = new List<IntVec3>();

            for (int x = 0; x < map.Size.x; x++)
            {
                for (int z = 0; z < map.Size.z; z++)
                {
                    IntVec3 c = new IntVec3(x, 0, z);
                    Thing e = c.GetEdifice(map);
                    if (e != null && e.def == def)
                    {
                        cells.Add(c);
                    }
                }
            }

            return cells;
        }

        private List<IntVec3> CollectRDFRockCells(Map map)
        {
            List<IntVec3> cells = new List<IntVec3>();

            for (int x = 3; x < map.Size.x - 3; x++)
            {
                for (int z = 3; z < map.Size.z - 3; z++)
                {
                    IntVec3 c = new IntVec3(x, 0, z);
                    Thing e = c.GetEdifice(map);
                    if (IsRDFRock(e))
                    {
                        cells.Add(c);
                    }
                }
            }

            return cells;
        }

        private List<IntVec3> PickSpacedSeeds(List<IntVec3> source, int count, int minSpacing)
        {
            List<IntVec3> result = new List<IntVec3>();
            if (source == null || source.Count == 0 || count <= 0)
            {
                return result;
            }

            int spacingSq = minSpacing * minSpacing;
            int attempts = Math.Max(200, count * 100);

            for (int a = 0; a < attempts && result.Count < count; a++)
            {
                IntVec3 candidate = source[Rand.Range(0, source.Count)];
                bool valid = true;

                for (int i = 0; i < result.Count; i++)
                {
                    if (DistSq(candidate, result[i]) < spacingSq)
                    {
                        valid = false;
                        break;
                    }
                }

                if (valid)
                {
                    result.Add(candidate);
                }
            }

            return result;
        }

        private bool InsideAnyNativePatch(IntVec3 cell, List<IntVec3> seeds)
        {
            for (int i = 0; i < seeds.Count; i++)
            {
                // Give each retained patch a deterministic radius derived from its seed.
                int range = Math.Max(1, vacstonePatchRadius.max - vacstonePatchRadius.min + 1);
                int radius = vacstonePatchRadius.min +
                    Math.Abs((seeds[i].x * 31 + seeds[i].z * 17) % range);

                if (DistSq(cell, seeds[i]) <= radius * radius)
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsPinkRegion(IntVec3 cell, Map map)
        {
            // Smooth, low-frequency deterministic field -> broad contiguous geology,
            // not a checkerboard/random single-cell recolor.
            double seed = map.Tile * 0.0137 + (latexCore ? 2.4 : 0.9);
            double wave =
                Math.Sin((cell.x + seed * 11.0) * 0.075) +
                Math.Cos((cell.z - seed * 7.0) * 0.082) +
                0.55 * Math.Sin((cell.x + cell.z + seed * 19.0) * 0.041);

            return wave > pinkThreshold;
        }

        private void CarveHardenedLatexPockets(Map map)
        {
            List<IntVec3> rockCells = CollectRDFRockCells(map);
            List<IntVec3> centers = PickInteriorCenters(
                map,
                rockCells,
                latexPockets.RandomInRange,
                Math.Max(4, latexPocketRadius.max + 2),
                14);

            TerrainDef black = DefDatabase<TerrainDef>.GetNamedSilentFail("RDF_HardenedBlackLatex");
            TerrainDef pink = DefDatabase<TerrainDef>.GetNamedSilentFail("RDF_HardenedPinkLatex");
            if (black == null || pink == null)
            {
                return;
            }

            for (int i = 0; i < centers.Count; i++)
            {
                int radius = latexPocketRadius.RandomInRange;
                TerrainDef terrain = Rand.Bool ? black : pink;
                CarveSolidPocket(map, centers[i], radius, terrain);
            }
        }

        private List<CavernRecord> CarveLiquidLatexCaverns(Map map)
        {
            List<CavernRecord> result = new List<CavernRecord>();
            List<IntVec3> rockCells = CollectRDFRockCells(map);
            List<IntVec3> centers = PickInteriorCenters(
                map,
                rockCells,
                cavernCount.RandomInRange,
                Math.Max(7, cavernRadius.max + 2),
                20);

            TerrainDef blackShallow = DefDatabase<TerrainDef>.GetNamedSilentFail("RDF_BlackLatexShallow");
            TerrainDef blackDeep = DefDatabase<TerrainDef>.GetNamedSilentFail("RDF_BlackLatexDeep");
            TerrainDef pinkShallow = DefDatabase<TerrainDef>.GetNamedSilentFail("RDF_PinkLatexShallow");
            TerrainDef pinkDeep = DefDatabase<TerrainDef>.GetNamedSilentFail("RDF_PinkLatexDeep");

            if (blackShallow == null || blackDeep == null || pinkShallow == null || pinkDeep == null)
            {
                return result;
            }

            for (int i = 0; i < centers.Count; i++)
            {
                int radius = cavernRadius.RandomInRange;
                bool pink = Rand.Value < 0.65f;

                TerrainDef shallow = pink ? pinkShallow : blackShallow;
                TerrainDef deep = pink ? pinkDeep : blackDeep;

                int carved = CarveLiquidCavern(map, centers[i], radius, shallow, deep);
                if (carved > 0)
                {
                    result.Add(new CavernRecord(centers[i], radius));
                }
            }

            return result;
        }

        private List<IntVec3> PickInteriorCenters(
            Map map,
            List<IntVec3> source,
            int wanted,
            int densityRadius,
            int minSpacing)
        {
            List<IntVec3> result = new List<IntVec3>();
            if (source == null || source.Count == 0 || wanted <= 0)
            {
                return result;
            }

            int minSpacingSq = minSpacing * minSpacing;
            int attempts = Math.Max(400, wanted * 220);

            for (int a = 0; a < attempts && result.Count < wanted; a++)
            {
                IntVec3 c = source[Rand.Range(0, source.Count)];

                if (c.x < densityRadius + 3 || c.z < densityRadius + 3 ||
                    c.x >= map.Size.x - densityRadius - 3 ||
                    c.z >= map.Size.z - densityRadius - 3)
                {
                    continue;
                }

                bool spaced = true;
                for (int i = 0; i < result.Count; i++)
                {
                    if (DistSq(c, result[i]) < minSpacingSq)
                    {
                        spaced = false;
                        break;
                    }
                }

                if (!spaced)
                {
                    continue;
                }

                // Require a genuinely internal part of an asteroid mass, not its exposed rim.
                int samples = 0;
                int rockSamples = 0;
                int step = Math.Max(2, densityRadius / 4);

                for (int dx = -densityRadius; dx <= densityRadius; dx += step)
                {
                    for (int dz = -densityRadius; dz <= densityRadius; dz += step)
                    {
                        if (dx * dx + dz * dz > densityRadius * densityRadius)
                            continue;

                        IntVec3 s = new IntVec3(c.x + dx, 0, c.z + dz);
                        if (!s.InBounds(map))
                            continue;

                        samples++;
                        if (IsCarvableRock(s.GetEdifice(map)))
                            rockSamples++;
                    }
                }

                if (samples > 0 && (float)rockSamples / samples >= 0.72f)
                {
                    result.Add(c);
                }
            }

            return result;
        }

        private void CarveSolidPocket(Map map, IntVec3 center, int radius, TerrainDef terrain)
        {
            int radiusSq = radius * radius;

            for (int dx = -radius; dx <= radius; dx++)
            {
                for (int dz = -radius; dz <= radius; dz++)
                {
                    int d2 = dx * dx + dz * dz;
                    if (d2 > radiusSq)
                        continue;

                    IntVec3 c = new IntVec3(center.x + dx, 0, center.z + dz);
                    if (!c.InBounds(map))
                        continue;

                    Thing e = c.GetEdifice(map);
                    if (!IsCarvableRock(e))
                        continue;

                    // Slightly irregular edge.
                    if (d2 > radiusSq * 0.70f && Rand.Value < 0.30f)
                        continue;

                    e.Destroy(DestroyMode.Vanish);
                    map.terrainGrid.SetTerrain(c, terrain);
                }
            }
        }

        private int CarveLiquidCavern(
            Map map,
            IntVec3 center,
            int radius,
            TerrainDef shallow,
            TerrainDef deep)
        {
            int carved = 0;
            int radiusSq = radius * radius;
            float deepRadius = radius * 0.56f;
            float deepRadiusSq = deepRadius * deepRadius;

            for (int dx = -radius; dx <= radius; dx++)
            {
                for (int dz = -radius; dz <= radius; dz++)
                {
                    int d2 = dx * dx + dz * dz;
                    if (d2 > radiusSq)
                        continue;

                    IntVec3 c = new IntVec3(center.x + dx, 0, center.z + dz);
                    if (!c.InBounds(map))
                        continue;

                    Thing e = c.GetEdifice(map);
                    if (!IsCarvableRock(e))
                        continue;

                    // Keep cave borders organic.
                    if (d2 > radiusSq * 0.72f && Rand.Value < 0.24f)
                        continue;

                    e.Destroy(DestroyMode.Vanish);
                    map.terrainGrid.SetTerrain(c, d2 <= deepRadiusSq ? deep : shallow);
                    carved++;
                }
            }

            return carved;
        }

        private int GenerateRubberiumVeins(Map map)
        {
            ThingDef blackOre = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_MineableRubberium_Black");
            ThingDef pinkOre = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_MineableRubberium_Pink");
            if (blackOre == null || pinkOre == null)
            {
                return 0;
            }

            List<IntVec3> candidates = CollectRDFRockCells(map);
            List<IntVec3> usedSeeds = new List<IntVec3>();
            int generated = 0;
            int wanted = rubberiumVeins.RandomInRange;
            int minimumSpacing = latexCore ? 8 : 7;
            int spacingSq = minimumSpacing * minimumSpacing;

            for (int v = 0; v < wanted && candidates.Count > 0; v++)
            {
                IntVec3 seed = IntVec3.Invalid;
                Thing seedRock = null;

                for (int attempt = 0; attempt < 220; attempt++)
                {
                    IntVec3 c = candidates[Rand.Range(0, candidates.Count)];
                    Thing e = c.GetEdifice(map);

                    if (!IsRDFRock(e))
                        continue;

                    bool tooClose = false;
                    for (int i = 0; i < usedSeeds.Count; i++)
                    {
                        if (DistSq(c, usedSeeds[i]) < spacingSq)
                        {
                            tooClose = true;
                            break;
                        }
                    }

                    if (!tooClose)
                    {
                        seed = c;
                        seedRock = e;
                        break;
                    }
                }

                if (!seed.IsValid || seedRock == null)
                    continue;

                string host = seedRock.def.defName;
                ThingDef ore = host == "RDF_RockPinkCrystallizedRubber" ? pinkOre : blackOre;

                List<IntVec3> vein = GrowHostVein(map, seed, host, rubberiumVeinSize.RandomInRange);
                if (vein.Count < Math.Max(6, rubberiumVeinSize.min / 2))
                    continue;

                int placed = 0;
                for (int i = 0; i < vein.Count; i++)
                {
                    IntVec3 c = vein[i];
                    Thing e = c.GetEdifice(map);
                    if (e == null || e.def.defName != host)
                        continue;

                    e.Destroy(DestroyMode.Vanish);
                    GenSpawn.Spawn(ThingMaker.MakeThing(ore), c, map, WipeMode.Vanish);
                    placed++;
                }

                if (placed > 0)
                {
                    generated += placed;
                    usedSeeds.Add(seed);
                }
            }

            return generated;
        }

        private List<IntVec3> GrowHostVein(Map map, IntVec3 seed, string hostDefName, int target)
        {
            List<IntVec3> result = new List<IntVec3>(target);
            List<IntVec3> frontier = new List<IntVec3> { seed };
            HashSet<IntVec3> visited = new HashSet<IntVec3>();

            while (frontier.Count > 0 && result.Count < target)
            {
                int idx = Rand.Range(0, frontier.Count);
                IntVec3 c = frontier[idx];
                frontier.RemoveAt(idx);

                if (!c.InBounds(map) || !visited.Add(c))
                    continue;

                Thing e = c.GetEdifice(map);
                if (e == null || e.def == null || e.def.defName != hostDefName)
                    continue;

                result.Add(c);

                for (int i = 0; i < Cardinal.Length; i++)
                {
                    IntVec3 n = c + Cardinal[i];
                    if (n.InBounds(map) && !visited.Contains(n))
                        frontier.Add(n);
                }
            }

            return result;
        }

        private int EnrichCavernRims(Map map, List<CavernRecord> caverns)
        {
            ThingDef blackOre = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_MineableRubberium_Black");
            ThingDef pinkOre = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_MineableRubberium_Pink");
            if (blackOre == null || pinkOre == null)
                return 0;

            int generated = 0;

            for (int i = 0; i < caverns.Count; i++)
            {
                CavernRecord cave = caverns[i];
                int inner = cave.radius + 1;
                int outer = cave.radius + 4;
                int innerSq = inner * inner;
                int outerSq = outer * outer;

                for (int dx = -outer; dx <= outer; dx++)
                {
                    for (int dz = -outer; dz <= outer; dz++)
                    {
                        int d2 = dx * dx + dz * dz;
                        if (d2 < innerSq || d2 > outerSq || Rand.Value > cavernRimOreChance)
                            continue;

                        IntVec3 c = new IntVec3(cave.center.x + dx, 0, cave.center.z + dz);
                        if (!c.InBounds(map))
                            continue;

                        Thing e = c.GetEdifice(map);
                        if (!IsRDFRock(e))
                            continue;

                        ThingDef ore = e.def.defName == "RDF_RockPinkCrystallizedRubber"
                            ? pinkOre
                            : blackOre;

                        e.Destroy(DestroyMode.Vanish);
                        GenSpawn.Spawn(ThingMaker.MakeThing(ore), c, map, WipeMode.Vanish);
                        generated++;
                    }
                }
            }

            return generated;
        }

        private static bool IsRDFRock(Thing thing)
        {
            if (thing == null || thing.def == null)
                return false;

            string name = thing.def.defName;
            return name == "RDF_RockBlackCrystallizedRubber"
                || name == "RDF_RockPinkCrystallizedRubber";
        }

        private static bool IsCarvableRock(Thing thing)
        {
            if (thing == null || thing.def == null)
                return false;

            string name = thing.def.defName;
            return name == "Vacstone"
                || name == "RDF_RockBlackCrystallizedRubber"
                || name == "RDF_RockPinkCrystallizedRubber";
        }

        private static int DistSq(IntVec3 a, IntVec3 b)
        {
            int dx = a.x - b.x;
            int dz = a.z - b.z;
            return dx * dx + dz * dz;
        }

        private readonly struct CavernRecord
        {
            public readonly IntVec3 center;
            public readonly int radius;

            public CavernRecord(IntVec3 center, int radius)
            {
                this.center = center;
                this.radius = radius;
            }
        }
    }
}
