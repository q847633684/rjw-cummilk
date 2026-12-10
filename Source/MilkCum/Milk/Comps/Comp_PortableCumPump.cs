using System.Collections.Generic;
using Cumpilation;
using Cumpilation.Cumflation;
using Cumpilation.Gathering;
using Cumpilation.Leaking;
using MilkCum.Core;
using MilkCum.Milk.Helpers;
using MilkCum.RJW;
using RimWorld;
using rjw;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Comps;

/// <summary>
/// 便携吸精泵（与吸奶泵对称）。无锁：自管开/关，无权限门。
/// 带锁：Holokey+机挤权限改开关；开=抽 Cumflation 装瓶；关=与贞操带同级封精。
/// 见 记忆库/逻辑.md §12.17。
/// </summary>
public class Comp_PortableCumPump : ThingComp
{
	CompProperties_PortableCumPump Props => (CompProperties_PortableCumPump)props;

	bool autoPump = true;
	float storedFluid;
	readonly List<FluidSource> sourceScratch = new();

	public bool AutoPump => autoPump;
	public bool IsLockedPump => IsLockedPumpDef();

	public override void PostExposeData()
	{
		base.PostExposeData();
		Scribe_Values.Look(ref autoPump, "EM.PortableCumPumpAuto", true);
		Scribe_Values.Look(ref storedFluid, "EM.PortableCumPumpStored", 0f);
	}

	public override void CompTickRare()
	{
		base.CompTickRare();
		if (parent is not Apparel apparel) return;
		Pawn wearer = apparel.Wearer;
		if (wearer == null || wearer.Dead || wearer.Downed || !wearer.Spawned) return;

		if (!autoPump)
			return;

		// 其它贞操带仍阻断（带锁泵自己开着不算封精）
		if (RjwBondageHelper.IsOtherGenitalChastityBlocking(wearer))
			return;

		Hediff cf = CumflationUtility.TryGetCumflationHediff(wearer);
		if (cf == null || cf.Severity < Props.minSeverity)
			return;

		float hours = GenTicks.TickRareInterval / (float)GenDate.TicksPerHour;
		float health = Mathf.Clamp(wearer.HealthScale, 0.25f, 1f);
		float want = Mathf.Max(0f, Props.severityPerHour) * hours * health;
		if (want <= 0f) return;

		float drained = Mathf.Min(cf.Severity, want);
		cf.Severity = Mathf.Max(0f, cf.Severity - drained);
		AccumulateAndEmit(wearer, cf, drained);
	}

	void AccumulateAndEmit(Pawn wearer, Hediff cf, float drainedSev)
	{
		SexFluidDef fluid = PickFluid(cf);
		if (fluid == null) fluid = DefOfs.Cum;
		float gained = CumflationUtility.FluidAmountRequiredToCumflatePawn(wearer, fluid)
			* drainedSev * Cumpilation.Leaking.Settings.DeflateMult;
		storedFluid += gained;

		if (!GatheringUtility.TryGetItemStep(fluid, out float fluidPerItem, out ThingDef itemDef))
			return;

		while (storedFluid >= fluidPerItem - 1e-4f)
		{
			storedFluid -= fluidPerItem;
			if (storedFluid < 0f) storedFluid = 0f;
			EmitOne(wearer, itemDef);
		}
	}

	SexFluidDef PickFluid(Hediff cf)
	{
		var sources = cf?.TryGetComp<HediffComp_SourceStorage>()?.sources;
		if (sources == null) return DefOfs.Cum;
		sourceScratch.Clear();
		sourceScratch.AddRange(sources);
		if (sourceScratch.Count == 0) return DefOfs.Cum;
		if (sourceScratch.TryRandomElementByWeight(s => Mathf.Max(0.01f, s.amount), out FluidSource chosen))
			return chosen.fluid ?? DefOfs.Cum;
		return DefOfs.Cum;
	}

