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
	readonly List<string> drainedKeys = new();

	public override void PostExposeData()
	{
		base.PostExposeData();
		Scribe_Values.Look(ref autoPump, "EM.PortablePumpAuto", true);
		Scribe_Values.Look(ref storedMilk, "EM.PortablePumpStored", 0f);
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

	void StampProducer(Pawn pawn, Thing thing)
	{
		if (thing.TryGetComp<CompShowProducer>() is not CompShowProducer show) return;
		if (pawn.RaceProps.Humanlike)
		{
			if (EqualMilkingSettings.HasRaceTag(thing))
				show.producerKind = pawn.kindDef;
			if (EqualMilkingSettings.HasPawnTag(thing))
				show.producer = pawn;
		}
		float milkQ = MilkQualityHelper.QualityForGather(pawn, drainedKeys);
		if (milkQ >= 0f)
			show.milkQuality = milkQ;
	}

	public override string CompInspectStringExtra()
	{
		string state = autoPump ? "EM.PortablePumpOn".Translate() : "EM.PortablePumpOff".Translate();
		string stored = "EM.PortablePumpStored".Translate(storedMilk.ToString("F2"));
		return state + "\n" + stored;
	}

	public override IEnumerable<Gizmo> CompGetWornGizmosExtra()
	{
		foreach (Gizmo g in base.CompGetWornGizmosExtra())
			yield return g;
		yield return MakeToggleGizmo();
	}

	public override IEnumerable<Gizmo> CompGetGizmosExtra()
	{
		foreach (Gizmo g in base.CompGetGizmosExtra())
			yield return g;
		if (parent is Apparel { Wearer: null })
			yield return MakeToggleGizmo();
	}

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
}
