using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace RDF.Creatures
{
    public class JobDriver_RDFLatexWigglerInfect : JobDriver
    {
        private const int BurrowTicks = 180;

        private Pawn Host => job.targetA.Pawn;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return Host != null;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDestroyedOrNull(TargetIndex.A);
            this.FailOn(() => Host == null || Host.Dead || !Host.Spawned);

            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);

            Toil burrow = Toils_General.WaitWith(TargetIndex.A, BurrowTicks, true, true);
            burrow.AddFailCondition(() => Host == null || Host.Dead || !Host.Spawned);
            yield return burrow;

            Toil infect = ToilMaker.MakeToil("RDFLatexWigglerInfect");
            infect.initAction = () =>
            {
                Pawn host = Host;
                if (host == null || host.health == null || host.Dead)
                    return;

                if (host.ageTracker != null && !host.ageTracker.Adult)
                    return;

                HediffDef colonyDef = DefDatabase<HediffDef>.GetNamedSilentFail("RDF_LatexWigglerColony");
                if (colonyDef == null || host.health.hediffSet.HasHediff(colonyDef))
                    return;

                Hediff colony = HediffMaker.MakeHediff(colonyDef, host);
                if (colony is Hediff_RDFInternalGrowth growth)
                {
                    growth.InternalCount = 1;
                    growth.Detected = true;
                }

                colony.Severity = 0.01f;
                host.health.AddHediff(colony);

                if (PawnUtility.ShouldSendNotificationAbout(host))
                {
                    Messages.Message(
                        "A latex wiggler has established an internal colony in " + host.LabelShortCap + ".",
                        host,
                        MessageTypeDefOf.NegativeHealthEvent);
                }

                // The individual Wiggler is now represented by the internal colony.
                if (!pawn.Destroyed)
                    pawn.Destroy(DestroyMode.Vanish);
            };
            infect.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return infect;
        }
    }
}
