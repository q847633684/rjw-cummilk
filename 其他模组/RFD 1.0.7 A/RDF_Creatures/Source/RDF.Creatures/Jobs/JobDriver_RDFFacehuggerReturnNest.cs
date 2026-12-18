using System.Collections.Generic;
using Verse;
using Verse.AI;

namespace RDF.Creatures
{
    public class JobDriver_RDFFacehuggerReturnNest : JobDriver
    {
        private const int NestRestTicks = 1200;

        private Thing Nest => job.targetA.Thing;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            // Multiple Facehuggers may use the same nest; do not reserve it exclusively.
            return Nest != null;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDestroyedOrNull(TargetIndex.A);

            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);

            Toil rest = Toils_General.Wait(NestRestTicks);
            rest.tickAction = () =>
            {
                CompRDFFacehugger comp = pawn.TryGetComp<CompRDFFacehugger>();
                if (comp != null)
                    comp.State = "resting at nest";
            };
            yield return rest;

            Toil finish = ToilMaker.MakeToil("RDFFacehuggerNestReturnComplete");
            finish.initAction = () =>
            {
                CompRDFFacehuggerNest nestComp = Nest?.TryGetComp<CompRDFFacehuggerNest>();
                nestComp?.NotifyFacehuggerReturned(pawn);

                CompRDFFacehugger comp = pawn.TryGetComp<CompRDFFacehugger>();
                comp?.CompleteNestReturn();
            };
            finish.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return finish;
        }
    }
}
