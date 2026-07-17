using MilkCum.Core;
using MilkCum.Core.Settings;
using MilkCum.Fluids.Lactation.Helpers;
using RimWorld;
using Verse;

namespace MilkCum.CattleConditioning.Ideo;

/// <summary>YAMM NotMilked：满池且超过 leeway 未挤 + 社交可接受泌乳时，供给戒律负面。读双池 Fullness/LastGatheredTick。</summary>
public class ThoughtWorker_MC_NotMilkedSociallyAcceptable : ThoughtWorker_Precept
{
	private const int TicksPerDay = 60000;
	/// <summary>对齐 HC <c>leewayTicks</c> 默认 3 日（180000）。</summary>
	private const int LeewayDays = 3;
	private const float FullnessThreshold = 0.999f;

	protected override ThoughtState ShouldHaveThought(Pawn p)
	{
		if (!MilkCumSettings.cattleConditioningSystemEnabled)
			return ThoughtState.Inactive;
		if (p?.health?.hediffSet == null || !p.health.hediffSet.HasHediff(HediffDefOf.Lactating))
			return ThoughtState.Inactive;
		if (!McCattleRitualEligibility.IsSociallyAcceptableLactating(p))
			return ThoughtState.Inactive;

		var comp = p.CompEquallyMilkable();
		if (comp == null)
			return ThoughtState.Inactive;
		if (comp.Fullness < FullnessThreshold)
			return ThoughtState.Inactive;
		int last = comp.LastGatheredTick;
		if (last < 0)
			return ThoughtState.Inactive;
		// HC：MilkedTicks>0 期间不触发；此处用 LastGatheredTick + 3 日 leeway，避免满池即 -10。
		if (Find.TickManager.TicksGame - last < TicksPerDay * LeewayDays)
			return ThoughtState.Inactive;
		return ThoughtState.ActiveAtStage(0);
	}
}
