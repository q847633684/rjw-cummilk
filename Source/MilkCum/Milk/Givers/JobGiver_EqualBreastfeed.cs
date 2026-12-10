using System;
using System.Collections.Generic;
using System.Linq;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using MilkCum.RJW;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.Givers;
/// <summary>
/// Allow non-humanlike to breastfeed
/// </summary>
public class JobGiver_EqualBreastfeed : ThinkNode_JobGiver
{
	private readonly List<Pawn> tmpBabies = new();
	protected virtual IEnumerable<Pawn> Babies(Pawn pawn)
	{
		return pawn.Map.AllColonyPawns().Where(p => p != pawn && !p.IsAdult());
	}
	protected virtual bool IsValidFeederBasic(Pawn pawn)
	{
		return pawn.IsColonyPawn() && pawn.LactatingHediffComp()?.CanActivate == true;
	}
	protected virtual bool IsValidFeeder(Pawn pawn)
	{
		return true;
	}
	protected virtual bool CanAutoFeed(Pawn mom, Pawn baby, out ChildcareUtility.BreastfeedFailReason? breastfeedFailReason)
	{
		if (!baby.IsConsideredHungryForMom(mom))
		{
			breastfeedFailReason = ChildcareUtility.BreastfeedFailReason.BabyNotHungry;
			return false;
		}
		// 密封/关泵门：无钥不派工；有钥走 ForcedBreastfeed Prepare
		if (!BreastAccess.Can(BreastAccessKind.BreastfeedSelf, mom, mom, out _))
		{
			breastfeedFailReason = null;
			return false;
		}
		if (!ChildcareUtility.CanMomBreastfeedBabyNow(mom, baby, out breastfeedFailReason)) { return false; }
		if (!ChildcareUtility.CanHaulBabyToMomNow(mom, mom, baby, false, out breastfeedFailReason)) { return false; }
		if (baby.mindState.AutofeedSetting(mom) == AutofeedMode.Never) { return false; }
		return true;
	}
	protected override Job TryGiveJob(Pawn pawn)
	{
		if (pawn.GetDefaultMilkSetting() == null) { return null; }
		if (!IsValidFeeder(pawn) || !IsValidFeederBasic(pawn)) { return null; }
		tmpBabies.Clear();
		foreach (Pawn baby in Babies(pawn))
		{
			if (!pawn.AllowedToAutoBreastFeed(baby)) { continue; }
			if (!CanAutoFeed(pawn, baby, out ChildcareUtility.BreastfeedFailReason? breastfeedFailReason))
			{
				if (breastfeedFailReason.IsMomsFault()) { break; }
				continue;
			}
			if (!pawn.CanReserve(pawn) || !pawn.CanReserveAndReach(baby, PathEndMode.ClosestTouch, Danger.Some))
			{
				continue;
			}
			tmpBabies.Add(baby);
		}
		// 紧急代哺：名单外婴儿，生母不可哺时由关系良好的泌乳者接手
		if (tmpBabies.Count == 0 && EqualMilkingSettings.allowEmergencyWetNursing && LactationSocialHelper.Enabled)
		{
			foreach (Pawn baby in Babies(pawn))
			{
				Pawn bioMom = baby.GetMother();
				if (bioMom == pawn) continue;
				if (LactationSocialHelper.TryFindEmergencyWetNurse(baby, bioMom) != pawn) continue;
				if (!CanAutoFeed(pawn, baby, out _)) continue;
				if (!pawn.CanReserve(pawn) || !pawn.CanReserveAndReach(baby, PathEndMode.ClosestTouch, Danger.Some))
					continue;
				tmpBabies.Add(baby);
				LactationSocialHelper.MarkEmergencyWetNurseUsed(baby, pawn, bioMom);
				break;
			}
		}
		// Distance sort
		if (tmpBabies.Count > 0 && EMDefOf.EM_ForcedBreastfeed != null)
		{
			tmpBabies.SortBy(x => x.PositionHeld.DistanceToSquared(pawn.PositionHeld));
			Job job = JobMaker.MakeJob(EMDefOf.EM_ForcedBreastfeed, tmpBabies[0]);
			job.count = 1;
			return job;
		}
		return null;
	}
}