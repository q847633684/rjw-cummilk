using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace RDF.Creatures
{
    /// <summary>
    /// Player-ordered rescue for a stranded Jellyray.
    /// Target A = Jellyray, Target B = reachable water cell.
    /// </summary>
    public class JobDriver_RDFReturnJellyrayToWater : JobDriver
    {
        private Pawn Jellyray => job.GetTarget(TargetIndex.A).Pawn;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            Pawn jellyray = Jellyray;
            if (jellyray == null)
                return false;

            return pawn.Reserve(jellyray, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            // Do NOT use a global FailOnDespawned for Target A here.
            // Starting to carry a Pawn intentionally despawns it into the rescuer's carry tracker;
            // a global despawn failure would therefore terminate the job immediately after pickup.
            this.FailOn(() => Jellyray == null || Jellyray.Dead);
            this.FailOn(() => !job.targetB.Cell.IsValid || pawn.Map == null || !job.targetB.Cell.InBounds(pawn.Map));

            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch)
                .FailOnDespawnedNullOrForbidden(TargetIndex.A);

            yield return Toils_Haul.StartCarryThing(TargetIndex.A, false, false, false);

            yield return Toils_Goto.GotoCell(TargetIndex.B, PathEndMode.OnCell);

            yield return Toils_Haul.PlaceHauledThingInCell(TargetIndex.B, null, false, false);

            Toil reaction = ToilMaker.MakeToil("RDFJellyrayRescueThought");
            reaction.initAction = () =>
            {
                Pawn jellyray = Jellyray;
                if (jellyray != null && !jellyray.Dead && jellyray.Spawned && jellyray.Map == pawn.Map &&
                    RDFCreatureThoughtUtility.IsWater(pawn.Map, jellyray.Position))
                {
                    RDFCreatureThoughtUtility.TryGainMemory(pawn, "RDF_RescuedJellyray", jellyray);
                }
            };
            reaction.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return reaction;
        }
    }
}
