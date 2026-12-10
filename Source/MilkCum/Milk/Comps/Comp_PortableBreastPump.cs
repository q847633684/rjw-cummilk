using System.Collections.Generic;
using MilkCum.Core;
using MilkCum.Milk.Helpers;
using MilkCum.RJW;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Comps;

/// <summary>
/// 便携吸奶泵。无锁：自管开/关，无权限门。带锁：Holokey+机挤权限改开关；
/// 开=强制抽/空吸促泌；关=与贞操罩同级全局密封。见 记忆库/逻辑.md §12.10。
/// </summary>
public class Comp_PortableBreastPump : ThingComp
{
	/// <summary>空吸时相对基础流速的促泌倍率。</summary>
	public const float EmptySuckFlowMult = 1.25f;

	CompProperties_PortableBreastPump Props => (CompProperties_PortableBreastPump)props;

	bool autoPump = true;
	float storedMilk;
	float bufferedMilkQuality = -1f;
	bool bufferedIsColostrum;
	readonly List<string> drainedKeys = new();

	public bool AutoPump => autoPump;
	public bool IsLockedPump => IsLockedPumpDef();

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
		if (parent is not Apparel apparel) return;
		Pawn wearer = apparel.Wearer;
		if (wearer == null || wearer.Dead || wearer.Downed || !wearer.Spawned) return;
		if (!wearer.IsLactating()) return;

		// 关着：不抽不刺激；带锁关 = 全局密封（CanAccess / Drain 另认）
		if (!autoPump)
		{
			ClearPumpStim(wearer);
			return;
		}

		CompEquallyMilkable eq = wearer.CompEquallyMilkable();
		if (eq == null) return;

		// 贞操罩等其它密封源仍阻断抽（带锁泵自己开着不算密封）
		if (RjwBondageHelper.IsBraBlockingPump(wearer))
			return;

		float hours = GenTicks.TickRareInterval / (float)GenDate.TicksPerHour;
		float health = Mathf.Clamp(wearer.HealthScale, 0.25f, 1f);
		float want = Mathf.Max(0f, Props.unitsPerHour) * hours * health;

		drainedKeys.Clear();
		float drained = 0f;
		if (want > 0f && eq.Fullness >= Props.minFullness)
			drained = eq.DrainForConsume(want, drainedKeys);

		// 开着就保持「在吸」：有奶则装瓶；没奶也空吸促泌
		ApplyRunningStimulus(wearer, eq, drained);

