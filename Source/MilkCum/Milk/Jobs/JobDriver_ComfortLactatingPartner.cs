using System.Collections.Generic;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.Jobs;

public class JobDriver_ComfortLactatingPartner : JobDriver
{
	Pawn Partner => (Pawn)TargetA.Thing;

	public override bool TryMakePreToilReservations(bool errorOnFailed)
		=> pawn.Reserve(Partner, job, 1, -1, null, errorOnFailed);

	protected override IEnumerable<Toil> MakeNewToils()
	{
		this.FailOnDespawnedOrNull(TargetIndex.A);
		this.FailOn(() => !LactationSocialHelper.CanOfferComfort(pawn, Partner)
			&& !LactationSocialHelper.IsActivelyNursingOrMilking(Partner));
		yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
		Toil wait = Toils_General.Wait(1500);
		wait.socialMode = RandomSocialMode.SuperActive;
		wait.tickIntervalAction = delegate
		{
			pawn.rotationTracker?.FaceCell(Partner.Position);
		};
		wait.AddFinishAction(() => LactationSocialHelper.ComfortPartnerFinish(pawn, Partner));
		yield return wait;
	}
}
