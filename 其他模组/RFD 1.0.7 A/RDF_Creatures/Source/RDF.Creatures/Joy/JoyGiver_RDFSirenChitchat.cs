using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace RDF.Creatures
{
    /// <summary>
    /// Autonomous Social recreation with a tamed RDF Siren.
    /// Uses the normal RimWorld JoyGiver pipeline, so pawns select this only when
    /// recreation is appropriate instead of the Siren comp forcing a colonist job.
    /// </summary>
    public class JoyGiver_RDFSirenChitchat : JoyGiver
    {
        private const float MaxSearchDistance = 45f;

        public override Job TryGiveJob(Pawn pawn)
        {
            if (pawn == null || !pawn.Spawned || pawn.Map == null || pawn.Dead || pawn.Downed)
                return null;

            if (pawn.Faction != Faction.OfPlayer || pawn.RaceProps == null || !pawn.RaceProps.Humanlike)
                return null;

            if (pawn.Drafted || pawn.jobs == null)
                return null;

            Pawn siren = FindSiren(pawn);
            if (siren == null)
                return null;

            JobDef jobDef = def != null ? def.jobDef : null;
            if (jobDef == null)
                jobDef = DefDatabase<JobDef>.GetNamedSilentFail("RDF_SocializeWithSiren");
            if (jobDef == null)
                return null;

            Job job = JobMaker.MakeJob(jobDef, siren);
            job.playerForced = false;
            job.expiryInterval = 2500;
            job.checkOverrideOnExpire = true;
            return job;
        }

        private static Pawn FindSiren(Pawn pawn)
        {
            IEnumerable<Pawn> sirens = pawn.Map.mapPawns.AllPawnsSpawned
                .Where(p => p != null && p != pawn && !p.Dead && !p.Downed)
                .Where(p => p.def != null && p.def.defName == "RDF_Siren")
                .Where(p => p.Faction == Faction.OfPlayer)
                .Where(p => !p.IsForbidden(pawn))
                .Where(p => p.Position.DistanceToSquared(pawn.Position) <= MaxSearchDistance * MaxSearchDistance)
                .Where(p => pawn.CanReserve(p, 1, -1, null, false))
                .Where(p => pawn.CanReach(p, PathEndMode.Touch, Danger.Some));

            // Prefer a nearby Siren, but add a little variation so the same Siren does
            // not monopolize every recreation interaction when several are present.
            List<Pawn> candidates = sirens
                .OrderBy(p => p.Position.DistanceToSquared(pawn.Position))
                .Take(8)
                .ToList();

            if (candidates.Count == 0)
                return null;

            int pool = candidates.Count < 3 ? candidates.Count : 3;
            return candidates[Rand.Range(0, pool)];
        }
    }
}
