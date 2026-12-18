using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace RDF.Events.Migration
{
    public class MapComponent_RDFCreatureMigration : MapComponent
    {
        private const int UpdateInterval = 120;
        private const int ReissueJobInterval = 600;
        private const int ExitDistanceSquared = 25;

        private List<Pawn> migrants = new List<Pawn>();
        private IntVec3 exitCell = IntVec3.Invalid;
        private bool active;
        private int nextJobRefreshTick;

        public MapComponent_RDFCreatureMigration(Map map) : base(map)
        {
        }

        public bool Active
        {
            get { return active; }
        }

        public void Begin(List<Pawn> pawns, IntVec3 targetExitCell)
        {
            migrants = pawns ?? new List<Pawn>();
            exitCell = targetExitCell;
            active = migrants.Count > 0 && exitCell.IsValid;
            nextJobRefreshTick = 0;

            if (active)
            {
                IssueMigrationJobs(true);
            }
        }

        public override void MapComponentTick()
        {
            base.MapComponentTick();

            if (!active || Find.TickManager == null || Find.TickManager.TicksGame % UpdateInterval != 0)
            {
                return;
            }

            for (int i = migrants.Count - 1; i >= 0; i--)
            {
                Pawn pawn = migrants[i];
                if (pawn == null || pawn.DestroyedOrNull() || pawn.Dead || !pawn.Spawned || pawn.Map != map)
                {
                    migrants.RemoveAt(i);
                    continue;
                }

                // Once tamed or otherwise made player-owned, the creature is no longer
                // part of the passing migration and should remain on the colony map.
                if (pawn.Faction == Faction.OfPlayer)
                {
                    migrants.RemoveAt(i);
                    continue;
                }

                if ((pawn.Position.OnEdge(map) || map.exitMapGrid.IsExitCell(pawn.Position))
                    && pawn.Position.DistanceToSquared(exitCell) <= ExitDistanceSquared)
                {
                    pawn.ExitMap(true, CellRect.WholeMap(map).GetClosestEdge(pawn.Position));
                    migrants.RemoveAt(i);
                }
            }

            if (migrants.Count == 0)
            {
                Clear();
                return;
            }

            if (Find.TickManager.TicksGame >= nextJobRefreshTick)
            {
                IssueMigrationJobs(false);
            }
        }

        private void IssueMigrationJobs(bool force)
        {
            if (!active || !exitCell.IsValid)
            {
                return;
            }

            nextJobRefreshTick = Find.TickManager.TicksGame + ReissueJobInterval;

            for (int i = 0; i < migrants.Count; i++)
            {
                Pawn pawn = migrants[i];
                if (pawn == null || pawn.Dead || !pawn.Spawned || pawn.Map != map || pawn.Faction == Faction.OfPlayer)
                {
                    continue;
                }

                if (!force && pawn.CurJob != null && pawn.CurJob.def == JobDefOf.Goto)
                {
                    continue;
                }

                Job job = JobMaker.MakeJob(JobDefOf.Goto, exitCell);
                pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
            }
        }

        private void Clear()
        {
            active = false;
            migrants.Clear();
            exitCell = IntVec3.Invalid;
            nextJobRefreshTick = 0;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref migrants, "rdfCreatureMigrationPawns", LookMode.Reference);
            Scribe_Values.Look(ref exitCell, "rdfCreatureMigrationExit", IntVec3.Invalid);
            Scribe_Values.Look(ref active, "rdfCreatureMigrationActive", false);
            Scribe_Values.Look(ref nextJobRefreshTick, "rdfCreatureMigrationNextRefresh", 0);

            if (Scribe.mode == LoadSaveMode.PostLoadInit && migrants == null)
            {
                migrants = new List<Pawn>();
            }
        }
    }
}
