using System.Linq;
using HarmonyLib;
using MilkCum.Core;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;

namespace MilkCum.RJW;

/// <summary>
/// 泌乳期乳房「变大」改为虚拟容量加成，不写回 RJW Hediff.Severity（避免与 HediffComp_SexPart 抢字段）。
/// 实际乘数见 <see cref="ExtensionHelper.GetLactatingBreastSeverityVirtual"/>。
/// GameComponent 仅负责把本组件挂进存档局，便于日后扩展；容量计算不依赖 Tick。
/// </summary>
public class RJWLactatingBreastSizeGameComponent : GameComponent
{
	/// <summary>与旧版「Severity +0.15」同量级的虚拟抬升（钳到 1 前加在读容量用的 severity 上）。</summary>
	public const float LactatingSeverityBonus = 0.15f;

	public RJWLactatingBreastSizeGameComponent(Game game) : base() { }

	/// <summary>是否应对该小人应用泌乳虚拟涨乳（不写 Hediff）。</summary>
	public static bool ShouldApplyVirtualBonus(Pawn pawn)
	{
		if (!EqualMilkingSettings.rjwBreastSizeEnabled || pawn == null) return false;
		return pawn.IsInLactatingState();
	}
}

/// <summary>1.7：FinalizeInit 在 Verse.Game。</summary>
[HarmonyPatch(typeof(Verse.Game))]
public static class Game_FinalizeInit_Patch
{
	[HarmonyPostfix]
	[HarmonyPatch(nameof(Verse.Game.FinalizeInit))]
	static void Postfix(Verse.Game __instance)
	{
		if (__instance?.components == null) return;
		if (__instance.components.Any(c => c is RJWLactatingBreastSizeGameComponent)) return;
		__instance.components.Add(new RJWLactatingBreastSizeGameComponent(__instance));
	}
}
