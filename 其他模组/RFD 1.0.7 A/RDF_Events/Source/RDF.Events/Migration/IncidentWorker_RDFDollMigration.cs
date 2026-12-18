using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RDF.Events.Migration
{
    public class IncidentWorker_RDFDollMigration : IncidentWorker
    {
        private const string DollKindDefName = "RDF_LivingDisplayDoll";
        private const int MinCount = 4;
        private const int MaxCount = 8;

        protected override bool CanFireNowSub(IncidentParms parms)
        {
            if (!base.CanFireNowSub(parms))
            {
                return false;
            }

            Map map = parms.target as Map;
            if (map == null || DefDatabase<PawnKindDef>.GetNamedSilentFail(DollKindDefName) == null)
            {
                return false;
            }

            MapComponent_RDFDollMigration tracker = map.GetComponent<MapComponent_RDFDollMigration>();
            if (tracker != null && tracker.Active)
            {
                return false;
            }

            IntVec3 entry;
            IntVec3 exit;
            return TryFindRoute(map, out entry, out exit);
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = parms.target as Map;
            PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(DollKindDefName);
            if (map == null || kind == null)
            {
                return false;
            }

            MapComponent_RDFDollMigration tracker = map.GetComponent<MapComponent_RDFDollMigration>();
            if (tracker == null || tracker.Active)
            {
                return false;
            }

            IntVec3 entry;
            IntVec3 exit;
            if (!TryFindRoute(map, out entry, out exit))
            {
                return false;
            }

            int count = Rand.RangeInclusive(MinCount, MaxCount);
            List<Pawn> migrants = new List<Pawn>();

            for (int i = 0; i < count; i++)
            {
                Pawn pawn = PawnGenerator.GeneratePawn(kind, null);
                if (pawn == null)
                {
                    continue;
                }

                IntVec3 spawnCell = CellFinder.RandomClosewalkCellNear(entry, map, 4);
                GenSpawn.Spawn(pawn, spawnCell, map, Rot4.Random);
                migrants.Add(pawn);
            }

            if (migrants.Count == 0)
            {
                return false;
            }

            tracker.Begin(migrants, exit);

            TaggedString label = "Doll migration";
            TaggedString text = "A group of living RDF display dolls is passing through the area. "
                + "They are docile and will cross the map before moving on. "
                + "They can still be interacted with or tamed normally while they are present.";

            SendStandardLetter(label, text, def.letterDef, parms, new LookTargets(migrants[0]));
            Find.TickManager.slower.SignalForceNormalSpeedShort();
            return true;
        }

        private static bool TryFindRoute(Map map, out IntVec3 entry, out IntVec3 exit)
        {
            entry = IntVec3.Invalid;
            exit = IntVec3.Invalid;

            if (map == null)
            {
                return false;
            }

            if (!CellFinder.TryFindRandomEdgeCellWith(
                c => !c.Fogged(map) && c.Standable(map) && map.reachability.CanReachColony(c),
                map,
                CellFinder.EdgeRoadChance_Neutral,
                out entry))
            {
                return false;
            }

            int minDistance = (map.Size.x + map.Size.z) / 3;
            int minDistanceSquared = minDistance * minDistance;
            IntVec3 entryCell = entry;

            return CellFinder.TryFindRandomEdgeCellWith(
                c => !c.Fogged(map)
                    && c.Standable(map)
                    && map.reachability.CanReachColony(c)
                    && c.DistanceToSquared(entryCell) >= minDistanceSquared,
                map,
                CellFinder.EdgeRoadChance_Neutral,
                out exit);
        }
    }
}
