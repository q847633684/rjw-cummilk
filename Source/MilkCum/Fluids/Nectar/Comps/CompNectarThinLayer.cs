using MilkCum.Core;
using MilkCum.Core.Settings;
using MilkCum.Fluids.Cum.Gathering;
using MilkCum.Fluids.Nectar.Common;
using RimWorld;
using UnityEngine;
using Verse;
using rjw;

namespace MilkCum.Fluids.Nectar.Comps;

/// <summary>
/// 妹汁兴奋薄层：<see cref="Wetness01"/> + 可选小缓冲 <see cref="BufferMl"/>。
/// 见 ADR-011 / ADR-012 / ADR-013。
/// </summary>
public class CompNectarThinLayer : ThingComp
{
	private float wetness01;
	private float bufferMl;

	public float Wetness01 => wetness01;
	public float BufferMl => bufferMl;

	public override void CompTickInterval(int delta)
	{
		if (!MilkCumSettings.Nectar_Enabled) return;
		if (parent is not Pawn pawn || pawn.Dead) return;
		if (!NectarUtility.HasGirlCumPart(pawn)) return;

		float days = delta / (float)GenDate.TicksPerDay;
		bool aroused = false;
		if (MilkCumSettings.Nectar_ArousalDriven)
			aroused = TickArousalRise(pawn, days);
		TickCycleBaseline(pawn, days);
		Decay(days, aroused);
		TrySeepage(pawn, delta);
		if (MilkCumSettings.Nectar_EnableBuffer && MilkCumSettings.Nectar_EnableGathering)
			TryFlushBufferToItem(pawn);
	}

	public override void PostExposeData()
	{
		base.PostExposeData();
		Scribe_Values.Look(ref wetness01, "EM.Nectar.Wetness01", 0f);
		Scribe_Values.Look(ref bufferMl, "EM.Nectar.BufferMl", 0f);
		wetness01 = Mathf.Clamp01(wetness01);
		bufferMl = Mathf.Max(0f, bufferMl);
	}

	public override string CompTipStringExtra()
	{
		if (!MilkCumSettings.Nectar_Enabled) return null;
		if (parent is not Pawn pawn || !NectarUtility.HasGirlCumPart(pawn)) return null;
		string tip = "EM.Nectar.WetnessTip".Translate(wetness01.ToStringPercent());
		if (MilkCumSettings.Nectar_EnableBuffer)
			tip += "\n" + "EM.Nectar.BufferTip".Translate(bufferMl.ToString("F1"), MilkCumSettings.Nectar_BufferCap.ToString("F0"));
		float floor = NectarUtility.GetCycleWetnessFloor(pawn);
		if (floor > 0.001f)
			tip += "\n" + "EM.Nectar.CycleFloorTip".Translate(floor.ToStringPercent());
		return tip;
	}

	public void AddWetness(float amount)
	{
		if (amount <= 0f) return;
		wetness01 = Mathf.Clamp01(wetness01 + amount);
	}

	public void SetWetness(float value) => wetness01 = Mathf.Clamp01(value);

	public void AddBuffer(float amount)
	{
		if (!MilkCumSettings.Nectar_EnableBuffer || amount <= 0f) return;
		bufferMl = Mathf.Min(MilkCumSettings.Nectar_BufferCap, bufferMl + amount);
	}

	/// <summary>扣缓冲并返回实际扣减量。</summary>
	public float TryDrainBuffer(float amount)
	{
		if (!MilkCumSettings.Nectar_EnableBuffer || amount <= 0f || bufferMl <= 0f) return 0f;
		float drained = Mathf.Min(bufferMl, amount);
		bufferMl -= drained;
		return drained;
	}

