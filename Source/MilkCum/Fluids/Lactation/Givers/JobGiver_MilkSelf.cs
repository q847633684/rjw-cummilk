using System.Linq;
using MilkCum.Core;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace MilkCum.Fluids.Lactation.Givers;

/// <summary>自挤：满度越高优先级越高（P1-3 想被挤 / 自我排空）。</summary>
public class JobGiver_MilkSelf : ThinkNode_JobGiver
{
	public override float GetPriority(Pawn pawn)
	{
		if (pawn.GetDefaultMilkSetting() == null) return 0f;
		if (!pawn.AllowMilkingSelf() || !pawn.IsLactating()) return 0f;
		var comp = pawn.CompEquallyMilkable();
		if (comp == null || !comp.ActiveAndFull) return 0f;
		float f = Mathf.Clamp01(comp.Fullness);
		return 6f + 3f * f;
	}

	protected override Job TryGiveJob(Pawn pawn)
	{
		if (pawn.GetDefaultMilkSetting() == null) { return null; }
		if (pawn.CanReserve(pawn, 1, -1, null, false)
			&& pawn.AllowMilkingSelf()
			&& pawn.IsLactating()
			&& pawn.CompEquallyMilkable().ActiveAndFull)
		{
			Building_Milking milkingSpot = pawn.Map.listerBuildings.AllBuildingsColonistOfClass<Building_Milking>()
																				.Where(x => x.CanBeUsedBy(pawn) && pawn.CanReserveAndReach(x, PathEndMode.OnCell, Danger.Deadly))
																				.OrderByDescending(x => x.YieldOffset())
																				.ThenBy(x => x.PositionHeld.DistanceToSquared(pawn.PositionHeld))
																				.FirstOrDefault();
			if (pawn.GetStatValue(StatDefOf.AnimalGatherYield) + (milkingSpot?.YieldOffset() ?? 0f) > 0)
			{
				return JobMaker.MakeJob(JobDefOf.Milk, pawn, milkingSpot);
			}
		}
		return null;
	}
}
