using MilkCum.Core.Settings;
using RimWorld;
using Verse;

namespace MilkCum.CattleConditioning;

/// <summary>Human Cattle 同源：双 Hediff 门控 + 调用 <see cref="MC_MilkingSeverityUtility.IncreaseSeverity"/>。</summary>
public class IngestionOutcomeDoer_MC_GiveHediffAtStage : IngestionOutcomeDoer_GiveHediff
{
	public HediffDef affectingHediffDef;
	public bool isDrug;
	public bool divideByBodySize = true;

	protected override void DoIngestionOutcomeSpecial(Pawn pawn, Thing ingested, int ingestedCount)
	{
		if (!MilkCumSettings.cattleConditioningSystemEnabled)
			return;
		if (!pawn.RaceProps.Humanlike || !pawn.ageTracker.Adult)
			return;
		Hediff increasedHediff = pawn.health.hediffSet.GetFirstHediffOfDef(hediffDef);
		if (increasedHediff == null)
		{
			increasedHediff = HediffMaker.MakeHediff(hediffDef, pawn);
			increasedHediff.Severity = 0.001f;
			pawn.health.AddHediff(increasedHediff);
		}
		Hediff comparerHediff = affectingHediffDef != null
			? pawn.health.hediffSet.GetFirstHediffOfDef(affectingHediffDef)
			: null;
		float severityIncrease = severity > 0f ? severity : hediffDef.initialSeverity;
		AddictionUtility.ModifyChemicalEffectForToleranceAndBodySize(pawn, toleranceChemical, ref severityIncrease, multiplyByGeneToleranceFactors, divideByBodySize);
		MC_MilkingSeverityUtility.IncreaseSeverity(increasedHediff, comparerHediff, severityIncrease, isDrug);
	}
}
