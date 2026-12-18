using System.Linq;
using RimWorld;
using Verse;

namespace RDF.Creatures
{
    /// <summary>
    /// Small shared helper for RDF creature-specific memories/reactions.
    /// Reactions are intentionally limited to adult humanlike pawns with a mood need.
    /// Existing vanilla/RJW/Ideology thoughts remain authoritative; RDF only adds species flavor.
    /// </summary>
    public static class RDFCreatureThoughtUtility
    {
        public static bool CanHaveAdultReaction(Pawn pawn)
        {
            return pawn != null &&
                   !pawn.Dead &&
                   pawn.RaceProps != null &&
                   pawn.RaceProps.Humanlike &&
                   pawn.DevelopmentalStage == DevelopmentalStage.Adult &&
                   pawn.needs?.mood?.thoughts?.memories != null;
        }

        public static void TryGainMemory(Pawn pawn, string thoughtDefName, Pawn otherPawn = null)
        {
            if (!CanHaveAdultReaction(pawn) || string.IsNullOrEmpty(thoughtDefName))
                return;

            ThoughtDef thought = DefDatabase<ThoughtDef>.GetNamedSilentFail(thoughtDefName);
            if (thought == null)
                return;

            pawn.needs.mood.thoughts.memories.TryGainMemory(thought, otherPawn);
        }

        public static void GiveNearbyAdultColonistsMemory(
            Map map,
            IntVec3 center,
            float radius,
            string thoughtDefName,
            Pawn otherPawn = null,
            Pawn exclude = null)
        {
            if (map == null || !center.IsValid)
                return;

            float radiusSq = radius * radius;
            foreach (Pawn witness in map.mapPawns.FreeColonistsSpawned)
            {
                if (witness == null || witness == exclude || witness.Dead || !witness.Spawned)
                    continue;
                if (witness.Position.DistanceToSquared(center) > radiusSq)
                    continue;

                TryGainMemory(witness, thoughtDefName, otherPawn);
            }
        }

        public static Pawn FindBondedPlayerColonist(Pawn animal)
        {
            if (animal?.relations?.DirectRelations == null)
                return null;

            return animal.relations.DirectRelations
                .Where(r => r != null &&
                            r.def == PawnRelationDefOf.Bond &&
                            r.otherPawn != null &&
                            !r.otherPawn.Dead &&
                            r.otherPawn.Faction == Faction.OfPlayer &&
                            CanHaveAdultReaction(r.otherPawn))
                .Select(r => r.otherPawn)
                .FirstOrDefault();
        }

        public static Pawn FindClosestAdultPlayerColonist(Pawn animal, float radius)
        {
            if (animal == null || !animal.Spawned || animal.Map == null || radius <= 0f)
                return null;

            float radiusSq = radius * radius;
            return animal.Map.mapPawns.FreeColonistsSpawned
                .Where(p => p != null &&
                            p.Spawned &&
                            p.Map == animal.Map &&
                            CanHaveAdultReaction(p) &&
                            p.Position.DistanceToSquared(animal.Position) <= radiusSq)
                .OrderBy(p => p.Position.DistanceToSquared(animal.Position))
                .FirstOrDefault();
        }

        public static bool IsWater(Map map, IntVec3 cell)
        {
            if (map == null || !cell.IsValid || !cell.InBounds(map))
                return false;

            TerrainDef terrain = cell.GetTerrain(map);
            return terrain != null && terrain.IsWater;
        }
    }
}
