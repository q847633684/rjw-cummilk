using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using MilkCum.CattleConditioning.Ideo;
using MilkCum.Core.Settings;
using RimWorld;
using Verse;

namespace MilkCum.CattleConditioning.Harmony;

/// <summary>HC <c>Need_Food_FoodFallPerTickAssumingCategory_Patch</c> 等价：专员 <see cref="RoleEffect_MC_CattleHungerRateFactor"/> 乘算饥饿下降。总闸关闭时因子恒 1。</summary>
[HarmonyPatch(typeof(Need_Food), "FoodFallPerTickAssumingCategory")]
internal static class Patch_NeedFood_MC_CattleRoleHunger
{
	[HarmonyTranspiler]
	public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> insts)
	{
		var instructions = new List<CodeInstruction>(insts);
		for (int i = 0; i < instructions.Count; i++)
		{
			if (instructions[i].opcode == OpCodes.Ret)
			{
				yield return new CodeInstruction(OpCodes.Ldarg_0);
				yield return new CodeInstruction(OpCodes.Ldfld, AccessTools.Field(typeof(Need), "pawn"));
				yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Patch_NeedFood_MC_CattleRoleHunger), nameof(Factor)));
				yield return new CodeInstruction(OpCodes.Mul);
			}

			yield return instructions[i];
		}
	}

	public static float Factor(Pawn p)
	{
		if (!MilkCumSettings.cattleConditioningSystemEnabled)
			return 1f;
		Precept_Role role = p?.Ideo?.GetRole(p);
		if (role?.def.roleEffects == null)
			return 1f;
		foreach (RoleEffect re in role.def.roleEffects)
		{
			if (re is RoleEffect_MC_CattleHungerRateFactor cattle)
				return cattle.factor;
		}

		return 1f;
	}
}
