using MilkCum.Core;
using MilkCum.Core.Settings;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.CattleConditioning.Ideo;

/// <summary>「崇人奶」戒律：优先按 <see cref="MilkCumDefOf.MC_Need_HumanMilkProduct"/> 条（对齐 HC）；无条时回退到近两日记忆。总闸关闭时早退（见 记忆库/design/代码审阅-畜化调教-2026-07）。</summary>
public class ThoughtWorker_MC_NoConsumedHumanMilk_Desired : ThoughtWorker_Precept
{
	private static readonly int RecentTicks = Mathf.RoundToInt(GenDate.TicksPerDay * 2f);

	protected override ThoughtState ShouldHaveThought(Pawn p)
	{
		if (!MilkCumSettings.cattleConditioningSystemEnabled)
			return false;
		if (p?.needs == null || MilkCumDefOf.MC_ConsumedHumanMilk_Desired == null)
			return false;
		if (MilkCumDefOf.MC_Need_HumanMilkProduct != null)
		{
			Need hm = p.needs.TryGetNeed(MilkCumDefOf.MC_Need_HumanMilkProduct);
			if (hm != null)
				return hm.CurLevelPercentage < 0.25f ? ThoughtState.ActiveAtStage(0) : false;
		}

		if (p.needs.mood?.thoughts?.memories == null)
			return false;
		foreach (Thought_Memory m in p.needs.mood.thoughts.memories.Memories)
		{
			if (m.def != MilkCumDefOf.MC_ConsumedHumanMilk_Desired)
				continue;
			if (!ThoughtMemorySpawnTick.TryGet(m, out int spawn))
				return false;
			if (Find.TickManager.TicksGame - spawn < RecentTicks)
				return false;
		}

		return ThoughtState.ActiveAtStage(0);
	}
}
