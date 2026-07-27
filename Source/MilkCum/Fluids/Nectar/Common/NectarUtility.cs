using System.Collections.Generic;
using MilkCum.Core.Settings;
using MilkCum.Fluids.Cum.Common;
using MilkCum.Fluids.Nectar.Comps;
using MilkCum.Integration;
using RimWorld;
using rjw;
using UnityEngine;
using Verse;

namespace MilkCum.Fluids.Nectar.Common;

/// <summary>妹汁薄层工具。见 ADR-011 / ADR-012 / ADR-013。</summary>
public static class NectarUtility
{
	public const string GirlCumDefName = "GirlCum";

	static SexFluidDef cachedGirlCum;

	public static SexFluidDef GetGirlCumFluid()
	{
		if (cachedGirlCum == null)
			cachedGirlCum = DefDatabase<SexFluidDef>.GetNamedSilentFail(GirlCumDefName);
		return cachedGirlCum;
	}

	public static bool IsGirlCumFluid(SexFluidDef fluid) =>
		fluid != null && (fluid == GetGirlCumFluid() || fluid.defName == GirlCumDefName);

	public static bool IsGirlCumPart(HediffComp_SexPart part) =>
		part != null && IsGirlCumFluid(part.Fluid);

	public static bool HasGirlCumPart(Pawn pawn)
	{
		if (pawn?.health?.hediffSet == null) return false;
		List<Hediff> genitals = pawn.GetGenitalsList();
		if (genitals == null || genitals.Count == 0) return false;
		for (int i = 0; i < genitals.Count; i++)
		{
			if (genitals[i] is ISexPartHediff sex && IsGirlCumFluid(sex.GetPartComp()?.Fluid))
				return true;
		}
		return false;
	}

	public static float GetWetness01(Pawn pawn)
	{
		if (pawn == null || !MilkCumSettings.Nectar_Enabled) return 0f;
		CompNectarThinLayer comp = pawn.TryGetComp<CompNectarThinLayer>();
		return comp?.Wetness01 ?? 0f;
	}

	public static CompNectarThinLayer EnsureComp(Pawn pawn)
	{
		if (pawn == null || !MilkCumSettings.Nectar_Enabled) return null;
		if (!HasGirlCumPart(pawn)) return null;
		return pawn.CompNectarThinLayer();
	}

	public static float GetFluidScale(Pawn pawn, HediffComp_SexPart part)
	{
		if (!MilkCumSettings.Nectar_Enabled || pawn == null || !IsGirlCumPart(part))
			return 1f;
		CompNectarThinLayer comp = EnsureComp(pawn);
		float w = comp?.Wetness01 ?? 0f;
		return Mathf.Lerp(MilkCumSettings.Nectar_DryFluidMult, MilkCumSettings.Nectar_WetFluidMult, w);
	}

	/// <summary>
	/// 月经阶段湿润地板（0～1）；未装月经 / 反射失败 / 关闭设置 → 0。
	/// 阶段名与泌乳进水 <c>RjwCouplingInflowHeuristics.StageInflowFactor</c> 同源。见 ADR-013。
	/// </summary>
	public static float GetCycleWetnessFloor(Pawn pawn)
	{
		if (!MilkCumSettings.Nectar_Enabled || !MilkCumSettings.Nectar_EnableCycleBaseline)
			return 0f;
		if (pawn == null || !ModIntegrationGates.RjwMenstruationPackActive)
			return 0f;
		if (!RjwMenstruationCoreReflection.TryGetVisibleStageName(pawn, out string stage))
			return 0f;

		// 绝对地板（妹汁）；泌乳侧用相对乘数 StageInflowFactor，勿混用数值语义
		float floor = stage switch
		{
			"Ovulatory" => 0.28f,
			"Follicular" => 0.12f,
			"Pregnant" => 0.18f,
			"Luteal" => 0.06f,
			"Recover" => 0.04f,
			"Bleeding" => 0.02f,
			"Anestrus" or "Infertile" or "None" => 0f,
			_ => 0f
		};
		return Mathf.Clamp(floor * MilkCumSettings.Nectar_CycleBaselineMult, 0f, 0.5f);
	}

	public static void NotifySexTick(Pawn pawn)
	{
		if (!MilkCumSettings.Nectar_Enabled || pawn == null || pawn.Dead) return;
		if (!HasGirlCumPart(pawn)) return;
		CompNectarThinLayer comp = pawn.CompNectarThinLayer();
		comp.AddWetness(MilkCumSettings.Nectar_SexRisePerTick);
		if (MilkCumSettings.Nectar_EnableBuffer)
			comp.AddBuffer(MilkCumSettings.Nectar_BufferSexRisePerTick * (0.25f + 0.75f * comp.Wetness01));
	}

	public static void NotifyOrgasm(Pawn pawn)
	{
		if (!MilkCumSettings.Nectar_Enabled || pawn == null || pawn.Dead) return;
		if (!HasGirlCumPart(pawn)) return;
		CompNectarThinLayer comp = pawn.CompNectarThinLayer();
		comp.AddWetness(MilkCumSettings.Nectar_OrgasmBurst);
		if (MilkCumSettings.Nectar_EnableBuffer)
		{
			float add = SumGirlCumFluidAmount(pawn) * MilkCumSettings.Nectar_BufferOrgasmFraction;
			comp.AddBuffer(add);
			comp.TryFlushBufferToItem(pawn);
		}
		LogIfDebug(pawn, "Orgasm");
	}

	public static float SumGirlCumFluidAmount(Pawn pawn)
	{
		if (pawn?.health?.hediffSet == null) return 0f;
		List<Hediff> genitals = pawn.GetGenitalsList();
		if (genitals == null) return 0f;
		float sum = 0f;
		for (int i = 0; i < genitals.Count; i++)
		{
			if (genitals[i] is not ISexPartHediff sex) continue;
			HediffComp_SexPart part = sex.GetPartComp();
			if (!IsGirlCumPart(part)) continue;
			sum += part.GetFluidAmount();
		}
		return sum;
	}

	static void LogIfDebug(Pawn pawn, string reason)
	{
		if (!MilkCumSettings.Nectar_EnableDebugLogging) return;
		CompNectarThinLayer comp = pawn.TryGetComp<CompNectarThinLayer>();
		Log.Message($"[MilkCum.Nectar] {pawn.LabelShort} {reason} wetness={comp?.Wetness01:F3} buffer={comp?.BufferMl:F1}");
	}
}
