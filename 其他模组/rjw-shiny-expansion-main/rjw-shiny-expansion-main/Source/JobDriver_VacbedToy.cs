using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace ShinyExpansion
{
    public class JobDriver_VacbedToy : JobDriver
    {
        private Building_LatexVacbed Vacbed => this.job.targetA.Thing as Building_LatexVacbed;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            // Reserve only long enough to claim the bed; exclusivity while sealed is IsSealed + BoundPawn.
            // Holding a permanent reservation is what caused "Reserved by someone else" on unseal.
            return this.pawn.Reserve(this.job.targetA, this.job, 1, 0, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            this.FailOn(() => this.Vacbed == null);

            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);

            Toil enter = ToilMaker.MakeToil("EnterVacbed");
            enter.initAction = () =>
            {
                Building_LatexVacbed bed = this.Vacbed;
                if (bed == null) return;

                // Release reservation so another pawn can be ordered to unseal
                this.Map.reservationManager.Release(this.job.targetA, this.pawn, this.job);

                this.pawn.Position = bed.OccupiedRect().CenterCell;
                this.pawn.Notify_Teleported(false, true);
                bed.BindOccupant(this.pawn);
            };
            enter.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return enter;

            Toil stay = ToilMaker.MakeToil("StayAsVacbedToy");
            stay.defaultCompleteMode = ToilCompleteMode.Never;
            stay.socialMode = RandomSocialMode.Off;
            stay.initAction = () =>
            {
                Building_LatexVacbed bed = this.Vacbed;
                if (bed != null && !bed.IsSealed)
                    bed.BindOccupant(this.pawn);
            };
            stay.tickAction = () =>
            {
                Building_LatexVacbed bed = this.Vacbed;
                if (bed == null || !bed.IsSealed || bed.BoundPawn != this.pawn)
                {
                    this.ReadyForNextToil();
                    return;
                }
                // Do NOT re-assign Position/Notify_Teleported here — that causes per-tick shudder.
                this.pawn.pather?.StopDead();
            };
            yield return stay;
        }
    }
}
