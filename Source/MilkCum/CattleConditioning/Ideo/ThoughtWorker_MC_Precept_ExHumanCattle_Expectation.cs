using MilkCum.Core.Settings;
using RimWorld;
using Verse;

namespace MilkCum.CattleConditioning.Ideo;

/// <summary>总闸关闭时早退（见 记忆库/design/代码审阅-畜化调教-2026-07）。</summary>
public class ThoughtWorker_MC_Precept_ExHumanCattle_Expectation : ThoughtWorker_Precept
{
	protected override ThoughtState ShouldHaveThought(Pawn p)
	{
		if (!MilkCumSettings.cattleConditioningSystemEnabled)
			return false;
		if (p?.Ideo == null || p.Map == null)
			return false;
		if (McCattleRitualEligibility.ExCattleFulfilled(p))
			return ThoughtState.ActiveAtStage(2);
		if (McCattleRitualEligibility.LactatorFulfilled(p))
			return ThoughtState.ActiveAtStage(1);
		if (ExpectationsUtility.CurrentExpectationFor(p).order >= ExpectationDefOf.Moderate.order)
			return ThoughtState.ActiveAtStage(0);
		return false;
	}
}
