
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace RDF.Creatures
{
    public class JobDriver_RDFFacehuggerAttach : JobDriver
    {
        private const int BriefStunTicks = 180;
        private const int AttachedTicks = 900;

        private Pawn Host
        {
            get { return job.targetA.Pawn; }
        }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return Host != null;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDestroyedOrNull(TargetIndex.A);
            this.FailOn(() => Host == null || Host.Dead || !Host.Spawned);

            Hediff attachedHediff = null;

            // RimWorld 1.6 JobDriver.AddFinishAction expects Action<JobCondition>.
            // The completion condition is not needed for this cleanup, but the
            // lambda must accept it to match the current API.
            AddFinishAction(_ =>
            {
                CompRDFFacehugger comp = pawn.TryGetComp<CompRDFFacehugger>();
                if (comp != null && comp.State != "returning to nest")
                    comp.State = "searching";

                if (Host != null && attachedHediff != null && Host.health != null)
                    Host.health.RemoveHediff(attachedHediff);
            });

            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);

            Toil latch = ToilMaker.MakeToil("RDFFacehuggerLatch");
            latch.initAction = () =>
            {
                Pawn host = Host;
                if (host == null)
                    return;

                CompRDFFacehugger comp = pawn.TryGetComp<CompRDFFacehugger>();
                if (comp != null)
                    comp.State = "attached";

                host.stances?.stunner?.StunFor(
                    BriefStunTicks,
                    pawn,
                    addBattleLog: false,
                    showMote: true);

                HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail("RDF_FacehuggerAttached");
                if (def != null && host.health != null &&
                    host.health.hediffSet.GetFirstHediffOfDef(def) == null)
                {
                    attachedHediff = HediffMaker.MakeHediff(def, host);
                    host.health.AddHediff(attachedHediff);
                }
            };
            latch.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return latch;

            Toil hold = Toils_General.WaitWith(TargetIndex.A, AttachedTicks, true, true);
            hold.AddFailCondition(() => Host == null || Host.Dead || !Host.Spawned);
            yield return hold;

            Toil implant = ToilMaker.MakeToil("RDFFacehuggerImplant");
            implant.initAction = () =>
            {
                Pawn host = Host;
                if (host == null || host.health == null || host.Dead)
                    return;

                HediffDef eggDef = DefDatabase<HediffDef>.GetNamedSilentFail("RDF_FacehuggerEggs");
                if (eggDef == null || host.health.hediffSet.HasHediff(eggDef))
                    return;

                Hediff implanted = HediffMaker.MakeHediff(eggDef, host);
                Hediff_RDFInternalGrowth growth = implanted as Hediff_RDFInternalGrowth;
                if (growth != null)
                {
                    growth.InternalCount = Rand.RangeInclusive(
                        RDFCreatureConstants.FacehuggerMinEggs,
                        RDFCreatureConstants.FacehuggerMaxEggs);
                    growth.Detected = true;
                }

                implanted.Severity = 0.01f;
                host.health.AddHediff(implanted);

                CompRDFFacehugger comp = pawn.TryGetComp<CompRDFFacehugger>();
                if (comp != null)
                    comp.State = "implant complete";
            };
            implant.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return implant;

            Toil detach = ToilMaker.MakeToil("RDFFacehuggerDetach");
            detach.initAction = () =>
            {
                Pawn host = Host;
                if (host != null && attachedHediff != null && host.health != null)
                {
                    host.health.RemoveHediff(attachedHediff);
                    attachedHediff = null;
                }

                CompRDFFacehugger comp = pawn.TryGetComp<CompRDFFacehugger>();
                if (comp != null)
                    comp.MarkNeedsNestReturn();
            };
            detach.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return detach;
        }
    }
}
