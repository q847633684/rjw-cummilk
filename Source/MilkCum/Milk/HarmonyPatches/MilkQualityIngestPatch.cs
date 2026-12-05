using HarmonyLib;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using RimWorld;
using Verse;

namespace MilkCum.Milk.HarmonyPatches;

/// <summary>食用低质奶给轻微负面记忆（需 EM_PoorMilkIngested）。</summary>
[HarmonyPatch(typeof(Thing), nameof(Thing.Ingested))]
public static class MilkQualityIngestPatch
{
	[HarmonyPostfix]
	public static void Postfix(Thing __instance, Pawn ingester)
	{
		if (!EqualMilkingSettings.enableMilkQuality || ingester?.needs?.mood?.thoughts?.memories == null)
			return;
		var show = __instance.TryGetComp<CompShowProducer>();
		if (show == null || show.milkQuality < 0f)
			return;
		if (show.milkQuality < 0.5f && EMDefOf.EM_PoorMilkIngested != null)
			ingester.needs.mood.thoughts.memories.TryGainMemory(EMDefOf.EM_PoorMilkIngested);
		else if (show.milkQuality >= 0.85f && EMDefOf.EM_GoodMilkIngested != null)
			ingester.needs.mood.thoughts.memories.TryGainMemory(EMDefOf.EM_GoodMilkIngested);
	}
}
