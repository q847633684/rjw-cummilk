using System.Collections.Generic;
using System.Linq;
using MilkCum.Core;
using MilkCum.Core.Settings;
using RimWorld;
using Verse;

namespace MilkCum.CattleConditioning.Ideo;

/// <summary>总闸关闭时早退（不结算畜化 Hediff 严重度）。</summary>
public class RitualOutcomeEffectWorker_MC_Rehabilitation : RitualOutcomeEffectWorker
{
	public RitualOutcomeEffectWorker_MC_Rehabilitation()
	{
	}

	public RitualOutcomeEffectWorker_MC_Rehabilitation(RitualOutcomeEffectDef def)
	{
		this.def = def;
		FillCompData();
	}

	public override void Apply(float progress, Dictionary<Pawn, int> totalPresence, LordJob_Ritual jobRitual)
	{
		if (!MilkCumSettings.cattleConditioningSystemEnabled)
			return;
		RitualOutcomeComp ritualOutcomeComp = def.comps?.FirstOrDefault();
		float num = ritualOutcomeComp?.QualityOffset(jobRitual, DataForComp(ritualOutcomeComp)) ?? 0f;
		bool success = num > 0.5f;
		RitualOutcomePossibility ritualOutcomePossibility = success ? def.outcomeChances[1] : def.outcomeChances[0];
		string text = ritualOutcomePossibility.description.Formatted(jobRitual.Ritual.Label, jobRitual.Ritual.ideo.Named("IDEO")).CapitalizeFirst();
		text += "\n\n" + "RitualOutcomeQualitySpecific".Translate(jobRitual.Ritual.Label, num.ToStringPercent()).CapitalizeFirst() + ":\n";
		if (ritualOutcomeComp != null)
			text = text + "\n  - " + ritualOutcomeComp.GetDesc(jobRitual, DataForComp(ritualOutcomeComp)).CapitalizeFirst();
		Find.LetterStack.ReceiveLetter("OutcomeLetterLabel".Translate(ritualOutcomePossibility.label.Named("OUTCOMELABEL"), jobRitual.Ritual.Label.Named("RITUALLABEL")), text, ritualOutcomePossibility.Positive ? LetterDefOf.RitualOutcomePositive : LetterDefOf.RitualOutcomeNegative, jobRitual.selectedTarget);
		if (!success || MilkCumDefOf.MC_CattleConditioning == null)
			return;
		Pawn pawn = jobRitual.assignments.FirstAssignedPawn("rehabilitatee");
		if (pawn == null)
			return;
		Hediff hediff = pawn.health.hediffSet.GetFirstHediffOfDef(MilkCumDefOf.MC_CattleConditioning);
		if (hediff != null)
		{
			hediff.Severity = 0.3f;
			hediff.TryGetComp<HediffComp_MC_CattleMoodFactorTracker>()?.ClearPlacation();
			pawn.health.Notify_HediffChanged(hediff);
		}

		pawn.needs.AddOrRemoveNeedsAsAppropriate();
		pawn.Notify_DisabledWorkTypesChanged();
	}
}
