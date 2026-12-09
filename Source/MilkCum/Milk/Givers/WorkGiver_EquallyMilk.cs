using System.Collections.Generic;
using System.Linq;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.Givers;

[StaticConstructorOnStartup]
public class WorkGiver_EquallyMilk : WorkGiver_Milk
{
	protected override CompHasGatherableBodyResource GetComp(Pawn animal)
	{
		return animal.CompEquallyMilkable();
	}

	public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
	{
		Pawn target = t as Pawn ?? t?.TryGetComp<CompEntityHolder>()?.HeldPawn;
		if (target == null) return false;
		bool entityHeld = target.IsEntity && target.IsOnHoldingPlatform;
		if (target == pawn
			|| target.IsForbiddenHeld(pawn)
			|| target.InAggroMentalState
			|| target.IsFormingCaravan()
			|| (!entityHeld && !target.CanCasuallyInteractNow(false, true))
			|| target.CurJob?.GetTarget(TargetIndex.A).Thing is Pawn
			|| !target.IsLactating()
			|| target.GetDefaultMilkSetting() == null
			|| (target.CurJob?.GetTarget(TargetIndex.A).Thing is Building building && building is not Building_Bed))
		{
			return false;
		}

		bool hand = ExtensionHelper.IsAllowedHandMilker(target, pawn);
		bool machine = ExtensionHelper.IsAllowedMachineMilker(target, pawn);
		if (!hand && !machine)
		{
			if (forced)
				JobFailReason.Is("EM.FailNotOnMilkList".Translate(target.LabelShort));
			return false;
		}

		Building_Milking spot = ExtensionHelper.PickMilkingSpot(pawn, target, hand, machine);
		if (machine && !hand && spot == null)
		{
			if (forced)
				JobFailReason.Is("EM.FailNoMilkingMachine".Translate());
			return false;
		}

		CompEquallyMilkable comp = target.CompEquallyMilkable();
		if (comp?.ActiveAndFull == true)
		{
			var cumflation = Cumpilation.Cumflation.CumflationUtility.TryGetCumflationHediff(target);
			if (cumflation != null && cumflation.Severity > 0.75f && comp.Fullness < comp.maxFullness * 0.75f && !forced)
			{
				return false;
			}
			return pawn.CanReserve(target, 1, -1, null, forced);
		}
		return false;
	}

	public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
	{
		Pawn target = t as Pawn ?? t?.TryGetComp<CompEntityHolder>()?.HeldPawn;
		if (target == null || !HasJobOnThing(pawn, t, forced)) return null;

		bool hand = ExtensionHelper.IsAllowedHandMilker(target, pawn);
		bool machine = ExtensionHelper.IsAllowedMachineMilker(target, pawn);
		Building_Milking spot = ExtensionHelper.PickMilkingSpot(pawn, target, hand, machine);
		if (machine && !hand && spot == null) return null;
		return JobMaker.MakeJob(JobDef, target, spot);
	}

	public override bool ShouldSkip(Pawn pawn, bool forced = false)
	{
		// 勿走 PotentialWorkThingsGlobal（可能 OrderBy 分配）；仅探测是否有可挤目标
		foreach (Pawn target in pawn.Map.AllColonyPawns())
		{
			CompEquallyMilkable comp = target.CompEquallyMilkable();
			if (comp?.ActiveAndFull == true)
				return false;
		}
		return true;
	}

	public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
	{
		IEnumerable<Thing> colony = pawn.Map.AllColonyPawns();
		if (!EqualMilkingSettings.aiPreferHighFullnessTargets)
		{
			return colony;
		}
		return colony
			.OrderByDescending(t =>
			{
				Pawn p = t as Pawn ?? t?.TryGetComp<CompEntityHolder>()?.HeldPawn;
				return p?.CompEquallyMilkable()?.Fullness ?? 0f;
			});
	}
}
