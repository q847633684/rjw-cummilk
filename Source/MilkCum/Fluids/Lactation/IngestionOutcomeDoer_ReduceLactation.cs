using RimWorld;
using Verse;

namespace MilkCum.Fluids.Lactation;

/// <summary>
/// Equal Milking <c>IngestionOutcomeDoer_ReduceLactation</c> 移植：降低 Lactating Severity；≤0 时移除。
/// 日衰减仍由 SeverityPerDay；双池在 Lactating 移除时由现有路径清空。
/// </summary>
public class IngestionOutcomeDoer_ReduceLactation : IngestionOutcomeDoer
{
	public float severityReduction = 1f;

	protected override void DoIngestionOutcomeSpecial(Pawn pawn, Thing ingested, int ingestedCount)
	{
		if (pawn?.health?.hediffSet == null || ingestedCount <= 0)
			return;
		Hediff lactating = pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Lactating);
		if (lactating == null)
			return;
		lactating.Severity -= severityReduction * ingestedCount;
		if (lactating.Severity <= 0f)
			pawn.health.RemoveHediff(lactating);
	}
}
