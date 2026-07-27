using Verse;

namespace MilkCum.Core.Settings;

/// <summary>`MilkCumSettings` 妹汁配置。见 ADR-011 / ADR-012 / ADR-013。</summary>
internal partial class MilkCumSettings
{
	public static bool Nectar_Enabled = true;
	public static bool Nectar_ArousalDriven = true;
	public static float Nectar_DecayPerDay = 0.8f;
	public static float Nectar_SexRisePerTick = 0.0015f;
	public static float Nectar_OrgasmBurst = 0.08f;
	public static float Nectar_ArousalRisePerDay = 0.35f;
	public static float Nectar_ArousalCap = 0.35f;
	public static float Nectar_DryFluidMult = 0.85f;
	public static float Nectar_WetFluidMult = 1.40f;
	public static bool Nectar_EnableFluidScaling = true;
	public static bool Nectar_EnableFilthScaling = true;
	public static bool Nectar_EnableDebugLogging = false;

	// P1
	public static bool Nectar_EnableThoughts = true;
	public static float Nectar_DryThoughtThreshold = 0.25f;
	public static float Nectar_WetThoughtThreshold = 0.55f;
	public static bool Nectar_EnableSeepage = true;
	public static int Nectar_SeepCheckTicks = 2500;
	public static float Nectar_SeepMinWetness = 0.55f;
	public static float Nectar_SeepChance = 0.18f;
	public static float Nectar_SeepWetnessCost = 0.04f;

	// P2（ADR-013）
	/// <summary>可选小缓冲（默认关）。</summary>
	public static bool Nectar_EnableBuffer = false;
	public static float Nectar_BufferCap = 60f;
	public static float Nectar_BufferSexRisePerTick = 0.02f;
	/// <summary>高潮时按 GirlCum FluidAmount 入缓冲的比例。</summary>
	public static float Nectar_BufferOrgasmFraction = 0.35f;
	/// <summary>缓冲满单位时生成收集物。</summary>
	public static bool Nectar_EnableGathering = true;
	/// <summary>月经阶段湿润地板（失败 skip）。</summary>
	public static bool Nectar_EnableCycleBaseline = true;
	public static float Nectar_CycleBaselineMult = 1f;

	private static void ExposeNectarData()
	{
		Scribe_Values.Look(ref Nectar_Enabled, "MC2.EM.Nectar.Enabled", true);
		Scribe_Values.Look(ref Nectar_ArousalDriven, "MC2.EM.Nectar.ArousalDriven", true);
		Scribe_Values.Look(ref Nectar_DecayPerDay, "MC2.EM.Nectar.DecayPerDay", 0.8f);
		Scribe_Values.Look(ref Nectar_SexRisePerTick, "MC2.EM.Nectar.SexRisePerTick", 0.0015f);
		Scribe_Values.Look(ref Nectar_OrgasmBurst, "MC2.EM.Nectar.OrgasmBurst", 0.08f);
		Scribe_Values.Look(ref Nectar_ArousalRisePerDay, "MC2.EM.Nectar.ArousalRisePerDay", 0.35f);
		Scribe_Values.Look(ref Nectar_ArousalCap, "MC2.EM.Nectar.ArousalCap", 0.35f);
		Scribe_Values.Look(ref Nectar_DryFluidMult, "MC2.EM.Nectar.DryFluidMult", 0.85f);
		Scribe_Values.Look(ref Nectar_WetFluidMult, "MC2.EM.Nectar.WetFluidMult", 1.40f);
		Scribe_Values.Look(ref Nectar_EnableFluidScaling, "MC2.EM.Nectar.EnableFluidScaling", true);
		Scribe_Values.Look(ref Nectar_EnableFilthScaling, "MC2.EM.Nectar.EnableFilthScaling", true);
		Scribe_Values.Look(ref Nectar_EnableDebugLogging, "MC2.EM.Nectar.EnableDebugLogging", false);
		Scribe_Values.Look(ref Nectar_EnableThoughts, "MC2.EM.Nectar.EnableThoughts", true);
		Scribe_Values.Look(ref Nectar_DryThoughtThreshold, "MC2.EM.Nectar.DryThoughtThreshold", 0.25f);
		Scribe_Values.Look(ref Nectar_WetThoughtThreshold, "MC2.EM.Nectar.WetThoughtThreshold", 0.55f);
		Scribe_Values.Look(ref Nectar_EnableSeepage, "MC2.EM.Nectar.EnableSeepage", true);
		Scribe_Values.Look(ref Nectar_SeepCheckTicks, "MC2.EM.Nectar.SeepCheckTicks", 2500);
		Scribe_Values.Look(ref Nectar_SeepMinWetness, "MC2.EM.Nectar.SeepMinWetness", 0.55f);
		Scribe_Values.Look(ref Nectar_SeepChance, "MC2.EM.Nectar.SeepChance", 0.18f);
		Scribe_Values.Look(ref Nectar_SeepWetnessCost, "MC2.EM.Nectar.SeepWetnessCost", 0.04f);
		Scribe_Values.Look(ref Nectar_EnableBuffer, "MC2.EM.Nectar.EnableBuffer", false);
		Scribe_Values.Look(ref Nectar_BufferCap, "MC2.EM.Nectar.BufferCap", 60f);
		Scribe_Values.Look(ref Nectar_BufferSexRisePerTick, "MC2.EM.Nectar.BufferSexRisePerTick", 0.02f);
		Scribe_Values.Look(ref Nectar_BufferOrgasmFraction, "MC2.EM.Nectar.BufferOrgasmFraction", 0.35f);
		Scribe_Values.Look(ref Nectar_EnableGathering, "MC2.EM.Nectar.EnableGathering", true);
		Scribe_Values.Look(ref Nectar_EnableCycleBaseline, "MC2.EM.Nectar.EnableCycleBaseline", true);
		Scribe_Values.Look(ref Nectar_CycleBaselineMult, "MC2.EM.Nectar.CycleBaselineMult", 1f);
	}
}
