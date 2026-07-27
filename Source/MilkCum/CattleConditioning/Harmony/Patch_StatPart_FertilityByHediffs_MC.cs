using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using MilkCum.Core;
using MilkCum.Core.Settings;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.CattleConditioning.Harmony;

/// <summary>Human Cattle 同源 Transpiler：<see cref="StatPart_FertilityByHediffs"/> 按 <see cref="MC_LactationFertilityFactorMax"/> 钳制泌乳 fertility 因子；无畜化时返回原值（修正 HC 原版对无畜化返回 0 的副作用）。</summary>
[HarmonyPatch(typeof(StatPart_FertilityByHediffs), "Factor")]
internal static class Patch_StatPart_FertilityByHediffs_MC
{
	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> insts)
	{
		var instructions = new List<CodeInstruction>(insts);
		for (int i = 0; i < instructions.Count; i++)
		{
			yield return instructions[i];
			const int num = 0;
			const int num2 = 1;
			if (i > num && i < instructions.Count + num2
				&& instructions[i - num].opcode == OpCodes.Ldfld
				&& (FieldInfo)instructions[i - num].operand == AccessTools.Field(typeof(HediffStage), nameof(HediffStage.fertilityFactor))
				&& instructions[i - num + num2].opcode == OpCodes.Mul)
			{
				yield return new CodeInstruction(OpCodes.Ldarg_0);
				yield return new CodeInstruction(OpCodes.Ldloc_2);
				yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Patch_StatPart_FertilityByHediffs_MC), nameof(MinimumFactor)));
			}
		}
	}

	public static float MinimumFactor(float val, Pawn pawn, Hediff hediff)
	{
		if (!MilkCumSettings.cattleConditioningSystemEnabled || hediff?.def != HediffDefOf.Lactating)
			return val;
		Hediff cattle = pawn?.health?.hediffSet?.GetFirstHediffOfDef(MilkCumDefOf.MC_CattleConditioning);
		if (cattle == null)
			return val;
		var ext = cattle.def.GetModExtension<MC_LactationFertilityFactorMax>();
		if (ext?.stages == null || ext.stages.Count == 0)
			return val;
		float? minVal = ext.stages.Where(maxRule => cattle.CurStageIndex == maxRule.stage - 1).Select(s => (float?)s.max).FirstOrDefault();
		minVal ??= ext.stages.Last().max;
		return Mathf.Max(val, minVal.GetValueOrDefault());
	}
}
