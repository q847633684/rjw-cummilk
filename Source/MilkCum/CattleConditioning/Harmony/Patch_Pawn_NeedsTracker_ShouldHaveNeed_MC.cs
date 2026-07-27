using HarmonyLib;
using MilkCum.Core;
using MilkCum.Core.Settings;
using RimWorld;
using Verse;

namespace MilkCum.CattleConditioning.Harmony;

/// <summary>对齐 HC <c>Pawn_NeedsTracker_ShouldHaveNeed_Patch</c>：仅在戒律匹配时启用人奶/哺乳安抚条。总闸关闭时强制 false（见 记忆库/design/代码审阅-畜化调教-2026-07）。</summary>
[HarmonyPatch(typeof(Pawn_NeedsTracker), "ShouldHaveNeed")]
internal static class Patch_Pawn_NeedsTracker_ShouldHaveNeed_MC
{
	[HarmonyPostfix]
	public static void Postfix(ref bool __result, Pawn_NeedsTracker __instance, NeedDef nd)
	{
		if (MilkCumDefOf.MC_Need_HumanMilkProduct == null || MilkCumDefOf.MC_Need_NursingComfort == null)
			return;
		if (nd != MilkCumDefOf.MC_Need_HumanMilkProduct && nd != MilkCumDefOf.MC_Need_NursingComfort)
			return;
		if (!MilkCumSettings.cattleConditioningSystemEnabled)
		{
			__result = false;
			return;
		}

		Pawn pawn = Traverse.Create(__instance).Field("pawn").GetValue<Pawn>();
		if (pawn == null)
		{
			__result = false;
			return;
		}

		if (nd == MilkCumDefOf.MC_Need_HumanMilkProduct)
		{
			__result = ShouldHaveHumanMilkProductNeed(pawn);
			return;
		}

		__result = ShouldHaveNursingComfortNeed(pawn);
	}

	private static bool ShouldHaveHumanMilkProductNeed(Pawn pawn)
	{
		if (pawn.needs?.food == null)
			return false;
		RimWorld.Ideo ideo = pawn.Ideo;
		if (ideo == null)
			return false;
		bool wants = ideo.HasPrecept(MilkCumDefOf.MC_HumanMilkConsumption_Desired) || ideo.HasPrecept(MilkCumDefOf.MC_HumanMilkConsumption_DesiredStrict);
		if (!wants)
			return false;
		if (pawn.health?.hediffSet != null && pawn.health.hediffSet.HasHediff(HediffDefOf.Lactating))
		{
			if (MilkCumDefOf.MC_AdultNursingSocial_Positive != null && !ideo.HasPrecept(MilkCumDefOf.MC_AdultNursingSocial_Positive))
				return false;
		}

		return true;
	}

	private static bool ShouldHaveNursingComfortNeed(Pawn pawn)
	{
		if (MilkCumDefOf.Unweaned != null && pawn.health?.hediffSet != null && pawn.health.hediffSet.HasHediff(MilkCumDefOf.Unweaned))
			return true;
		RimWorld.Ideo ideo = pawn.Ideo;
		if (ideo == null || MilkCumDefOf.MC_NursingComfort_Desired == null)
			return false;
		if (!ideo.HasPrecept(MilkCumDefOf.MC_NursingComfort_Desired))
			return false;
		// 成人：须同时有「成人哺乳正面」戒律，否则有 Need 无自主满足手段（JobGiver/菜单仍可用，但不强制挂条）。
		if (pawn.DevelopmentalStage == DevelopmentalStage.Adult)
		{
			if (MilkCumDefOf.MC_AdultNursingSocial_Positive == null || !ideo.HasPrecept(MilkCumDefOf.MC_AdultNursingSocial_Positive))
				return false;
		}
		else if (pawn.health?.hediffSet != null && pawn.health.hediffSet.HasHediff(HediffDefOf.Lactating))
		{
			if (MilkCumDefOf.MC_AdultNursingSocial_Positive != null && !ideo.HasPrecept(MilkCumDefOf.MC_AdultNursingSocial_Positive))
				return false;
		}

		return true;
	}
}
