using HarmonyLib;
using MilkCum.Core.Settings;
using MilkCum.Fluids.Nectar.Common;
using rjw;
using Verse;

namespace MilkCum.Fluids.Nectar.Harmony;

/// <summary>妹汁 P0：性交驱动湿润，并缩放 RJW GirlCum 瞬时产液/filth。见 ADR-011。</summary>
[HarmonyPatch(typeof(JobDriver_Sex), nameof(JobDriver_Sex.SexTick))]
public static class Patch_JobDriver_Sex_SexTick_Nectar
{
	[HarmonyPostfix]
	public static void Postfix(Pawn pawn, Thing target)
	{
		NectarUtility.NotifySexTick(pawn);
		if (target is Pawn partner)
			NectarUtility.NotifySexTick(partner);
	}
}

[HarmonyPatch(typeof(JobDriver_Sex), nameof(JobDriver_Sex.Orgasm))]
public static class Patch_JobDriver_Sex_Orgasm_Nectar
{
	/// <summary>Prefix：在 CumFilthGenerator / TransferFluids 之前抬湿润，使缩放生效。</summary>
	[HarmonyPrefix]
	public static void Prefix(JobDriver_Sex __instance)
	{
		if (__instance == null || __instance.sex_ticks > __instance.orgasmstick) return;
		NectarUtility.NotifyOrgasm(__instance.pawn);
	}
}

[HarmonyPatch(typeof(HediffComp_SexPart), nameof(HediffComp_SexPart.GetFluidAmount))]
public static class Patch_GetFluidAmount_NectarScale
{
	[HarmonyPostfix]
	public static void Postfix(HediffComp_SexPart __instance, ref float __result)
	{
		if (!MilkCumSettings.Nectar_Enabled || !MilkCumSettings.Nectar_EnableFluidScaling) return;
		if (__instance?.Pawn == null || !NectarUtility.IsGirlCumPart(__instance)) return;
		__result *= NectarUtility.GetFluidScale(__instance.Pawn, __instance);
	}
}

[HarmonyPatch(typeof(SexUtility), nameof(SexUtility.GetPartFilthAmount))]
public static class Patch_GetPartFilthAmount_NectarScale
{
	[HarmonyPostfix]
	public static void Postfix(HediffComp_SexPart part, ref float __result)
	{
		if (!MilkCumSettings.Nectar_Enabled || !MilkCumSettings.Nectar_EnableFilthScaling) return;
		if (part?.Pawn == null || !NectarUtility.IsGirlCumPart(part)) return;
		__result *= NectarUtility.GetFluidScale(part.Pawn, part);
	}
}

[HarmonyPatch(typeof(HediffComp_SexPart), "get_CompTipStringExtra")]
public static class Patch_HediffComp_SexPart_Tip_Nectar
{
	[HarmonyPostfix]
	public static void Postfix(HediffComp_SexPart __instance, ref string __result)
	{
		if (!MilkCumSettings.Nectar_Enabled) return;
		if (__instance?.Pawn == null || !NectarUtility.IsGirlCumPart(__instance)) return;
		var comp = NectarUtility.EnsureComp(__instance.Pawn);
		if (comp == null) return;
		string tip = comp.CompTipStringExtra();
		if (tip.NullOrEmpty()) return;
		if (__result.NullOrEmpty())
			__result = tip;
		else
			__result = __result.TrimEnd() + "\n" + tip;
	}
}
