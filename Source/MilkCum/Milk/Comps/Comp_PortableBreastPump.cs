using System.Collections.Generic;
using MilkCum.Core;
using MilkCum.Milk.Helpers;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Comps;

/// <summary>
/// 穿戴慢抽：DrainForConsume → 缓冲 → 满 1 单位装瓶进背包。
/// 不走 Gathered（避免心情/适应轰炸）。见 记忆库/逻辑.md §12.10。
/// </summary>
public class Comp_PortableBreastPump : ThingComp
{
	CompProperties_PortableBreastPump Props => (CompProperties_PortableBreastPump)props;

	bool autoPump = true;
	float storedMilk;
	/// <summary>本缓冲周期内抽到的最差质量（跨 RareTick / 胸对取 min）；&lt;0 未取样。</summary>
	float bufferedMilkQuality = -1f;
	bool bufferedIsColostrum;
	readonly List<string> drainedKeys = new();

	public override void PostExposeData()
	{
		base.PostExposeData();
		Scribe_Values.Look(ref autoPump, "EM.PortablePumpAuto", true);
		Scribe_Values.Look(ref storedMilk, "EM.PortablePumpStored", 0f);
		Scribe_Values.Look(ref bufferedMilkQuality, "EM.PortablePumpQuality", -1f);
		Scribe_Values.Look(ref bufferedIsColostrum, "EM.PortablePumpColostrum", false);
	}

	public override void CompTickRare()
	{
		base.CompTickRare();
		if (!autoPump) return;
		if (parent is not Apparel apparel) return;
		Pawn wearer = apparel.Wearer;
		if (wearer == null || wearer.Dead || wearer.Downed || !wearer.Spawned) return;
		if (!wearer.IsLactating()) return;

		CompEquallyMilkable eq = wearer.CompEquallyMilkable();
		if (eq == null || eq.Fullness < Props.minFullness) return;

		float hours = GenTicks.TickRareInterval / (float)GenDate.TicksPerHour;
		float health = Mathf.Clamp(wearer.HealthScale, 0.25f, 1f);
		float want = Mathf.Max(0f, Props.unitsPerHour) * hours * health;
		if (want <= 0f) return;

		drainedKeys.Clear();
		float drained = eq.DrainForConsume(want, drainedKeys);
		if (drained <= 0f) return;

		storedMilk += drained;
		AccumulateBufferedQuality(MilkQualityHelper.QualityForGather(wearer, drainedKeys));
		if (LactationPhysiologyHelper.IsInColostrumPeriod(eq))
			bufferedIsColostrum = true;
		// 相对整池容量，避免 RareTick 微量 drained/want≡1 误清空 undrainedDayAccum
		float drainRatioVsPool = drained / Mathf.Max(0.01f, eq.maxFullness);
		LactationPhysiologyHelper.NotifyGatherIntensity(eq, MilkingIntensityMode.Gentle, drainRatioVsPool);

		var lact = wearer.LactatingHediffWithComps();
		lact?.OnGatheredLetdownByKeys(drainedKeys, Props.letdownMult);
		lact?.TryGetComp<HediffComp_EqualMilkingLactating>()?.SyncChargeFromPool(triggerGathered: false);
		if (EqualMilkingSettings.enableInflammationModel && !Mathf.Approximately(Props.inflammationPulse, 0f))
			lact?.TryGetComp<HediffComp_EqualMilkingLactating>()?.AddInflammationPulse(Props.inflammationPulse);

		while (storedMilk >= 1f - 1e-4f)
		{
			storedMilk -= 1f;
			if (storedMilk < 0f) storedMilk = 0f;
			TryEmitOneUnit(wearer);
			// 每装出 1 单位再记一次充分排空（温和路径，不回升 weaningFactor）
			LactationPhysiologyHelper.NotifyGatherIntensity(eq, MilkingIntensityMode.Gentle, 1f);
		}
		if (storedMilk <= 1e-4f)
		{
			storedMilk = 0f;
			bufferedMilkQuality = -1f;
			bufferedIsColostrum = false;
		}
	}

