using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RDF.OdysseyEvents.Robotics
{
    public class IncidentWorker_RDFDormantDroneCache : IncidentWorker
    {
        private static readonly string[] CacheKindNames =
        {
            "RDF_UtilityDrone_MkI",
            "RDF_UtilityDrone_MkI",
            "RDF_UtilityDrone_MkI",
            "RDF_UtilityDrone_MkI",
            "RDF_FactoryDrone_MkI",
            "RDF_FactoryDrone_MkI",
            "RDF_FactoryDrone_MkI",
            "RDF_FactoryDrone_MkI",
            "RDF_SecurityDrone_MkI"
        };

        protected override bool CanFireNowSub(IncidentParms parms)
        {
            if (!base.CanFireNowSub(parms))
            {
                return false;
            }

            Map map = parms.target as Map;
            if (map == null || !RDFDroneIncidentUtility.IsAsteroidMap(map))
            {
                return false;
            }

            IntVec3 center;
            return RDFDroneIncidentUtility.TryFindAsteroidCacheCenter(map, out center);
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = parms.target as Map;
            if (map == null || !RDFDroneIncidentUtility.IsAsteroidMap(map))
            {
                return false;
            }

            IntVec3 center;
            if (!RDFDroneIncidentUtility.TryFindAsteroidCacheCenter(map, out center))
            {
                return false;
            }

            List<IntVec3> chamberCells = new List<IntVec3>();
            CellRect chamber = CellRect.CenteredOn(center, 2);
            foreach (IntVec3 cell in chamber)
            {
                if (!cell.InBounds(map))
                {
                    continue;
                }

                Thing edifice = cell.GetEdifice(map);
                if (edifice != null && RDF.OdysseyEvents.Biomes.RDFAsteroidIncidentUtility.IsAsteroidNaturalRock(edifice))
                {
                    edifice.Destroy(DestroyMode.Vanish);
                }

                chamberCells.Add(cell);
            }

            if (chamberCells.Count == 0)
            {
                return false;
            }

            int corpseCount = Rand.Chance(0.35f) ? 2 : 1;
            List<Thing> lookTargets = new List<Thing>();
            int cellIndex = 0;

            for (int i = 0; i < corpseCount; i++)
            {
                PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(CacheKindNames.RandomElement());
                Corpse corpse = RDFDroneIncidentUtility.MakeRecoverableCorpse(kind, map);
                if (corpse == null)
                {
                    continue;
                }

                IntVec3 spawnCell = FindFreeChamberCell(chamberCells, map, ref cellIndex);
                GenSpawn.Spawn(corpse, spawnCell, map, Rot4.Random);
                lookTargets.Add(corpse);
            }

            ThingDef coreDef = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_BasicDollCore");
            if (coreDef != null)
            {
                Thing core = ThingMaker.MakeThing(coreDef);
                GenSpawn.Spawn(core, FindFreeChamberCell(chamberCells, map, ref cellIndex), map);
                lookTargets.Add(core);
            }

            Thing components = ThingMaker.MakeThing(ThingDefOf.ComponentIndustrial);
            components.stackCount = Rand.RangeInclusive(4, 8);
            GenSpawn.Spawn(components, FindFreeChamberCell(chamberCells, map, ref cellIndex), map);
            lookTargets.Add(components);

            ThingDef rubberiumDef = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_Rubberium");
            if (rubberiumDef != null && Rand.Chance(0.75f))
            {
                Thing rubberium = ThingMaker.MakeThing(rubberiumDef);
                rubberium.stackCount = Rand.RangeInclusive(12, 28);
                GenSpawn.Spawn(rubberium, FindFreeChamberCell(chamberCells, map, ref cellIndex), map);
                lookTargets.Add(rubberium);
            }

            if (lookTargets.Count == 0)
            {
                return false;
            }

            SendStandardLetter(parms, new LookTargets(lookTargets));
            return true;
        }

        private static IntVec3 FindFreeChamberCell(List<IntVec3> cells, Map map, ref int index)
        {
            if (cells == null || cells.Count == 0)
            {
                return IntVec3.Invalid;
            }

            for (int tries = 0; tries < cells.Count; tries++)
            {
                IntVec3 cell = cells[index % cells.Count];
                index++;
                if (cell.InBounds(map) && cell.GetFirstPawn(map) == null && cell.GetEdifice(map) == null)
                {
                    return cell;
                }
            }

            return cells[0];
        }
    }
}
