using HarmonyLib;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;

namespace MilkCum.Milk.HarmonyPatches;

/// <summary>食用低质奶心情 + Ideology 人奶饮膳戒律。</summary>
[HarmonyPatch(typeof(Thing), nameof(Thing.Ingested))]
public static class MilkQualityIngestPatch
{
	[HarmonyPostfix]
	public static void Postfix(Thing __instance, Pawn ingester)
	{
		if (ingester == null || __instance == null) return;
		IdeoIntegration.NotifyIngestedHumanMilkProduct(ingester, __instance);

		if (!EqualMilkingSettings.enableMilkQuality || ingester.needs?.mood?.thoughts?.memories == null)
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
