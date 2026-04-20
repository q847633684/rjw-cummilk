using RimWorld;
using Verse;

namespace MilkCum.CattleConditioning.Ideo;

public class ThoughtWorker_MC_Precept_IsLactator : ThoughtWorker_Precept
{
	protected override ThoughtState ShouldHaveThought(Pawn p)
	{
		if (p?.Ideo == null)
			return false;
		if (!McCattleRitualEligibility.IsSociallyAcceptableLactating(p))
			return false;
		if (McCattleRitualEligibility.IsExCattleForRitual(p))
			return ThoughtState.ActiveAtStage(3);
		if (McCattleRitualEligibility.IsLactatorForRitual(p))
			return ThoughtState.ActiveAtStage(2);
		if (McCattleRitualEligibility.LactatorFulfilled(p))
			return ThoughtState.ActiveAtStage(1);
		return ThoughtState.ActiveAtStage(0);
	}
}
