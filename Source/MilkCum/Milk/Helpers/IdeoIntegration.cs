using System.Linq;
using RimWorld;
using Verse;

namespace MilkCum.Milk.Helpers;

/// <summary>Ideology 软读 precept（无硬依赖 Issue 流程之外的 API）。</summary>
public static class IdeoIntegration
{
	public static bool HasPrecept(Pawn pawn, string preceptDefName)
	{
		if (pawn?.Ideo == null || string.IsNullOrEmpty(preceptDefName)) return false;
		var def = DefDatabase<PreceptDef>.GetNamedSilentFail(preceptDefName);
		if (def == null) return false;
		return pawn.Ideo.PreceptsListForReading.Any(pr => pr?.def == def);
	}

	public static void TryMemory(Pawn pawn, string thoughtDefName)
	{
		if (pawn?.needs?.mood?.thoughts?.memories == null) return;
		var thought = DefDatabase<ThoughtDef>.GetNamedSilentFail(thoughtDefName);
		if (thought == null) return;
		pawn.needs.mood.thoughts.memories.TryGainMemory(thought);
	}

	/// <summary>挤奶完成：神圣戒律下无许可→罪；牧场戒律无特殊负向。</summary>
	public static void NotifyMilked(Pawn producer, Pawn doer, bool allowed)
	{
		if (!ModsConfig.IdeologyActive || producer == null) return;
		if (HasPrecept(producer, "EM_Milking_Sacred") && !allowed && doer != null && doer != producer)
			TryMemory(producer, "EM_Ideo_ForcedMilkingSin");
	}

	/// <summary>允许名单内吸奶/哺乳完成：神圣戒律给祝福记忆。</summary>
	public static void NotifyConsensualNursing(Pawn producer)
	{
		if (!ModsConfig.IdeologyActive || producer == null) return;
		if (HasPrecept(producer, "EM_Milking_Sacred"))
			TryMemory(producer, "EM_Ideo_ConsensualNursingBlessed");
	}
}
