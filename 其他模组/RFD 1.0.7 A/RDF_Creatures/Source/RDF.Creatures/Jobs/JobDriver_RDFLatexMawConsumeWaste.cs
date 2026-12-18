using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace RDF.Creatures
{
    public class JobDriver_RDFLatexMawConsumeWaste : JobDriver
    {
        private Thing Waste => job.targetA.Thing;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return Waste != null;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDestroyedOrNull(TargetIndex.A);

            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            yield return Toils_General.WaitWith(TargetIndex.A, 120, true, true);

            Toil consume = ToilMaker.MakeToil("RDFLatexMawConsumeWaste");
            consume.initAction = () =>
            {
                Thing target = Waste;
                if (target == null || target.Destroyed)
                    return;

                CompRDFLatexMaw comp = pawn.TryGetComp<CompRDFLatexMaw>();
                if (comp == null)
                    return;

                bool valid = target is Filth || target.def?.defName == "Wastepack";
                if (!valid)
                    return;

                comp.NotifyConsumed(target);

                if (target is Filth)
                {
                    target.Destroy(DestroyMode.Vanish);
                }
                else if (target.stackCount > 1)
                {
                    target.stackCount -= 1;
                }
                else
                {
                    target.Destroy(DestroyMode.Vanish);
                }
            };
            consume.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return consume;
        }
    }
}