		if (drained > 0f)
		{
			storedMilk += drained;
			AccumulateBufferedQuality(MilkQualityHelper.QualityForGather(wearer, drainedKeys));
			if (LactationPhysiologyHelper.IsInColostrumPeriod(eq))
				bufferedIsColostrum = true;

			float drainRatioVsPool = drained / Mathf.Max(0.01f, eq.maxFullness);
			LactationPhysiologyHelper.NotifyGatherIntensity(eq, MilkingIntensityMode.Gentle, drainRatioVsPool);

			if (EqualMilkingSettings.enableInflammationModel && !Mathf.Approximately(Props.inflammationPulse, 0f))
				wearer.LactatingHediffWithComps()?.TryGetComp<HediffComp_EqualMilkingLactating>()?.AddInflammationPulse(Props.inflammationPulse);

			while (storedMilk >= 1f - 1e-4f)
			{
				storedMilk -= 1f;
				if (storedMilk < 0f) storedMilk = 0f;
				TryEmitOneUnit(wearer);
				LactationPhysiologyHelper.NotifyGatherIntensity(eq, MilkingIntensityMode.Gentle, 1f);
			}
			if (storedMilk <= 1e-4f)
			{
				storedMilk = 0f;
				bufferedMilkQuality = -1f;
				bufferedIsColostrum = false;
			}
		}
	}

	static void ClearPumpStim(Pawn wearer)
	{
		CompEquallyMilkable eq = wearer?.CompEquallyMilkable();
		if (eq != null && eq.portablePumpStimUntilTick > Find.TickManager.TicksGame)
			eq.portablePumpStimUntilTick = 0;
	}

	void ApplyRunningStimulus(Pawn wearer, CompEquallyMilkable eq, float drained)
	{
		eq.portablePumpStimUntilTick = Find.TickManager.TicksGame + GenTicks.TickRareInterval + 30;
		var lact = wearer.LactatingHediffWithComps();
		if (lact == null) return;

		if (drained > 0f && drainedKeys.Count > 0)
		{
			lact.OnGatheredLetdownByKeys(drainedKeys, Props.letdownMult);
			lact.TryGetComp<HediffComp_EqualMilkingLactating>()?.SyncChargeFromPool(triggerGathered: false);
			return;
		}

		// 空吸：轻喷乳刺激全池，促泌靠 portablePumpStimUntilTick
		var entries = wearer.GetBreastPoolEntries();
		if (entries == null || entries.Count == 0) return;
		var keys = new List<string>(entries.Count);
		for (int i = 0; i < entries.Count; i++)
			keys.Add(entries[i].Key);
		lact.OnGatheredLetdownByKeys(keys, Props.letdownMult * 0.55f);
		lact.TryGetComp<HediffComp_EqualMilkingLactating>()?.SyncChargeFromPool(triggerGathered: false);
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
		if (parent is Apparel ap && ap.Wearer != null)
		{
			if (RjwBondageHelper.IsBraBlockingPump(ap.Wearer))
				s += "\n" + "EM.PortablePumpBlockedByBra".Translate();
			if (IsLockedPumpDef() && RjwBondageHelper.IsLockedPumpSealed(ap.Wearer))
				s += "\n" + "EM.PortablePumpLockedOffSeal".Translate();
			else if (!autoPump)
				s += "\n" + "EM.PortablePumpOffConsequence".Translate();
			else if (ap.Wearer.CompEquallyMilkable() is CompEquallyMilkable eq
				&& eq.Fullness < Props.minFullness)
				s += "\n" + "EM.PortablePumpEmptySuck".Translate();
		}
		return s;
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
		Pawn wearer = (parent as Apparel)?.Wearer;
		bool locked = IsLockedPumpDef();
		var g = new Command_Toggle
		{
			defaultLabel = autoPump ? "EM.PortablePumpOn".Translate() : "EM.PortablePumpOff".Translate(),
			defaultDesc = locked
				? "EM.PortablePumpLockedToggleDesc".Translate()
				: "EM.PortablePumpToggleDesc".Translate(),
			icon = GizmoIcon,
			isActive = () => autoPump,
			toggleAction = () =>
			{
				if (!TryAuthorizeToggle(wearer, out string fail))
				{
					if (!fail.NullOrEmpty())
						Messages.Message(fail.Translate(), wearer, MessageTypeDefOf.RejectInput, false);
					return;
				}
				autoPump = !autoPump;
				if (!autoPump && wearer != null)
					ClearPumpStim(wearer);
			}
		};
		if (wearer != null && !TryAuthorizeToggle(wearer, out string reasonKey))
			g.Disable(reasonKey.NullOrEmpty() ? "EM.PortablePumpToggleDenied".Translate() : reasonKey.Translate());
		return g;
	}

	/// <summary>无锁：任何人可切（穿戴者自管）；带锁：选中/地图上持钥且有机挤权限者。</summary>
	bool TryAuthorizeToggle(Pawn wearer, out string failKey)
	{
		failKey = null;
		if (!IsLockedPumpDef())
			return true;
		if (wearer == null || parent is not Apparel pump)
		{
			failKey = "EM.PortablePumpToggleDenied";
			return false;
		}
		Pawn op = FindLockedToggleOperator(wearer, pump);
		if (op == null)
		{
			failKey = "EM.PortablePumpNeedKeyOperator";
			return false;
		}
		return true;
	}

	public static bool CanOperateLockedPump(Pawn op, Pawn wearer, Apparel pump)
	{
		if (op == null || wearer == null || pump == null || op.Destroyed || wearer.Destroyed) return false;
		if (!RjwBondageHelper.HasMatchingHolokey(op, pump)) return false;
		// 开关只认机挤白名单，不过 CanAccessBreasts（罩/密封门管抽奶，不管电源）
		if (op == wearer)
			return wearer.CompEquallyMilkable()?.MilkSettings?.allowSelfMachine ?? false;
		return ExtensionHelper.IsAllowedMachineMilker(wearer, op);
	}

	Pawn FindLockedToggleOperator(Pawn wearer, Apparel pump)
	{
		if (Find.Selector?.SelectedPawns != null)
		{
			for (int i = 0; i < Find.Selector.SelectedPawns.Count; i++)
			{
				Pawn p = Find.Selector.SelectedPawns[i];
				if (CanOperateLockedPump(p, wearer, pump)) return p;
			}
		}
		if (CanOperateLockedPump(wearer, wearer, pump)) return wearer;
		Map map = wearer.Map;
		if (map == null) return null;
		List<Pawn> free = map.mapPawns.FreeColonistsSpawned;
		for (int i = 0; i < free.Count; i++)
		{
			Pawn p = free[i];
			if (CanOperateLockedPump(p, wearer, pump)) return p;
		}
		List<Pawn> slaves = map.mapPawns.SlavesOfColonySpawned;
		if (slaves != null)
		{
			for (int i = 0; i < slaves.Count; i++)
			{
				Pawn p = slaves[i];
				if (CanOperateLockedPump(p, wearer, pump)) return p;
			}
		}
		return null;
	}
}
