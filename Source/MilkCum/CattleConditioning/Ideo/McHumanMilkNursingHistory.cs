using MilkCum.Core;
using MilkCum.Core.Settings;
using RimWorld;
using Verse;

namespace MilkCum.CattleConditioning.Ideo;

/// <summary>哺乳完成时的扩展历史（动物/跨物种），对齐 HC <c>JobDriver_DoBoobfeed.CalculatePostBoobfeed</c> 分支意图。总闸关闭时早退。</summary>
public static class McHumanMilkNursingHistory
{
	private static int lastTick = -1;
	private static uint lastHash;

	public static void TryNotifyAfterBreastfeed(Pawn baby, Pawn feeder)
	{
		if (!MilkCumSettings.cattleConditioningSystemEnabled)
			return;
		if (baby == null || feeder == null)
			return;
		bool babyHuman = baby.RaceProps.Humanlike;
		bool feederHuman = feeder.RaceProps.Humanlike;
		bool feederHumanMilk = feederHuman && MilkCumDefOf.EM_HumanMilk != null && feeder.MilkDef() == MilkCumDefOf.EM_HumanMilk;
		if (babyHuman && feederHuman && feederHumanMilk)
			return;

		int tick = Find.TickManager.TicksGame;
		uint h = (uint)Gen.HashCombineInt(Gen.HashCombineInt(Gen.HashCombineInt(0, baby.thingIDNumber), feeder.thingIDNumber), 31);
		if (tick == lastTick && h == lastHash)
			return;
		lastTick = tick;
		lastHash = h;

		if (feederHumanMilk && !babyHuman && MilkCumDefOf.MC_HistoryProvidedHumanMilk_Animal != null)
			Find.HistoryEventsManager.RecordEvent(new HistoryEvent(MilkCumDefOf.MC_HistoryProvidedHumanMilk_Animal, feeder.Named(HistoryEventArgsNames.Doer), baby.Named(HistoryEventArgsNames.Victim)));

		if (babyHuman && !feederHuman && MilkCumDefOf.MC_HistoryConsumedHumanMilk_NonHumanNursing != null)
			Find.HistoryEventsManager.RecordEvent(new HistoryEvent(MilkCumDefOf.MC_HistoryConsumedHumanMilk_NonHumanNursing, baby.Named(HistoryEventArgsNames.Doer), feeder.Named(HistoryEventArgsNames.Victim)));
	}
}
