using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RDF.Creatures
{
    public static class RDFFacehuggerNestSpawnUtility
    {
        public const string NestDefName = "RDF_FacehuggerNest";
        public const int EdgeMargin = 8;

        public static bool TryFindCaveCell(Map map, out IntVec3 result)
        {
            result = IntVec3.Invalid;
            if (map == null)
                return false;

            List<IntVec3> candidates = new List<IntVec3>();
            foreach (IntVec3 cell in map.AllCells)
            {
                if (!CellValidForNest(map, cell))
                    continue;

                candidates.Add(cell);
            }

            if (candidates.Count == 0)
                return false;

            result = candidates.RandomElement();
            return true;
        }

        public static bool CellValidForNest(Map map, IntVec3 cell)
        {
            if (map == null || !cell.InBounds(map) || cell.CloseToEdge(map, EdgeMargin))
                return false;

            if (!cell.Standable(map) || !cell.Roofed(map))
                return false;

            // Keep natural nests out of constructed/occupied cells. A roofed,
            // standable, empty cell gives the intended cave/tunnel placement
            // without depending on a DLC-specific roof type.
            if (cell.GetEdifice(map) != null)
                return false;

            if (cell.GetFirstPawn(map) != null)
                return false;

            ThingDef nestDef = DefDatabase<ThingDef>.GetNamedSilentFail(NestDefName);
            if (nestDef != null && map.listerThings.ThingsOfDef(nestDef)
                .Any(t => t != null && !t.Destroyed && t.Position.DistanceToSquared(cell) < 20 * 20))
                return false;

            return true;
        }

        public static Thing SpawnNest(Map map, IntVec3 cell)
        {
            ThingDef nestDef = DefDatabase<ThingDef>.GetNamedSilentFail(NestDefName);
            if (map == null || nestDef == null || !cell.IsValid)
                return null;

            Thing nest = ThingMaker.MakeThing(nestDef);
            return GenSpawn.Spawn(nest, cell, map, WipeMode.VanishOrMoveAside);
        }

        public static int CountNests(Map map)
        {
            ThingDef nestDef = DefDatabase<ThingDef>.GetNamedSilentFail(NestDefName);
            if (map == null || nestDef == null)
                return 0;

            return map.listerThings.ThingsOfDef(nestDef).Count(t => t != null && !t.Destroyed);
        }
    }

    public class MapComponent_RDFFacehuggerNaturalNests : MapComponent
    {
        private bool initialNaturalSpawnChecked;
        private int initialCheckTick = -1;

        public MapComponent_RDFFacehuggerNaturalNests(Map map) : base(map)
        {
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref initialNaturalSpawnChecked, "rdfFacehuggerNaturalNestChecked", false);
            Scribe_Values.Look(ref initialCheckTick, "rdfFacehuggerNaturalNestCheckTick", -1);
        }

        public override void MapComponentTick()
        {
            base.MapComponentTick();

            if (initialNaturalSpawnChecked || map == null)
                return;

            if (initialCheckTick < 0)
                initialCheckTick = Find.TickManager.TicksGame + Rand.RangeInclusive(1200, 3600);

            if (Find.TickManager.TicksGame < initialCheckTick)
                return;

            initialNaturalSpawnChecked = true;

            // Existing nests (including dev-spawned or incident nests) satisfy
            // the natural-spawn pass and prevent stacking.
            if (RDFFacehuggerNestSpawnUtility.CountNests(map) > 0)
                return;

            IntVec3 cell;
            if (!RDFFacehuggerNestSpawnUtility.TryFindCaveCell(map, out cell))
                return;

            // Natural nests are uncommon. The dedicated incident is the more
            // visible/repeatable source during normal play.
            if (!Rand.Chance(0.30f))
                return;

            RDFFacehuggerNestSpawnUtility.SpawnNest(map, cell);
        }
    }
}
