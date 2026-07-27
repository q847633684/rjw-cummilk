using System;
using HarmonyLib;
using RimWorld;
using Verse;

namespace MilkCum.Fluids.Cum.Leaking;

/// <summary>
/// 泄精中隐藏衣物渲染（PawnRenderer.GetDrawParms）。
/// 默认不挂补丁：进图硬崩日志常停在 SetAllGraphicsDirty / GetDrawParms 窗口，
/// try/catch 挡不住 ntdll ACCESS_VIOLATION；功能可忽略，优先避热路径。
/// 若需恢复：在 ModInit 中调用 <see cref="ApplyIfPossible"/>。
/// </summary>
public static class Patch_GetDrawParms
{
	static readonly AccessTools.FieldRef<PawnRenderer, Pawn> PawnField =
		AccessTools.FieldRefAccess<PawnRenderer, Pawn>("pawn");

	static bool applied;

	public static void ApplyIfPossible(HarmonyLib.Harmony harmony)
	{
		if (applied || harmony == null) return;
		harmony.Patch(
			AccessTools.Method(typeof(PawnRenderer), "GetDrawParms"),
			postfix: new HarmonyMethod(typeof(Patch_GetDrawParms), nameof(Postfix)));
		applied = true;
	}

	public static void Postfix(PawnRenderer __instance, ref PawnDrawParms __result)
	{
		try
		{
			if (DefOfs.Deflating == null || __instance == null) return;
			Pawn pawn = PawnField != null ? PawnField(__instance) : null;
			if (pawn?.health?.hediffSet == null) return;
			if (!pawn.health.hediffSet.HasHediff(DefOfs.Deflating)) return;
			__result.flags &= ~PawnRenderFlags.Clothes;
		}
		catch (Exception)
		{
			// 渲染路径绝不抛
		}
	}
}
