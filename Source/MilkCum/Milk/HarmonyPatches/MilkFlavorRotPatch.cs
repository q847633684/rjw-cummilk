using HarmonyLib;
using MilkCum.Milk.Comps;
using RimWorld;
using Verse;

namespace MilkCum.Milk.HarmonyPatches;

/// <summary>真菌风味制品腐败进度增速减半。见 记忆库/逻辑.md §12.16。</summary>
[HarmonyPatch(typeof(CompRottable), nameof(CompRottable.CompTickRare))]
public static class MilkFlavorRotPatch
{
	[HarmonyPrefix]
	static void Prefix(CompRottable __instance, out float __state)
	{
		__state = __instance.RotProgress;
	}

	[HarmonyPostfix]
	static void Postfix(CompRottable __instance, float __state)
	{
		var show = __instance.parent?.TryGetComp<CompShowProducer>();
		if (show?.flavorOrigin != MilkFlavorOrigin.Fungoid) return;
		float delta = __instance.RotProgress - __state;
		if (delta <= 0f) return;
		__instance.RotProgress = __state + delta * 0.5f;
	}
}
