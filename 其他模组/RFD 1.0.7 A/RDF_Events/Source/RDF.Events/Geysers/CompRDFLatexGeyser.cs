using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RDF.Events.Geysers
{
    public class CompProperties_RDFLatexGeyser : CompProperties
    {
        public string terrainDefName;
        public float sprayRadius = 4.2f;
        public int minCellsPerPulse = 5;
        public int maxCellsPerPulse = 9;
        public int minPulseIntervalTicks = 600;
        public int maxPulseIntervalTicks = 900;
        public int minLifetimeTicks = 12500;
        public int maxLifetimeTicks = 20000;

        public CompProperties_RDFLatexGeyser()
        {
            compClass = typeof(CompRDFLatexGeyser);
        }
    }

    /// <summary>
    /// Temporary local vent based on the persistent-emitter pattern used by Odyssey's
    /// Ancient Smoke Vent. The comp owns only the timed local terrain hazard.
    /// RDF Biomes remains responsible for environmental coating from the shallow
    /// pink/black latex terrain.
    /// </summary>
    public class CompRDFLatexGeyser : ThingComp
    {
        private const int TicksPerHour = 2500;

        private int ticksRemaining;
        private int ticksUntilPulse;
        private Dictionary<IntVec3, TerrainDef> changedTerrain = new Dictionary<IntVec3, TerrainDef>();

        private CompProperties_RDFLatexGeyser Props
        {
            get { return (CompProperties_RDFLatexGeyser)props; }
        }

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);

            if (!respawningAfterLoad)
            {
                ticksRemaining = Rand.RangeInclusive(Props.minLifetimeTicks, Props.maxLifetimeTicks);
                ticksUntilPulse = Rand.RangeInclusive(90, 240);
            }
        }

        public override void CompTick()
        {
            base.CompTick();

            if (parent == null || !parent.Spawned || parent.Map == null)
            {
                return;
            }

            ticksRemaining--;
            ticksUntilPulse--;

            if (ticksUntilPulse <= 0)
            {
                SprayPulse();
                ticksUntilPulse = Rand.RangeInclusive(Props.minPulseIntervalTicks, Props.maxPulseIntervalTicks);
            }

            if (ticksRemaining <= 0)
            {
                RestoreTerrainAndRemove();
            }
        }

        private void SprayPulse()
        {
            Map map = parent.Map;
            TerrainDef latexTerrain = DefDatabase<TerrainDef>.GetNamedSilentFail(Props.terrainDefName);
            if (map == null || latexTerrain == null)
            {
                return;
            }

            List<IntVec3> candidates = new List<IntVec3>();
            foreach (IntVec3 cell in GenRadial.RadialCellsAround(parent.Position, Props.sprayRadius, true))
            {
                if (CanSprayCell(cell, map, latexTerrain))
                {
                    candidates.Add(cell);
                }
            }

            int desired = Rand.RangeInclusive(Props.minCellsPerPulse, Props.maxCellsPerPulse);
            int count = Math.Min(desired, candidates.Count);

            for (int i = 0; i < count; i++)
            {
                int index = Rand.Range(0, candidates.Count);
                IntVec3 cell = candidates[index];
                candidates.RemoveAt(index);
                CoatCell(cell, map, latexTerrain);
            }
        }

        private bool CanSprayCell(IntVec3 cell, Map map, TerrainDef latexTerrain)
        {
            if (!cell.InBounds(map) || !cell.Standable(map))
            {
                return false;
            }

            if (cell.GetEdifice(map) != null || cell.GetPlant(map) != null)
            {
                return false;
            }

            TerrainDef current = cell.GetTerrain(map);
            if (current == null || current == latexTerrain)
            {
                return false;
            }

            string name = current.defName ?? string.Empty;
            if (name == "Space"
                || name.IndexOf("Ocean", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Deep", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Lava", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return false;
            }

            return true;
        }

        private void CoatCell(IntVec3 cell, Map map, TerrainDef latexTerrain)
        {
            TerrainDef current = cell.GetTerrain(map);
            if (current == null || current == latexTerrain)
            {
                return;
            }

            if (!changedTerrain.ContainsKey(cell))
            {
                changedTerrain[cell] = current;
            }

            map.terrainGrid.SetTerrain(cell, latexTerrain);
        }

        private void RestoreTerrainAndRemove()
        {
            Map map = parent.Map;
            TerrainDef latexTerrain = DefDatabase<TerrainDef>.GetNamedSilentFail(Props.terrainDefName);

            if (map != null && latexTerrain != null)
            {
                foreach (KeyValuePair<IntVec3, TerrainDef> entry in changedTerrain)
                {
                    IntVec3 cell = entry.Key;
                    TerrainDef original = entry.Value;
                    if (!cell.InBounds(map) || original == null)
                    {
                        continue;
                    }

                    // Never overwrite a terrain change made by another system/player.
                    // Restore only cells that still contain this vent's latex terrain.
                    if (cell.GetTerrain(map) == latexTerrain)
                    {
                        map.terrainGrid.SetTerrain(cell, original);
                    }
                }
            }

            changedTerrain.Clear();

            // This is a temporary incident object, not a permanent natural geyser.
            // Destroy normally despawns it; the explicit DeSpawn fallback guarantees
            // the map object/graphic is removed even if another natural-building
            // setting or mod interferes with Destroy().
            Thing vent = parent;
            vent.Destroy(DestroyMode.Vanish);
            if (vent.Spawned)
            {
                vent.DeSpawn(DestroyMode.Vanish);
            }
        }

        public override string CompInspectStringExtra()
        {
            if (ticksRemaining <= 0)
            {
                return null;
            }

            float hours = ticksRemaining / (float)TicksPerHour;
            return "Temporary latex vent: " + hours.ToString("0.0") + " hours remaining";
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref ticksRemaining, "rdfGeyserTicksRemaining", 0);
            Scribe_Values.Look(ref ticksUntilPulse, "rdfGeyserTicksUntilPulse", 0);
            Scribe_Collections.Look(ref changedTerrain, "rdfGeyserChangedTerrain", LookMode.Value, LookMode.Def);

            if (changedTerrain == null)
            {
                changedTerrain = new Dictionary<IntVec3, TerrainDef>();
            }
        }
    }
}
