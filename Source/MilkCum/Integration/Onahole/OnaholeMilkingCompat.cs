using System;
using System.Reflection;
using HarmonyLib;
using MilkCum.CattleConditioning;
using MilkCum.Core.Settings;
using MilkCum.Fluids.Lactation.Helpers;
using MilkCum.Fluids.Shared.Comps;
using MilkCum.Integration;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Integration.Onahole;

/// <summary>
/// Optional compatibility for RimJobWorld Onahole Extension:
/// - keep Lactating charge synced after machine tick
/// - mark produced milk with producer metadata
/// - emit MC machine-milking social/history hook on stored human milk
/// <para>
/// 扣池主权仍归 Onahole；本类只做 Charge 同步 / 产出元数据 / 畜化社交，不调用
/// <see cref="EqualMilkLactationApi.TryDrainPoolForConsume"/>。
/// Apply 与调试「可选模组」列表均经 <see cref="ModIntegrationGates.OnaholeActive"/>。
/// </para>
/// </summary>
internal static class OnaholeMilkingCompat
{
	public static void ApplyIfPossible(HarmonyLib.Harmony harmony)
	{
		if (harmony == null || !ModIntegrationGates.OnaholeActive)
		{
			Log.Message("[MilkCum][OnaholeCompat] Skipped: Onahole mod not active.");
			return;
		}

		bool anyPatched = false;

		Type milkingCompType = AccessTools.TypeByName("RJW_Onahole.Hediffs.HediffComp_MilkingMachine");
		if (milkingCompType == null)
		{
			Log.Warning("[MilkCum][OnaholeCompat] Target type not found: RJW_Onahole.Hediffs.HediffComp_MilkingMachine");
		}
		else
		{
			MethodInfo doEffects = AccessTools.Method(milkingCompType, "DoEffects");
			if (doEffects == null)
			{
				Log.Warning("[MilkCum][OnaholeCompat] Target not found: HediffComp_MilkingMachine.DoEffects");
			}
			else
			{
				harmony.Patch(doEffects, postfix: new HarmonyMethod(typeof(OnaholeMilkingCompat), nameof(DoEffects_Postfix)));
				Log.Message("[MilkCum][OnaholeCompat] Patched HediffComp_MilkingMachine.DoEffects.");
				anyPatched = true;
			}
		}

		Type bedType = AccessTools.TypeByName("RJW_Onahole.Building_OnaholeBed");
		if (bedType == null)
		{
			Log.Warning("[MilkCum][OnaholeCompat] Target type not found: RJW_Onahole.Building_OnaholeBed");
		}
		else
		{
			MethodInfo tryStore = AccessTools.Method(bedType, "TryStore", new[] { typeof(Thing) });
			if (tryStore == null)
			{
				Log.Warning("[MilkCum][OnaholeCompat] Target not found: Building_OnaholeBed.TryStore(Thing)");
			}
			else
			{
				harmony.Patch(tryStore, postfix: new HarmonyMethod(typeof(OnaholeMilkingCompat), nameof(TryStore_Postfix)));
				Log.Message("[MilkCum][OnaholeCompat] Patched Building_OnaholeBed.TryStore(Thing).");
				anyPatched = true;
			}
		}

		if (!anyPatched)
		{
			Log.Warning("[MilkCum][OnaholeCompat] No patches applied; Onahole API shape may have changed.");
		}
	}

	private static void DoEffects_Postfix(object __instance)
	{
		Pawn pawn = Traverse.Create(__instance).Property("Pawn").GetValue<Pawn>();
		if (pawn == null)
		{
			return;
		}

		// 扣池仍归 Onahole；此处仅经公开 API 同步 Charge（不 Drain）。
		EqualMilkLactationApi.SyncLactatingChargeFromPool(pawn);
	}

	private static void TryStore_Postfix(object __instance, Thing thing, bool __result)
	{
		if (!__result || thing == null)
		{
			return;
		}

		Pawn pawn = Traverse.Create(__instance).Property("Pawn").GetValue<Pawn>();
		if (pawn == null || !pawn.RaceProps.Humanlike)
		{
			return;
		}

		// 扣池主权仍归 Onahole；无机器挤权限时不写社交/心情（无法在此后缀拦停对方 Drain）。
		if (!MilkPermissionExtensions.IsAllowedUnattendedMachineMilking(pawn))
		{
			return;
		}

		ThingDef milkDef = pawn.MilkDef();
		if (milkDef == null || thing.def != milkDef)
		{
			return;
		}

		CompShowProducer comp = thing.TryGetComp<CompShowProducer>();
		if (comp != null && comp.producer == null)
		{
			comp.producer = pawn;
			comp.producerKind = pawn.kindDef;
		}

		if (MilkCumSettings.cattleConditioningSystemEnabled && MilkCumSettings.cattleConditioningMachineMilkSocial)
		{
			// 池单位≈瓶数；Onahole 扣池在外部，此处按产出量推进畜化（不二次扣池）。
			CattleConditioningUtility.NotifyPoolDrained(pawn, Mathf.Max(1f, thing.stackCount));
			McHandMilkingSocial.NotifyAfterMachineMilking(null, pawn);
		}
		else
		{
			// 畜化关：仍写 EM 被挤者/旁观（doer 未知 → Forced）。
			MilkCum.Fluids.Lactation.Helpers.MilkingMoodHelper.ApplyEmMilkingEventMoods(pawn, null);
		}
	}
}
