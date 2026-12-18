using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace RDF.Creatures
{
    /// <summary>
    /// Low-interference, non-combat cohesion for Queen-linked Living Display Dolls.
    ///
    /// This deliberately does not keep the brood in a permanent Lord. The proven
    /// v0.22b3 defense Lord owns combat. During calm periods this utility only
    /// interrupts idle/wander jobs when a Doll has drifted well outside the Queen's
    /// loose escort radius, then sends it to a random reachable cell near the Queen.
    /// Normal needs, RJW activity, player-forced jobs and external Lord behavior are
    /// therefore left alone.
    ///
    /// Cell selection mirrors the RimWorld 1.6/mod-basis close-walk pattern using
    /// CellFinder.TryRandomClosewalkCellNear rather than inventing a custom path loop.
    /// </summary>
    public static class RDFDollQueenStandbyBehaviorUtility
    {
        private const float NormalRegroupDistance = 14f;
        private const float DownedQueenRegroupDistance = 7f;
        private const int NormalFormationRadius = 7;
        private const int DownedQueenFormationRadius = 3;

        public static void TryMaintainCohesion(Pawn doll, Pawn queen)
        {
            if (!CanUseStandbyBehavior(doll, queen))
                return;

            float regroupDistance = queen.Downed ? DownedQueenRegroupDistance : NormalRegroupDistance;
            if (doll.Position.InHorDistOf(queen.Position, regroupDistance))
                return;

            // A Doll already participating in the confirmed active-defense Lord, or
            // any other scripted Lord, is left entirely to that Lord until released.
            if (doll.GetLord() != null)
                return;

            if (!CanInterruptForRegroup(doll.CurJob))
                return;

            int formationRadius = queen.Downed ? DownedQueenFormationRadius : NormalFormationRadius;
            if (!TryFindFormationCell(doll, queen, formationRadius, out IntVec3 cell))
                return;

            Job regroup = JobMaker.MakeJob(JobDefOf.Goto, cell);
            regroup.playerForced = false;
            doll.jobs.TryTakeOrderedJob(regroup);
        }

        public static string StandbyStatus(Pawn doll, Pawn queen)
        {
            if (doll == null || queen == null || !queen.Spawned || queen.Map != doll.Map)
                return "linked / independent";

            if (doll.GetLord()?.LordJob is LordJob_RDFDollQueenDefense)
                return "defending Queen";

            if (queen.Downed)
                return doll.Position.InHorDistOf(queen.Position, DownedQueenRegroupDistance)
                    ? "guarding downed Queen"
                    : "regrouping to downed Queen";

            return doll.Position.InHorDistOf(queen.Position, NormalRegroupDistance)
                ? "loose escort"
                : "regrouping to Queen";
        }

        private static bool CanUseStandbyBehavior(Pawn doll, Pawn queen)
        {
            return doll != null && queen != null &&
                   !doll.Dead && !doll.Downed && doll.Spawned &&
                   !queen.Dead && queen.Spawned &&
                   doll.Map != null && doll.Map == queen.Map &&
                   doll.jobs != null && doll.mindState != null;
        }

        private static bool CanInterruptForRegroup(Job currentJob)
        {
            if (currentJob == null)
                return true;

            if (currentJob.playerForced || currentJob.def == null)
                return false;

            string defName = currentJob.def.defName ?? string.Empty;

            // Only take over jobs that are clearly idle movement/standing behavior.
            // This intentionally leaves eating, sleeping, mating/RJW, medical,
            // drafted/combat and mod-specific jobs untouched.
            return defName == "Wait" ||
                   defName == "Wait_MaintainPosture" ||
                   defName == "GotoWander" ||
                   defName.Contains("Wander");
        }

        private static bool TryFindFormationCell(Pawn doll, Pawn queen, int radius, out IntVec3 cell)
        {
            Map map = queen.Map;
            int preferredMinDistanceSquared = queen.Downed ? 1 : 9;

            // First try for a loose ring rather than stacking every Doll directly on
            // top of the Queen. If that fails (tight room, doorway, etc.), relax the
            // ring requirement while still demanding a reservable/reachable cell.
            if (CellFinder.TryRandomClosewalkCellNear(
                    queen.Position,
                    map,
                    radius,
                    out cell,
                    c => c.DistanceToSquared(queen.Position) >= preferredMinDistanceSquared &&
                         IsValidFormationCell(doll, c)))
            {
                return true;
            }

            return CellFinder.TryRandomClosewalkCellNear(
                queen.Position,
                map,
                radius,
                out cell,
                c => IsValidFormationCell(doll, c));
        }

        private static bool IsValidFormationCell(Pawn doll, IntVec3 cell)
        {
            if (!cell.Standable(doll.Map) || cell.IsForbidden(doll))
                return false;

            if (!doll.CanReserve(cell))
                return false;

            return doll.CanReach(cell, PathEndMode.OnCell, Danger.Some);
        }
    }
}
