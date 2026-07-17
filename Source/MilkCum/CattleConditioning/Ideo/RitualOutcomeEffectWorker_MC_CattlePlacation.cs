using System.Collections.Generic;
using System.Linq;
using MilkCum.Core;
using MilkCum.Core.Settings;
using RimWorld;
using Verse;

namespace MilkCum.CattleConditioning.Ideo;

/// <summary>YAMM CattlePlacation：消耗祝福池燃料，成功则永久开启心情产奶因子。</summary>
public class RitualOutcomeEffectWorker_MC_CattlePlacation : RitualOutcomeEffectWorker
{
	public RitualOutcomeEffectWorker_MC_CattlePlacation()
	{
	}

	public RitualOutcomeEffectWorker_MC_CattlePlacation(RitualOutcomeEffectDef def)
	{
		this.def = def;
		FillCompData();
	}

	public override void Apply(float progress, Dictionary<Pawn, int> totalPresence, LordJob_Ritual jobRitual)
	{
		if (!MilkCumSettings.cattleConditioningSystemEnabled)
			return;
		if (!jobRitual.selectedTarget.HasThing)
			return;

		Thing thing = jobRitual.selectedTarget.Thing;
		def.effecter?.Spawn(thing, jobRitual.selectedTarget.Map).Cleanup();
		if (def.fleckDef != null)
		{
			CellRect cellRect = thing.OccupiedRect();
			for (int i = 0; i < cellRect.Area * def.flecksPerCell; i++)
			{
				FleckCreationData dataStatic = FleckMaker.GetDataStatic(cellRect.RandomVector3, thing.Map, def.fleckDef, def.fleckScaleRange.RandomInRange);
				dataStatic.rotation = def.fleckRotationRange.RandomInRange;
				dataStatic.velocityAngle = def.fleckVelocityAngle.RandomInRange;
				dataStatic.velocitySpeed = def.fleckVelocitySpeed.RandomInRange;
				thing.Map.flecks.CreateFleck(dataStatic);
			}
		}
		if (def.filthDefToSpawn != null)
		{
			foreach (IntVec3 cell in thing.OccupiedRect())
				FilthMaker.TryMakeFilth(cell, thing.Map, def.filthDefToSpawn, def.filthCountToSpawn.RandomInRange);
		}

		thing.TryGetComp<CompRefuelable>()?.ConsumeFuel(5f);

		RitualOutcomeComp ritualOutcomeComp = def.comps?.FirstOrDefault();
		float num = ritualOutcomeComp?.QualityOffset(jobRitual, DataForComp(ritualOutcomeComp)) ?? 0f;
		bool success = num > 0.5f;
		RitualOutcomePossibility chance = success ? def.outcomeChances[1] : def.outcomeChances[0];
		string text = chance.description.Formatted(jobRitual.Ritual.Label, jobRitual.Ritual.ideo.Named("IDEO")).CapitalizeFirst();
		text += "\n\n" + "RitualOutcomeQualitySpecific".Translate(jobRitual.Ritual.Label, num.ToStringPercent()).CapitalizeFirst() + ":\n";
		if (ritualOutcomeComp != null)
			text = text + "\n  - " + ritualOutcomeComp.GetDesc(jobRitual, DataForComp(ritualOutcomeComp)).CapitalizeFirst();
		Find.LetterStack.ReceiveLetter(
			"OutcomeLetterLabel".Translate(chance.label.Named("OUTCOMELABEL"), jobRitual.Ritual.Label.Named("RITUALLABEL")),
			text,
			chance.Positive ? LetterDefOf.RitualOutcomePositive : LetterDefOf.RitualOutcomeNegative,
			jobRitual.selectedTarget);

		if (!success || MilkCumDefOf.MC_CattleConditioning == null)
			return;
		Pawn pawn = jobRitual.assignments.FirstAssignedPawn("blessee");
		Hediff cattle = pawn?.health?.hediffSet?.GetFirstHediffOfDef(MilkCumDefOf.MC_CattleConditioning);
		HediffComp_MC_CattleMoodFactorTracker comp = cattle?.TryGetComp<HediffComp_MC_CattleMoodFactorTracker>();
		if (comp == null)
			return;
		comp.IsMoodFactorEnabled = true;
		comp.isPermanent = true;
	}
}
