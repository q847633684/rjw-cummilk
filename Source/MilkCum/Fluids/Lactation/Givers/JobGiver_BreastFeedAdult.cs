using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI;

namespace MilkCum.Fluids.Lactation.Givers;

/// <summary>
/// 成人哺乳 AI：日常可喂 Lover/Spouse；其他成人仅畜化例外（ADR-008）。
/// 候选过滤交给 AllowedToAutoBreastFeed。
/// </summary>
public class JobGiver_BreastFeedAdult : JobGiver_MilkCumBreastfeed
{
	protected override IEnumerable<Pawn> Babies(Pawn pawn)
	{
		return pawn.Map.AllColonyPawns().Where(p => p != pawn && p.IsAdult());
	}

	protected override bool IsValidFeeder(Pawn pawn)
	{
		return true;
	}

	protected override bool CanAutoFeed(Pawn mom, Pawn baby, out ChildcareUtility.BreastfeedFailReason? breastfeedFailReason)
	{
		breastfeedFailReason = null;
		if (!baby.IsConsideredHungryForMom(mom))
		{
			breastfeedFailReason = ChildcareUtility.BreastfeedFailReason.BabyNotHungry;
			return false;
		}
		if (!(mom.LactatingHediffComp()?.Charge >= 0.65f))
		{
			breastfeedFailReason = ChildcareUtility.BreastfeedFailReason.MomNotEnoughMilk;
			return false;
		}
		if (mom.IsFormingCaravan())
		{
			breastfeedFailReason = ChildcareUtility.BreastfeedFailReason.MomNotOnMap;
			return false;
		}
		return baby.CanCasuallyInteractNow(false, true)
			&& (baby.needs.food != null || baby.needs.energy != null)
			&& mom.DistanceTo(baby) <= 30f;
	}
}
