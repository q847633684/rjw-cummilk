using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace RDF.Events.Raids
{
    // Mechanical reference: NurseryFly.IncidentWorker_NurseryFlyRaid.
    // The RDF version keeps its reachable edge entry + hostile faction + AssaultColony Lord,
    // but scales the number of low-combat-power Display Dolls with storyteller points.
    public class IncidentWorker_RDFDollRaid : IncidentWorker
    {
        private const string DollKindDefName = "RDF_LivingDisplayDoll";
        private const int MinRaidCount = 3;
        private const int MaxRaidCount = 8;

        protected override bool CanFireNowSub(IncidentParms parms)
        {
            if (!base.CanFireNowSub(parms))
            {
                return false;
            }

            Map map = parms.target as Map;
            if (map == null
                || DefDatabase<PawnKindDef>.GetNamedSilentFail(DollKindDefName) == null
                || Find.FactionManager.FirstFactionOfDef(FactionDefOf.Insect) == null)
            {
                return false;
            }

            if (!map.mapPawns.AllPawnsSpawned.Any(p => p != null && p.Faction != null && p.Faction.IsPlayer))
            {
                return false;
            }

            IntVec3 entry;
            return TryFindEntryCell(map, out entry);
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = parms.target as Map;
            PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(DollKindDefName);
            Faction faction = Find.FactionManager.FirstFactionOfDef(FactionDefOf.Insect);
            if (map == null || kind == null || faction == null)
            {
                return false;
            }

            IntVec3 entry;
            if (!TryFindEntryCell(map, out entry))
            {
                return false;
            }

            int count = ResolveRaidCount(parms.points);
            List<Pawn> raiders = new List<Pawn>();

            for (int i = 0; i < count; i++)
            {
                Pawn pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, faction));
                if (pawn == null)
                {
                    continue;
                }

                // Register before Spawn so the Living Display Doll's PostSpawn Queen-link
                // routine is suppressed for this hostile raid pawn.
                RDFDollRaidRegistry.Register(pawn);

                IntVec3 spawnCell = CellFinder.RandomClosewalkCellNear(entry, map, 4);
                GenSpawn.Spawn(pawn, spawnCell, map, Rot4.Random);

                // Defensive fallback in case Harmony is unavailable and a player Queen was
                // already present: restore the hostile raid faction immediately.
                if (pawn.Faction != faction)
                {
                    pawn.SetFaction(faction);
                }

                raiders.Add(pawn);
            }

            if (raiders.Count == 0)
            {
                return false;
            }

            LordMaker.MakeNewLord(faction, new LordJob_AssaultColony(), map, raiders);

            MapComponent_RDFDollRaid tracker = map.GetComponent<MapComponent_RDFDollRaid>();
            if (tracker != null)
            {
                tracker.Begin(raiders, faction);
            }

            SendStandardLetter(parms, raiders);
            Find.TickManager.slower.SignalForceNormalSpeedShort();
            return true;
        }

        private static int ResolveRaidCount(float points)
        {
            float effectivePoints = Mathf.Max(points, 200f);
            return Mathf.Clamp(Mathf.RoundToInt(effectivePoints / 150f), MinRaidCount, MaxRaidCount);
        }

        private static bool TryFindEntryCell(Map map, out IntVec3 entry)
        {
            entry = IntVec3.Invalid;
            return map != null
                && CellFinder.TryFindRandomEdgeCellWith(
                    c => !c.Fogged(map) && c.Standable(map) && map.reachability.CanReachColony(c),
                    map,
                    CellFinder.EdgeRoadChance_Neutral,
                    out entry);
        }
    }
}
