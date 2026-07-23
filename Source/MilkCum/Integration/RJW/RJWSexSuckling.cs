using HarmonyLib;
using MilkCum.Core;
using MilkCum.Core.Settings;
using MilkCum.Fluids.Lactation.Helpers;
using rjw;
using UnityEngine;
using Verse;

namespace MilkCum.RJW;

/// <summary>
/// 性交过程中吸奶：挂 <see cref="JobDriver_Sex.SexTick"/> 节流调用，复用池 Drain/刺激；不新开吸奶 Job。
/// 事件心情经 <see cref="MilkingMoodHelper.TryApplySexSucklingMood"/>（冷却），勿跟 SexTick 同频。
/// 见 记忆库/docs/待办清单「性交时吸奶」、design/性交时吸奶.md。
/// </summary>
public static class RJWSexSuckling
{
	/// <summary>尝试让 <paramref name="suckler"/> 从 <paramref name="feeder"/> 吸一口（已含权限/节流外的门控）。</summary>
	public static bool TrySucklePair(Pawn suckler, Pawn feeder, float amountScale, bool orgasmBurst)
	{
		if (!MilkCumSettings.rjwSexSucklingEnabled || !ModIntegrationGates.RjwModActive)
			return false;
		if (suckler == null || feeder == null || suckler == feeder || suckler.Dead || feeder.Dead)
			return false;
		if (!feeder.IsLactating())
			return false;
		if (MilkCumSettings.rjwSexSucklingRequirePermission && !feeder.AllowedToBreastFeed(suckler))
			return false;

		float scale = Mathf.Clamp(amountScale, 0.05f, 1f);
		if (orgasmBurst)
			scale *= Mathf.Clamp(MilkCumSettings.rjwSexSucklingOrgasmScale, 0.5f, 3f);

		// delta≈interval：把「每 interval tick 吸一次」折成等价流速；高潮突发用较短等效窗
		int equivDelta = orgasmBurst
			? Mathf.Max(1, MilkCumSettings.rjwSexSucklingIntervalTicks / 2)
			: Mathf.Max(1, MilkCumSettings.rjwSexSucklingIntervalTicks);

		if (!ChildcareHelper.TrySuckleDuringSex(suckler, feeder, equivDelta, scale))
			return false;
		// 不走 breastfedAmount；Lust 只加 Need，不写 LastNursedTick（见 OnSexSuckle）
		RJWLustIntegration.OnSexSuckle(feeder, suckler);
		// 事件心情节流：首次成功吸/冷却后写一次，勿跟 SexTick 同频刷
		MilkingMoodHelper.TryApplySexSucklingMood(suckler, feeder);
		return true;
	}

	public static void TryBothDirections(Pawn a, Pawn b, float amountScale, bool orgasmBurst)
	{
		if (a == null || b == null) return;
		TrySucklePair(b, a, amountScale, orgasmBurst);
		TrySucklePair(a, b, amountScale, orgasmBurst);
	}

	public static bool PassesSexTypeFilter(JobDriver_Sex driver)
	{
		if (!MilkCumSettings.rjwSexSucklingOnlyBreastRelated) return true;
		if (driver?.Sexprops == null) return false;
		switch (driver.Sexprops.sexType)
		{
			case xxx.rjwSextype.Boobjob:
			case xxx.rjwSextype.Oral:
			case xxx.rjwSextype.Cunnilingus:
			case xxx.rjwSextype.Sixtynine:
			case xxx.rjwSextype.Fellatio:
				return true;
			default:
				return false;
		}
	}

	public static bool IsThrottleTick(Pawn pawn)
	{
		int interval = Mathf.Clamp(MilkCumSettings.rjwSexSucklingIntervalTicks, 10, 300);
		int id = pawn?.thingIDNumber ?? 0;
		return (Find.TickManager.TicksGame + id) % interval == 0;
	}
}

[HarmonyPatch(typeof(JobDriver_Sex), nameof(JobDriver_Sex.SexTick))]
public static class Patch_JobDriver_Sex_SexTick_SexSuckling
{
	[HarmonyPostfix]
	public static void Postfix(JobDriver_Sex __instance, Pawn pawn, Thing target)
	{
		if (!MilkCumSettings.rjwSexSucklingEnabled || !ModIntegrationGates.RjwModActive) return;
		if (pawn == null || target is not Pawn partner) return;
		if (!RJWSexSuckling.PassesSexTypeFilter(__instance)) return;
		if (!RJWSexSuckling.IsThrottleTick(pawn)) return;

		RJWSexSuckling.TryBothDirections(pawn, partner, MilkCumSettings.rjwSexSucklingAmountScale, orgasmBurst: false);
	}
}

[HarmonyPatch(typeof(JobDriver_Sex), nameof(JobDriver_Sex.Orgasm))]
public static class Patch_JobDriver_Sex_Orgasm_SexSuckling
{
	/// <summary>Prefix 记录是否即将真实高潮；Postfix 时 sex_ticks 可能已被 SetupOrgasmTicks 抬高，不能再读。</summary>
	[HarmonyPrefix]
	public static void Prefix(JobDriver_Sex __instance, out bool __state)
	{
		__state = __instance != null && __instance.sex_ticks <= __instance.orgasmstick;
	}

	[HarmonyPostfix]
	public static void Postfix(JobDriver_Sex __instance, bool __state)
	{
		if (!__state) return;
		if (!MilkCumSettings.rjwSexSucklingEnabled || !MilkCumSettings.rjwSexSucklingOnOrgasmBonus) return;
		if (!ModIntegrationGates.RjwModActive || __instance == null) return;
		if (!RJWSexSuckling.PassesSexTypeFilter(__instance)) return;

		Pawn pawn = __instance.pawn;
		Pawn partner = __instance.Partner;
		if (pawn == null || partner == null) return;

		RJWSexSuckling.TryBothDirections(pawn, partner, MilkCumSettings.rjwSexSucklingAmountScale, orgasmBurst: true);
	}
}
