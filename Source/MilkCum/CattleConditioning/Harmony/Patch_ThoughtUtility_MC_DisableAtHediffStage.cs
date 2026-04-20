using HarmonyLib;
using MilkCum.Core.Settings;
using RimWorld;
using Verse;

namespace MilkCum.CattleConditioning.Harmony;

/// <summary>Human Cattle 同源：<see cref="ThoughtUtility.CanGetThought"/> + <see cref="MC_DisableAtHediffStage"/>。</summary>
[HarmonyPatch(typeof(ThoughtUtility), nameof(ThoughtUtility.CanGetThought))]
internal static class Patch_ThoughtUtility_MC_DisableAtHediffStage
{
	private static void Postfix(ref bool __result, ThoughtDef def, Pawn pawn)
	{
		if (!MilkCumSettings.cattleConditioningSystemEnabled || !__result || pawn?.health == null)
			return;
		MC_DisableAtHediffStage disabler = def.GetModExtension<MC_DisableAtHediffStage>();
		if (disabler?.hediffDef == null)
			return;
		Hediff hediff = pawn.health.hediffSet.GetFirstHediffOfDef(disabler.hediffDef);
		if (hediff == null)
			return;
		int index = hediff.CurStageIndex;
		int? minIndex = disabler.minStageIndex;
		int? maxIndex = disabler.maxStageIndex;
		__result = (minIndex != null && minIndex > index) || (maxIndex != null && index > maxIndex);
	}
}
