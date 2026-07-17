using MilkCum.Core;
using MilkCum.Core.Settings;
using MilkCum.Fluids.Lactation.Helpers;
using MilkCum.Fluids.Shared.Comps;
using RimWorld;
using Verse;

namespace MilkCum.CattleConditioning.Ideo;

/// <summary>
/// 进食 EM 人奶 / 带产主人奶制品，以及 EM 人乳哺喂完成（约一瓶量）时记录 Ideology 用 <see cref="HistoryEvent"/>（与 HC ConsumedHumanProduce 同意图）。
/// 瓶饮/制品<strong>不</strong>记 Provided（见 记忆库/decisions/ADR-005）；供乳方由 <see cref="McHumanMilkProvisionHistory"/> 仅在直接哺乳时写入。
/// </summary>
public static class McHumanMilkIngestHistory
{
	private static int lastDedupeTick = -1;
	private static uint lastDedupeHash;
	private static int lastBreastfeedDedupeTick = -1;
	private static uint lastBreastfeedDedupeHash;

	public static void TryNotify(Thing ingested, Pawn ingester)
	{
		if (!MilkCumSettings.cattleConditioningSystemEnabled)
			return;
		if (ingested == null || ingester == null)
			return;
		if (MilkCumDefOf.MC_HistoryConsumedHumanMilk == null || MilkCumDefOf.MC_HistoryConsumedHumanMilkStrict == null)
			return;
		if (!IsTracedHumanMilkFood(ingested))
			return;
		int tick = Find.TickManager.TicksGame;
		uint h = (uint)Gen.HashCombineInt(Gen.HashCombineInt(0, ingester.thingIDNumber), ingested.thingIDNumber);
		if (tick == lastDedupeTick && h == lastDedupeHash)
			return;
		lastDedupeTick = tick;
		lastDedupeHash = h;
		bool strict = IsDirectHumanMilk(ingested);
		Pawn producer = ingested.TryGetComp<CompShowProducer>()?.producer;
		if (strict)
		{
			Record(ingester, producer, MilkCumDefOf.MC_HistoryConsumedHumanMilkStrict);
			Record(ingester, producer, MilkCumDefOf.MC_HistoryConsumedHumanMilk);
		}
		else
			Record(ingester, producer, MilkCumDefOf.MC_HistoryConsumedHumanMilk);
		McIdeologyHumanMilkNeedUtility.TrySatisfyHumanMilkProductNeed(ingester);
	}

	/// <summary>原版/EM 哺乳 Job 不经 <see cref="ThingComp.PostIngested"/>；在哺喂完成（约一瓶量）时补记与直饮相同的历史事件。</summary>
	public static void TryNotifyBreastfed(Pawn baby, Pawn feeder)
	{
		if (!MilkCumSettings.cattleConditioningSystemEnabled)
			return;
		if (baby == null || feeder == null)
			return;
		if (MilkCumDefOf.MC_HistoryConsumedHumanMilk == null || MilkCumDefOf.MC_HistoryConsumedHumanMilkStrict == null)
			return;
		if (!feeder.RaceProps.Humanlike || MilkCumDefOf.EM_HumanMilk == null || feeder.MilkDef() != MilkCumDefOf.EM_HumanMilk)
			return;
		int tick = Find.TickManager.TicksGame;
		uint h = (uint)Gen.HashCombineInt(Gen.HashCombineInt(0, baby.thingIDNumber), feeder.thingIDNumber);
		if (tick == lastBreastfeedDedupeTick && h == lastBreastfeedDedupeHash)
			return;
		lastBreastfeedDedupeTick = tick;
		lastBreastfeedDedupeHash = h;
		Record(baby, feeder, MilkCumDefOf.MC_HistoryConsumedHumanMilkStrict);
		Record(baby, feeder, MilkCumDefOf.MC_HistoryConsumedHumanMilk);
		if (MilkCumDefOf.MC_HistoryNursingComfortHuman != null && MilkCumDefOf.MC_NursingComfort_Desired != null
			&& baby.Ideo != null && baby.Ideo.HasPrecept(MilkCumDefOf.MC_NursingComfort_Desired))
			Record(baby, feeder, MilkCumDefOf.MC_HistoryNursingComfortHuman);
		McIdeologyHumanMilkNeedUtility.TrySatisfyHumanMilkProductNeed(baby);
	}

	private static void Record(Pawn ingester, Pawn producer, HistoryEventDef def)
	{
		if (producer != null && producer != ingester && producer.RaceProps.Humanlike)
			Find.HistoryEventsManager.RecordEvent(new HistoryEvent(def, ingester.Named(HistoryEventArgsNames.Doer), producer.Named(HistoryEventArgsNames.Victim)));
		else
			Find.HistoryEventsManager.RecordEvent(new HistoryEvent(def, ingester.Named(HistoryEventArgsNames.Doer)));
	}

	private static bool IsDirectHumanMilk(Thing t)
	{
		if (MilkCumDefOf.EM_HumanMilk != null && t.def == MilkCumDefOf.EM_HumanMilk)
			return true;
		return MilkCumDefOf.EM_HumanMilkPartial != null && t.def == MilkCumDefOf.EM_HumanMilkPartial;
	}

	/// <summary>带产主标记的人奶制品（含 EM 瓶/半瓶、食谱继承 CompShowProducer 的制品）。</summary>
	private static bool IsTracedHumanMilkFood(Thing t)
	{
		if (IsDirectHumanMilk(t))
			return true;
		return MilkCumSettings.HasPawnTag(t) && t.TryGetComp<CompShowProducer>()?.producer?.RaceProps.Humanlike == true;
	}
}
