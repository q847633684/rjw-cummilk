using Verse;
using Verse.AI;
using RimWorld;
using MilkCum.Core;
using MilkCum.Milk.Helpers;

namespace MilkCum.Milk.Givers;

/// <summary>自挤：双开时近台（≤PreferMachineMaxCells）用机，否则手；仅机则全图找台。</summary>
public class JobGiver_MilkSelf : ThinkNode_JobGiver
{
	protected override Job TryGiveJob(Pawn pawn)
	{
		if (pawn.GetDefaultMilkSetting() == null) return null;
		bool hand = pawn.AllowSelfHand();
		bool machine = pawn.AllowSelfMachine();
		if (!hand && !machine) return null;
		if (!pawn.CanReserve(pawn, 1, -1, null, false)
			|| !pawn.IsLactating()
			|| pawn.CompEquallyMilkable()?.ActiveAndFull != true)
			return null;

		Building_Milking milkingSpot = ExtensionHelper.PickMilkingSpot(pawn, pawn, hand, machine);
		if (machine && !hand && milkingSpot == null) return null;

		float yieldFactor = pawn.GetStatValue(StatDefOf.AnimalGatherYield) + (milkingSpot?.YieldOffset() ?? 0f);
		if (yieldFactor <= 0) return null;
		return JobMaker.MakeJob(JobDefOf.Milk, pawn, milkingSpot);
	}
}
