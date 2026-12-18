using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace RDF.Creatures
{
    public class CompProperties_RDFLatexWiggler : CompProperties
    {
        public CompProperties_RDFLatexWiggler()
        {
            compClass = typeof(CompRDFLatexWiggler);
        }
    }

    /// <summary>
    /// Wild Latex Wiggler host-seeking logic. A Wiggler that successfully reaches
    /// an eligible adult flesh pawn enters the host and becomes a persistent colony.
    /// </summary>
    public class CompRDFLatexWiggler : ThingComp
    {
        private const int SearchRadius = 28;
        private Pawn Pawn => parent as Pawn;
        private string state = "searching";
        private string lastTargetInfo = "not scanned yet";

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref state, "rdfLatexWigglerState", "searching");
            Scribe_Values.Look(ref lastTargetInfo, "rdfLatexWigglerTargetInfo", "not scanned yet");
        }

        public override void CompTickRare()
        {
            base.CompTickRare();

            Pawn pawn = Pawn;
            if (pawn == null || !pawn.Spawned || pawn.Map == null || pawn.Dead || pawn.Downed || pawn.jobs == null)
                return;

            // Latex Wigglers currently have no tameable lifecycle. Keep player-faction
            // pawns passive if another mod makes one controllable.
            if (pawn.Faction == Faction.OfPlayer)
            {
                state = "tamed / passive";
                lastTargetInfo = "player faction";
                return;
            }

            JobDef infectDef = DefDatabase<JobDef>.GetNamedSilentFail("RDF_LatexWigglerInfect");
            if (infectDef == null)
            {
                lastTargetInfo = "infection JobDef missing";
                return;
            }

            if (pawn.CurJobDef == infectDef)
                return;

            Pawn target = FindHost(pawn);
            if (target == null)
            {
                state = "searching";
                lastTargetInfo = "no reachable adult host within 28 tiles";
                return;
            }

            Job job = JobMaker.MakeJob(infectDef, target);
            job.playerForced = false;
            if (pawn.jobs.TryTakeOrderedJob(job, new JobTag?(JobTag.Misc), false))
            {
                state = "approaching host";
                lastTargetInfo = target.LabelShortCap;
            }
        }

        private static Pawn FindHost(Pawn hunter)
        {
            HediffDef colonyDef = DefDatabase<HediffDef>.GetNamedSilentFail("RDF_LatexWigglerColony");

            return hunter.Map.mapPawns.AllPawnsSpawned
                .Where(p => ValidHost(hunter, p, colonyDef))
                .Where(p => p.Position.DistanceToSquared(hunter.Position) <= SearchRadius * SearchRadius)
                .Where(p => hunter.CanReach(p, PathEndMode.Touch, Danger.Deadly))
                .OrderBy(p => p.Position.DistanceToSquared(hunter.Position))
                .FirstOrDefault();
        }

        private static bool ValidHost(Pawn hunter, Pawn target, HediffDef colonyDef)
        {
            if (target == null || target == hunter || target.Dead || !target.Spawned)
                return false;

            if (target.def == hunter.def)
                return false;

            if (target.RaceProps == null || target.RaceProps.IsMechanoid)
                return false;

            // RDF creature parasite systems are adult-only.
            if (target.ageTracker != null && !target.ageTracker.Adult)
                return false;

            if (target.health == null)
                return false;

            if (colonyDef != null && target.health.hediffSet.HasHediff(colonyDef))
                return false;

            return true;
        }
    }
}
