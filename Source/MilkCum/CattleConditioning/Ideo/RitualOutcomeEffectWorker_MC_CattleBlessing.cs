using System.Collections.Generic;
using System.Linq;
using MilkCum.Core;
using MilkCum.Core.Settings;
using RimWorld;
using Verse;

namespace MilkCum.CattleConditioning.Ideo;

/// <summary>总闸关闭时早退（不销毁目标物、不授予 <see cref="MilkCumDefOf.MC_CattleBlessing"/>）。</summary>
public class RitualOutcomeEffectWorker_MC_CattleBlessing : RitualOutcomeEffectWorker
{
	public RitualOutcomeEffectWorker_MC_CattleBlessing()
	{
	}

	public RitualOutcomeEffectWorker_MC_CattleBlessing(RitualOutcomeEffectDef def)
	{
		this.def = def;
		FillCompData();
	}

	public override void Apply(float progress, Dictionary<Pawn, int> totalPresence, LordJob_Ritual jobRitual)
	{
		if (!MilkCumSettings.cattleConditioningSystemEnabled)
			return;
		if (!jobRitual.selectedTarget.HasThing || MilkCumDefOf.MC_CattleBlessing == null)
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
			foreach (IntVec3 item in thing.OccupiedRect())
				FilthMaker.TryMakeFilth(item, thing.Map, def.filthDefToSpawn, def.filthCountToSpawn.RandomInRange);
		}

		thing.Destroy();

		RitualOutcomeComp ritualOutcomeComp = def.comps?.FirstOrDefault();
		float num = ritualOutcomeComp?.QualityOffset(jobRitual, DataForComp(ritualOutcomeComp)) ?? 0f;
		bool success = num > 0.5f;
		RitualOutcomePossibility ritualOutcomePossibility = success ? def.outcomeChances[1] : def.outcomeChances[0];
		string text = ritualOutcomePossibility.description.Formatted(jobRitual.Ritual.Label, jobRitual.Ritual.ideo.Named("IDEO")).CapitalizeFirst();
		text += "\n\n" + "RitualOutcomeQualitySpecific".Translate(jobRitual.Ritual.Label, num.ToStringPercent()).CapitalizeFirst() + ":\n";
		if (ritualOutcomeComp != null)
			text = text + "\n  - " + ritualOutcomeComp.GetDesc(jobRitual, DataForComp(ritualOutcomeComp)).CapitalizeFirst();
		Find.LetterStack.ReceiveLetter("OutcomeLetterLabel".Translate(ritualOutcomePossibility.label.Named("OUTCOMELABEL"), jobRitual.Ritual.Label.Named("RITUALLABEL")), text, ritualOutcomePossibility.Positive ? LetterDefOf.RitualOutcomePositive : LetterDefOf.RitualOutcomeNegative, jobRitual.selectedTarget);
		if (success)
		{
			Pawn pawn = jobRitual.assignments.FirstAssignedPawn("blessee");
			if (pawn != null)
				pawn.health.AddHediff(MilkCumDefOf.MC_CattleBlessing);
		}
	}
}
