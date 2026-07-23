using System;
using System.Collections.Generic;
using System.Linq;
using MilkCum.Core;
using MilkCum.Core.Settings;
using MilkCum.Fluids.Lactation.Helpers;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.Fluids.Lactation.Givers;
/// <summary>
/// Allow non-humanlike to breastfeed；高满度时提高优先级（P1-3）。
/// </summary>
public class JobGiver_MilkCumBreastfeed : ThinkNode_JobGiver
{
	private readonly List<Pawn> tmpBabies = new();

	public override float GetPriority(Pawn pawn)
	{
		if (!IsValidFeederBasic(pawn)) return 0f;
		float fullness = pawn.CompEquallyMilkable()?.Fullness ?? 0f;
		if (fullness < 0.55f) return 0f;
		// 胀满优先找合法喝者：满度越高越想喂
		return 7.5f + 2.5f * UnityEngine.Mathf.Clamp01(fullness);
	}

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
			if (!pawn.CanReserve(pawn) || !pawn.CanReserveAndReach(baby, PathEndMode.ClosestTouch, Danger.Deadly))
			{
				continue;
			}
			tmpBabies.Add(baby);
		}
		if (tmpBabies.Count > 0 && MilkCumDefOf.EM_ForcedBreastfeed != null)
		{
			// 优先名单内/家庭圈婴儿，再按距离
			tmpBabies.SortBy(
				x => MilkPermissionExtensions.IsAllowedBreastfeed(pawn, x) ? 0 : 1,
				x => x.PositionHeld.DistanceToSquared(pawn.PositionHeld));
			Job job = JobMaker.MakeJob(MilkCumDefOf.EM_ForcedBreastfeed, tmpBabies[0]);
			job.count = 1;
			return job;
		}
		return null;
	}
}