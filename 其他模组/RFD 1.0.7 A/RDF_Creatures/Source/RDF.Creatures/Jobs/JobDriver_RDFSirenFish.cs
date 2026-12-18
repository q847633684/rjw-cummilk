using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace RDF.Creatures
{
    /// <summary>
    /// Siren-specific fishing loop.
    ///
    /// Odyssey's FishAnimal driver is intentionally not called directly here: its
    /// native AI supplies hidden context that is not represented by the JobDef XML.
    /// This driver keeps the visible/authoritative Odyssey pieces instead:
    /// - fishing must happen inside a real Zone_Fishing;
    /// - catches are selected from defs in Odyssey's Fish ThingCategory;
    /// - no parallel custom fish ThingDefs are created.
    /// </summary>
    public class JobDriver_RDFSirenFish : JobDriver
    {
        private const int FishingTicks = 1800; // ~43 in-game minutes

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return job != null && job.targetA.IsValid;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOn(() => pawn == null || pawn.Dead || pawn.Downed || !pawn.Spawned || pawn.Map == null);
            this.FailOn(() => !RDFSirenFishingUtility.IsValidFishingZoneCell(pawn.Map, job.targetA.Cell));

            yield return Toils_Goto.GotoCell(TargetIndex.A, PathEndMode.OnCell);

            Toil fish = Toils_General.Wait(FishingTicks);
            fish.WithProgressBarToilDelay(TargetIndex.A);
            yield return fish;

            Toil finish = ToilMaker.MakeToil("RDFSirenCatchFish");
            finish.initAction = () => RDFSirenFishingUtility.TryCreateCatch(pawn);
            finish.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return finish;
        }
    }

    public static class RDFSirenFishingUtility
    {
        public static bool IsValidFishingZoneCell(Map map, IntVec3 cell)
        {
            if (map == null || !cell.IsValid || !cell.InBounds(map))
                return false;

            TerrainDef terrain = cell.GetTerrain(map);
            if (terrain == null || !terrain.IsWater || cell.Fogged(map))
                return false;

            if (map.zoneManager == null)
                return false;

            foreach (Zone zone in map.zoneManager.AllZones)
            {
                if (zone == null || zone.GetType().Name != "Zone_Fishing")
                    continue;

                if (zone.Cells != null && zone.Cells.Contains(cell))
                    return true;
            }

            return false;
        }

        public static List<IntVec3> FishingZoneWaterCells(Map map)
        {
            List<IntVec3> cells = new List<IntVec3>();
            if (map?.zoneManager == null)
                return cells;

            foreach (Zone zone in map.zoneManager.AllZones)
            {
                if (zone == null || zone.GetType().Name != "Zone_Fishing" || zone.Cells == null)
                    continue;

                foreach (IntVec3 cell in zone.Cells)
                {
                    if (!cell.InBounds(map) || cell.Fogged(map))
                        continue;

                    TerrainDef terrain = cell.GetTerrain(map);
                    if (terrain != null && terrain.IsWater)
                        cells.Add(cell);
                }
            }

            return cells;
        }

        public static bool TryCreateCatch(Pawn siren)
        {
            if (siren == null || !siren.Spawned || siren.Map == null)
                return false;

            List<ThingDef> fishDefs = DefDatabase<ThingDef>.AllDefsListForReading
                .Where(def => def != null &&
                              def.thingCategories != null &&
                              def.thingCategories.Any(cat => cat != null && cat.defName == "Fish") &&
                              def.category == ThingCategory.Item &&
                              def.defName != "RDF_Jellyray")
                .ToList();

            if (fishDefs.Count == 0)
                return false;

            ThingDef fishDef = fishDefs.RandomElement();
            Thing fish = ThingMaker.MakeThing(fishDef);
            if (fish == null)
                return false;

            fish.stackCount = 1;
            return GenPlace.TryPlaceThing(fish, siren.Position, siren.Map, ThingPlaceMode.Near);
        }
    }
}
