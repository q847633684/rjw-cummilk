using MilkCum.Core;
using MilkCum.Core.Settings;
using MilkCum.CattleConditioning.Needs;
using RimWorld;
using Verse;

namespace MilkCum.CattleConditioning.Ideo;

/// <summary>对齐 HC <c>NoConsumedBoobfeeding_Unweaned</c>：有 <see cref="MilkCumDefOf.MC_Need_NursingComfort"/> 时按条；否则未断奶 + 饥饿近似。总闸关闭时早退。</summary>
public class ThoughtWorker_MC_UnweanedNursingDiscomfort : ThoughtWorker_Precept
{
	private static HediffDef UnweanedCached;

	private static HediffDef UnweanedDef
	{
		get
		{
			UnweanedCached ??= DefDatabase<HediffDef>.GetNamedSilentFail("Unweaned");
			return UnweanedCached;
		}
	}

	protected override ThoughtState ShouldHaveThought(Pawn p)
	{
		if (!MilkCumSettings.cattleConditioningSystemEnabled)
			return false;
		if (p?.health?.hediffSet == null)
			return false;
		HediffDef unweaned = UnweanedDef;
		if (unweaned == null || !p.health.hediffSet.HasHediff(unweaned))
			return false;
		if (MilkCumDefOf.MC_Need_NursingComfort != null && p.needs != null)
		{
			Need n = p.needs.TryGetNeed(MilkCumDefOf.MC_Need_NursingComfort);
			if (n != null)
				return n.CurLevelPercentage < Need_MC_NursingComfort.OneDayThresholdPity ? ThoughtState.ActiveAtStage(0) : false;
		}

		if (p.needs?.food == null)
			return false;
		return p.needs.food.CurLevelPercentage < 0.86f ? ThoughtState.ActiveAtStage(0) : false;
	}
}
