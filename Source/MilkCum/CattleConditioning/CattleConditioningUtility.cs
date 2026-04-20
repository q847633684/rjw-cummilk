using MilkCum.Core;
using MilkCum.Core.Settings;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.CattleConditioning;

/// <summary>Optional cattle-conditioning overlay: apparel checks and small severity bumps from milking pool drain.</summary>
public static class CattleConditioningUtility
{
	public static bool WearingCowBell(Pawn pawn)
	{
		if (pawn?.apparel?.WornApparel == null || MilkCumDefOf.MC_CowBell == null)
			return false;
		for (int i = 0; i < pawn.apparel.WornApparel.Count; i++)
		{
			if (pawn.apparel.WornApparel[i]?.def == MilkCumDefOf.MC_CowBell)
				return true;
		}
		return false;
	}

	/// <summary>After milking removes pool units, optionally advance conditioning (tuned sub-linearly).</summary>
	public static void NotifyPoolDrained(Pawn milked, float poolUnitsDrained)
	{
		if (!MilkCumSettings.cattleConditioningSystemEnabled || milked == null || poolUnitsDrained <= 0f)
			return;
		if (MilkCumDefOf.MC_CattleConditioning == null)
			return;
		float bump = Mathf.Clamp(0.002f * poolUnitsDrained, 0f, 0.04f);
		HealthUtility.AdjustSeverity(milked, MilkCumDefOf.MC_CattleConditioning, bump);
	}
}