	/// <summary>缓冲满单位时在脚下生成收集物（ADR-013）。</summary>
	public void TryFlushBufferToItem(Pawn pawn)
	{
		if (!MilkCumSettings.Nectar_EnableBuffer || !MilkCumSettings.Nectar_EnableGathering) return;
		if (pawn?.MapHeld == null) return;
		FluidGatheringDef fgDef = GatheringUtility.LookupFluidGatheringDef(NectarUtility.GetGirlCumFluid());
		ThingDef thingDef = fgDef?.thingDef ?? MilkCumDefOf.Cumpilation_GirlCum;
		if (thingDef == null) return;
		float perUnit = fgDef != null ? fgDef.fluidRequiredForOneUnit : 20f;
		if (perUnit <= 0f) return;
		if (bufferMl < perUnit) return;

		bool multi = fgDef == null || fgDef.canProduceMoreThanOne;
		int count = multi ? Mathf.FloorToInt(bufferMl / perUnit) : 1;
		if (count <= 0) return;
		float cost = count * perUnit;
		bufferMl = Mathf.Max(0f, bufferMl - cost);

		Thing item = ThingMaker.MakeThing(thingDef);
		item.stackCount = count;
		GenPlace.TryPlaceThing(item, pawn.PositionHeld, pawn.MapHeld, ThingPlaceMode.Near);
		if (MilkCumSettings.Nectar_EnableDebugLogging)
			Log.Message($"[MilkCum.Nectar] {pawn.LabelShort} flushed {count}x {thingDef.defName}, buffer={bufferMl:F1}");
	}

	bool TickArousalRise(Pawn pawn, float days)
	{
		xxx.SexNeed cat = xxx.need_sex(pawn);
		bool aroused = cat == xxx.SexNeed.Horny || cat == xxx.SexNeed.Frustrated;
		if (!aroused) return false;
		if (wetness01 >= MilkCumSettings.Nectar_ArousalCap) return true;
		float rise = MilkCumSettings.Nectar_ArousalRisePerDay * days;
		wetness01 = Mathf.Min(MilkCumSettings.Nectar_ArousalCap, wetness01 + rise);
		return true;
	}

	/// <summary>周期地板：湿润低于地板时缓升贴近（非硬锁）。</summary>
	void TickCycleBaseline(Pawn pawn, float days)
	{
		float floor = NectarUtility.GetCycleWetnessFloor(pawn);
		if (floor <= 0f || wetness01 >= floor) return;
		float rise = MilkCumSettings.Nectar_ArousalRisePerDay * days * 0.75f;
		wetness01 = Mathf.Min(floor, wetness01 + rise);
	}

	void Decay(float days, bool aroused)
	{
		float rate = MilkCumSettings.Nectar_DecayPerDay;
		if (rate <= 0f) return;
		float floor = NectarUtility.GetCycleWetnessFloor(parent as Pawn);
		if (aroused)
		{
			float cap = Mathf.Max(MilkCumSettings.Nectar_ArousalCap, floor);
			if (wetness01 > cap)
				wetness01 = Mathf.Max(cap, wetness01 - rate * days);
			return;
		}
		wetness01 = Mathf.Max(floor, wetness01 - rate * days);
	}

	void TrySeepage(Pawn pawn, int delta)
	{
		if (!MilkCumSettings.Nectar_EnableSeepage) return;
		if (pawn.MapHeld == null) return;
		if (wetness01 < MilkCumSettings.Nectar_SeepMinWetness) return;
		int interval = Mathf.Max(250, MilkCumSettings.Nectar_SeepCheckTicks);
		if (!pawn.IsHashIntervalTick(interval, delta)) return;

		float chance = MilkCumSettings.Nectar_SeepChance * wetness01;
		if (!Rand.Chance(chance)) return;

		SexFluidDef fluid = NectarUtility.GetGirlCumFluid();
		ThingDef filth = fluid?.filth;
		if (filth == null) return;

		if (FilthMaker.TryMakeFilth(pawn.PositionHeld, pawn.MapHeld, filth, pawn.LabelIndefinite(), 1, FilthSourceFlags.Pawn))
		{
			FilthProducerRegistry.Record(pawn.MapHeld, pawn.PositionHeld, filth, pawn);
			wetness01 = Mathf.Max(0f, wetness01 - MilkCumSettings.Nectar_SeepWetnessCost);
			TryDrainBuffer(MilkCumSettings.Nectar_SeepWetnessCost * 8f);
			if (MilkCumSettings.Nectar_EnableDebugLogging)
				Log.Message($"[MilkCum.Nectar] {pawn.LabelShort} seepage wetness={wetness01:F3} buffer={bufferMl:F1}");
		}
	}
}
