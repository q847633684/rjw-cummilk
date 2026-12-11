using MilkCum.Milk.Comps;
using RimWorld;
using Verse;

namespace MilkCum.Milk.Helpers;

/// <summary>用产主气味精油：恋人/自己安心；陌生人尴尬。无成瘾。</summary>
public class IngestionOutcomeDoer_GirlCumScent : IngestionOutcomeDoer
{
	public ThoughtDef comfortThought;
	public ThoughtDef awkwardThought;

	protected override void DoIngestionOutcomeSpecial(Pawn pawn, Thing ingested, int ingestedCount)
	{
		if (pawn?.needs?.mood?.thoughts?.memories == null || ingested == null) return;
		if (!pawn.RaceProps.Humanlike) return;

		Pawn producer = ingested.TryGetComp<CompShowProducer>()?.producer;
		if (producer == null || producer.Destroyed)
		{
			// 无盖章：当匿名安心，弱一档仍给舒适
			if (comfortThought != null)
				pawn.needs.mood.thoughts.memories.TryGainMemory(comfortThought);
			return;
		}

		if (producer == pawn || producer.IsLovePartnerOf(pawn))
		{
			if (comfortThought != null)
				pawn.needs.mood.thoughts.memories.TryGainMemory(comfortThought, producer == pawn ? null : producer);
			return;
		}

		int opinion = pawn.relations?.OpinionOf(producer) ?? 0;
		if (opinion >= 20)
		{
			if (comfortThought != null)
				pawn.needs.mood.thoughts.memories.TryGainMemory(comfortThought, producer);
			return;
		}

		if (awkwardThought != null)
			pawn.needs.mood.thoughts.memories.TryGainMemory(awkwardThought, producer);
	}
}