	void EmitOne(Pawn wearer, ThingDef itemDef)
	{
		if (itemDef == null) return;
		Thing thing = ThingMaker.MakeThing(itemDef);
		thing.stackCount = 1;
		if (wearer.inventory?.innerContainer != null
			&& wearer.inventory.innerContainer.TryAdd(thing, canMergeWithExistingStacks: true))
			return;
		if (wearer.Map != null)
			GenPlace.TryPlaceThing(thing, wearer.Position, wearer.Map, ThingPlaceMode.Near);
		else
			thing.Destroy();
	}

	public override string CompInspectStringExtra()
	{
		string state = autoPump ? "EM.PortableCumPumpOn".Translate() : "EM.PortableCumPumpOff".Translate();
		string stored = "EM.PortableCumPumpStored".Translate(storedFluid.ToString("F1"));
		string s = state + "\n" + stored;
		if (parent is Apparel ap && ap.Wearer != null)
		{
			if (RjwBondageHelper.IsOtherGenitalChastityBlocking(ap.Wearer))
				s += "\n" + "EM.PortableCumPumpBlockedByChastity".Translate();
			if (IsLockedPumpDef() && RjwBondageHelper.IsLockedCumPumpSealed(ap.Wearer))
				s += "\n" + "EM.PortableCumPumpLockedOffSeal".Translate();
			else if (!autoPump)
				s += "\n" + "EM.PortableCumPumpOffConsequence".Translate();
			else
			{
				Hediff cf = CumflationUtility.TryGetCumflationHediff(ap.Wearer);
				if (cf == null || cf.Severity < Props.minSeverity)
					s += "\n" + "EM.PortableCumPumpEmptySuck".Translate();
			}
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
		=> EMDefOf.EM_LockedPortableCumPump != null && parent?.def == EMDefOf.EM_LockedPortableCumPump;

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
			defaultLabel = autoPump ? "EM.PortableCumPumpOn".Translate() : "EM.PortableCumPumpOff".Translate(),
			defaultDesc = locked
				? "EM.PortableCumPumpLockedToggleDesc".Translate()
				: "EM.PortableCumPumpToggleDesc".Translate(),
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
			}
		};
		if (wearer != null && !TryAuthorizeToggle(wearer, out string reasonKey))
			g.Disable(reasonKey.NullOrEmpty() ? "EM.PortableCumPumpToggleDenied".Translate() : reasonKey.Translate());
		return g;
	}

	bool TryAuthorizeToggle(Pawn wearer, out string failKey)
	{
		failKey = null;
		if (!IsLockedPumpDef())
			return true;
		if (wearer == null || parent is not Apparel pump)
		{
			failKey = "EM.PortableCumPumpToggleDenied";
			return false;
		}
		if (FindLockedToggleOperator(wearer, pump) == null)
		{
			failKey = "EM.PortableCumPumpNeedKeyOperator";
			return false;
		}
		return true;
	}

	public static bool CanOperateLockedCumPump(Pawn op, Pawn wearer, Apparel pump)
	{
		if (op == null || wearer == null || pump == null || op.Destroyed || wearer.Destroyed) return false;
		if (!RjwBondageHelper.HasMatchingHolokey(op, pump)) return false;
		// 开关只认机挤白名单，不过胸部密封门（吸精泵尤其不能被罩误伤）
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
				if (CanOperateLockedCumPump(p, wearer, pump)) return p;
			}
		}
		if (CanOperateLockedCumPump(wearer, wearer, pump)) return wearer;
		Map map = wearer.Map;
		if (map == null) return null;
		List<Pawn> free = map.mapPawns.FreeColonistsSpawned;
		for (int i = 0; i < free.Count; i++)
		{
			Pawn p = free[i];
			if (CanOperateLockedCumPump(p, wearer, pump)) return p;
		}
		List<Pawn> slaves = map.mapPawns.SlavesOfColonySpawned;
		if (slaves != null)
		{
			for (int i = 0; i < slaves.Count; i++)
			{
				Pawn p = slaves[i];
				if (CanOperateLockedCumPump(p, wearer, pump)) return p;
			}
		}
		return null;
	}
}
