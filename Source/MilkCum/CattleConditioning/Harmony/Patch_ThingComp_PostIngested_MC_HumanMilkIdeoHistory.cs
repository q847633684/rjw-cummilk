using HarmonyLib;
using MilkCum.CattleConditioning.Ideo;
using Verse;

namespace MilkCum.CattleConditioning.Harmony;

/// <summary>经 <see cref="ThingComp.PostIngested"/> 挂钩进食（<c>Thing.PostIngested</c> 非 public）；同物同帧多 Comp 时由 <see cref="McHumanMilkIngestHistory"/> 去重。</summary>
[HarmonyPatch(typeof(ThingComp), nameof(ThingComp.PostIngested))]
internal static class Patch_ThingComp_PostIngested_MC_HumanMilkIdeoHistory
{
	public static void Postfix(ThingComp __instance, Pawn ingester)
	{
		if (__instance?.parent == null)
			return;
		McHumanMilkIngestHistory.TryNotify(__instance.parent, ingester);
	}
}