	void TryEmitOneUnit(Pawn wearer)
	{
		ThingDef milkDef = wearer.MilkDef();
		if (milkDef == null) return;

		Thing thing = ThingMaker.MakeThing(milkDef);
		thing.stackCount = 1;
		StampProducer(wearer, thing);

		if (wearer.inventory?.innerContainer != null
			&& wearer.inventory.innerContainer.TryAdd(thing, canMergeWithExistingStacks: true))
			return;

		if (wearer.Map != null)
			GenPlace.TryPlaceThing(thing, wearer.Position, wearer.Map, ThingPlaceMode.Near);
		else
			thing.Destroy();
	}

	void AccumulateBufferedQuality(float sample)
	{
		if (sample < 0f) return;
		bufferedMilkQuality = bufferedMilkQuality < 0f
			? sample
			: Mathf.Min(bufferedMilkQuality, sample);
	}

	void StampProducer(Pawn pawn, Thing thing)
	{
		if (thing.TryGetComp<CompShowProducer>() is not CompShowProducer show) return;
		// 标签只影响 TransformLabel；关掉人名显示仍须记录产主，否则白名单/陌生人记忆失效
		if (pawn.RaceProps.Humanlike)
		{
			show.producer = pawn;
			show.producerKind = pawn.kindDef;
		}
		if (bufferedMilkQuality >= 0f)
			show.milkQuality = bufferedMilkQuality;
		if (bufferedIsColostrum)
			LactationPhysiologyHelper.ApplyColostrumStamp(show, pawn.CompEquallyMilkable(), force: true);
	}

	public override string CompInspectStringExtra()
	{
		string state = autoPump ? "EM.PortablePumpOn".Translate() : "EM.PortablePumpOff".Translate();
		string stored = "EM.PortablePumpStored".Translate(storedMilk.ToString("F2"));
		string s = state + "\n" + stored;
		if (parent is Apparel ap && ap.Wearer != null
			&& MilkCum.RJW.RjwBondageHelper.IsBreastChastityLocked(ap.Wearer))
			s += "\n" + "EM.PortablePumpBlockedByBra".Translate();
		return s;
	}

	public override IEnumerable<Gizmo> CompGetWornGizmosExtra()
	{
		foreach (Gizmo g in base.CompGetWornGizmosExtra())
			yield return g;
		// 带锁泵：玩家可看状态，但不可关掉自动抽（牲畜感设计）
		if (IsLockedPumpDef())
			yield return MakeLockedStatusGizmo();
		else
			yield return MakeToggleGizmo();
	}

	public override IEnumerable<Gizmo> CompGetGizmosExtra()
	{
		foreach (Gizmo g in base.CompGetGizmosExtra())
			yield return g;
		if (parent is Apparel { Wearer: null } && !IsLockedPumpDef())
			yield return MakeToggleGizmo();
	}

	bool IsLockedPumpDef()
		=> EMDefOf.EM_LockedPortableBreastPump != null && parent?.def == EMDefOf.EM_LockedPortableBreastPump;

	static Texture2D _gizmoIcon;
	static Texture2D GizmoIcon =>
		_gizmoIcon ??= ContentFinder<Texture2D>.Get("Things/Item/Apparel/PortableBreastPump", reportFailure: false)
			?? BaseContent.BadTex;

	Command_Toggle MakeToggleGizmo()
	{
		return new Command_Toggle
		{
			defaultLabel = autoPump ? "EM.PortablePumpOn".Translate() : "EM.PortablePumpOff".Translate(),
			defaultDesc = "EM.PortablePumpToggleDesc".Translate(),
			icon = GizmoIcon,
			isActive = () => autoPump,
			toggleAction = () => autoPump = !autoPump
		};
	}

	Command_Action MakeLockedStatusGizmo()
	{
		var g = new Command_Action
		{
			defaultLabel = "EM.PortablePumpOn".Translate(),
			defaultDesc = "EM.PortablePumpLockedDesc".Translate(),
			icon = GizmoIcon,
			action = () => { }
		};
		g.Disable("EM.PortablePumpLockedDesc".Translate());
		return g;
	}
}
