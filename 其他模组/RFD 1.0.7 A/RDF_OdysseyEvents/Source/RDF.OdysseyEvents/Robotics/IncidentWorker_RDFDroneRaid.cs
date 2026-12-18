using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace RDF.OdysseyEvents.Robotics
{
    public class IncidentWorker_RDFDroneRaid : IncidentWorker
    {
        private const int MinRaidCount = 3;
        private const int MaxRaidCount = 14;

        private static readonly string[] StandardRoles =
        {
            "Security",
            "Security",
            "Utility",
            "Factory",
            "HostService",
            "Overseer"
        };

        protected override bool CanFireNowSub(IncidentParms parms)
        {
            if (!base.CanFireNowSub(parms))
            {
                return false;
            }

            Map map = parms.target as Map;
            if (map == null || Faction.OfMechanoids == null || !RDFDroneIncidentUtility.AnyDroneKindAvailable())
            {
                return false;
            }

            IntVec3 entry;
            return TryFindEntryCell(map, out entry);
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = parms.target as Map;
            Faction faction = Faction.OfMechanoids;
            if (map == null || faction == null)
            {
                return false;
            }

            IntVec3 entry;
            if (!TryFindEntryCell(map, out entry))
            {
                return false;
            }

            int count = ResolveRaidCount(parms.points);
            int tier = ResolveTier(parms.points);
            List<Pawn> raiders = new List<Pawn>();
            List<Pawn> comfortRaiders = new List<Pawn>();

            // Ensure at least one Comfort drone whenever the raid has enough bodies.
            if (count >= 3)
            {
                TrySpawnRaider("Comfort", tier, faction, entry, map, raiders, comfortRaiders);
            }

            while (raiders.Count < count)
            {
                bool comfort = Rand.Chance(0.22f);
                string role = comfort ? "Comfort" : StandardRoles.RandomElement();
                int individualTier = ResolveIndividualTier(tier);
                if (!TrySpawnRaider(role, individualTier, faction, entry, map, raiders, comfortRaiders))
                {
                    break;
                }
            }

            if (raiders.Count == 0)
            {
                return false;
            }

            LordMaker.MakeNewLord(faction, new LordJob_AssaultColony(), map, raiders);

            MapComponent_RDFDroneRaid tracker = map.GetComponent<MapComponent_RDFDroneRaid>();
            if (tracker != null)
            {
                tracker.Begin(comfortRaiders);
            }

            SendStandardLetter(parms, raiders);
            Find.TickManager.slower.SignalForceNormalSpeedShort();
            return true;
        }

        private static bool TrySpawnRaider(
            string role,
            int tier,
            Faction faction,
            IntVec3 entry,
            Map map,
            List<Pawn> raiders,
            List<Pawn> comfortRaiders)
        {
            PawnKindDef kind = RDFDroneIncidentUtility.ResolveKind(role, tier)
                ?? RDFDroneIncidentUtility.ResolveKind(role, 1);
            if (kind == null)
            {
                return false;
            }

            Pawn pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(
                kind,
                faction,
                PawnGenerationContext.NonPlayer,
                map.Tile,
                forceGenerateNewPawn: true,
                canGeneratePawnRelations: false,
                forceNoIdeo: true,
                forceNoBackstory: true,
                forbidAnyTitle: true));

            if (pawn == null)
            {
                return false;
            }

            IntVec3 spawnCell = CellFinder.RandomClosewalkCellNear(
                entry,
                map,
                5,
                c => c.Standable(map) && c.GetFirstPawn(map) == null);
            GenSpawn.Spawn(pawn, spawnCell, map, Rot4.Random);
            if (pawn.Faction != faction)
            {
                pawn.SetFaction(faction);
            }

            raiders.Add(pawn);
            if (role == "Comfort")
            {
                comfortRaiders.Add(pawn);
            }

            return true;
        }

        private static int ResolveRaidCount(float points)
        {
            float effectivePoints = Mathf.Max(points, 300f);
            return Mathf.Clamp(Mathf.RoundToInt(effectivePoints / 185f), MinRaidCount, MaxRaidCount);
        }

        private static int ResolveTier(float points)
        {
            if (points >= 2200f)
            {
                return 3;
            }

            if (points >= 900f)
            {
                return 2;
            }

            return 1;
        }

        private static int ResolveIndividualTier(int maxTier)
        {
            if (maxTier <= 1)
            {
                return 1;
            }

            if (maxTier == 2)
            {
                return Rand.Chance(0.35f) ? 2 : 1;
            }

            float roll = Rand.Value;
            if (roll < 0.10f)
            {
                return 3;
            }

            return roll < 0.48f ? 2 : 1;
        }

        private static bool TryFindEntryCell(Map map, out IntVec3 entry)
        {
            entry = IntVec3.Invalid;
            if (map == null)
            {
                return false;
            }

            if (CellFinder.TryFindRandomEdgeCellWith(
                c => !c.Fogged(map) && c.Standable(map) && map.reachability.CanReachColony(c),
                map,
                CellFinder.EdgeRoadChance_Neutral,
                out entry))
            {
                return true;
            }

            // Asteroid maps often have Space on every map edge. Fall back to a clear,
            // walkable asteroid/interior cell rather than inventing a custom arrival system.
            return CellFinderLoose.TryFindRandomNotEdgeCellWith(
                8,
                c => c.Standable(map)
                    && !c.Fogged(map)
                    && c.GetFirstPawn(map) == null
                    && c.GetEdifice(map) == null,
                map,
                out entry);
        }
    }
}
