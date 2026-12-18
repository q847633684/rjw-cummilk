using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace ShinyExpansion
{
    public class JobDriver_UnsealLatexVacbed : JobDriver
    {
        private Building_LatexVacbed Vacbed => this.job.targetA.Thing as Building_LatexVacbed;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            // Do not require exclusive reservation — the bed is "reserved" only by sealed state.
            return true;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            this.FailOn(() => this.Vacbed == null || !this.Vacbed.IsSealed);

            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);

            Toil unseal = ToilMaker.MakeToil("UnsealVacbed");
            unseal.initAction = () =>
            {
                Building_LatexVacbed bed = this.Vacbed;
                if (bed == null || !bed.IsSealed)
                    return;
                bed.UnbindOccupant();
            };
            unseal.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return unseal;
        }
    }
}
