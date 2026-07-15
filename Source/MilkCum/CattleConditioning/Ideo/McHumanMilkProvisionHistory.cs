using MilkCum.Core;
using MilkCum.Core.Settings;
using RimWorld;
using Verse;

namespace MilkCum.CattleConditioning.Ideo;

/// <summary>人乳哺喂时供乳方记录 <see cref="HistoryEvent"/>（与 HC <c>ProvidedHumanProduce</c> 同意图）。总闸关闭时早退。</summary>
public static class McHumanMilkProvisionHistory
{
	private static int lastDedupeTick = -1;
	private static uint lastDedupeHash;

	public static void TryNotify(Pawn provider, Pawn consumer)
	{
		if (!MilkCumSettings.cattleConditioningSystemEnabled)
			return;
		if (provider == null || consumer == null)
			return;
		if (MilkCumDefOf.MC_HistoryProvidedHumanMilk == null || MilkCumDefOf.MC_HistoryProvidedHumanMilkStrict == null)
			return;
		if (!provider.RaceProps.Humanlike)
			return;
		int tick = Find.TickManager.TicksGame;
		uint h = (uint)Gen.HashCombineInt(Gen.HashCombineInt(0, provider.thingIDNumber), consumer.thingIDNumber);
		if (tick == lastDedupeTick && h == lastDedupeHash)
			return;
		lastDedupeTick = tick;
		lastDedupeHash = h;
		RecordPair(provider, consumer, MilkCumDefOf.MC_HistoryProvidedHumanMilkStrict);
		RecordPair(provider, consumer, MilkCumDefOf.MC_HistoryProvidedHumanMilk);
	}

	private static void RecordPair(Pawn provider, Pawn consumer, HistoryEventDef def) =>
		Find.HistoryEventsManager.RecordEvent(new HistoryEvent(def, provider.Named(HistoryEventArgsNames.Doer), consumer.Named(HistoryEventArgsNames.Victim)));
}
