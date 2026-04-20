using RimWorld;
using Verse;

namespace MilkCum.CattleConditioning.Ideo;

public class ThoughtWorker_MC_Precept_ExHumanCattle_Expectation : ThoughtWorker_Precept
{
	protected override ThoughtState ShouldHaveThought(Pawn p)
	{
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
