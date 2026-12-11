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
/// 便携吸精泵（贴肤 BeltsOnSkinBondage，与贞操带/笼互斥）。无锁：自管开/关，无权限门。
/// 带锁：仅 Holokey 改开关；开=抽 Cumflation 装瓶；关=与贞操带同级封精。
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

	/// <summary>穿戴中的便携吸精泵（无锁或带锁）。</summary>
	public static Apparel GetWornCumPump(Pawn p)
	{
		if (p?.apparel?.WornApparel == null) return null;
		for (int i = 0; i < p.apparel.WornApparel.Count; i++)
		{
			Apparel a = p.apparel.WornApparel[i];
			if (a?.TryGetComp<Comp_PortableCumPump>() != null)
				return a;
		}
		return null;
	}

	/// <summary>泄精/手术前须能关泵。无锁任何人可关；带锁开着须 Holokey。</summary>
	public static bool CanActorStopCumPumpForAccess(Pawn wearer, Pawn actor)
	{
		Apparel pump = GetWornCumPump(wearer);
		if (pump == null) return true;
		Comp_PortableCumPump comp = pump.TryGetComp<Comp_PortableCumPump>();
		if (comp == null || !comp.autoPump) return true;
		if (!comp.IsLockedPumpDef()) return true;
		return actor != null && RjwBondageHelper.HasMatchingHolokey(actor, pump);
	}

	/// <summary>临时关泵。wasOn=关前是否开着，结束访问后应 TryResumeCumPumpAfterAccess。</summary>
	public static bool TryStopCumPumpForAccess(Pawn wearer, Pawn actor, out bool wasOn)
	{
		wasOn = false;
		if (!CanActorStopCumPumpForAccess(wearer, actor)) return false;
		Apparel pump = GetWornCumPump(wearer);
		if (pump == null) return true;
		Comp_PortableCumPump comp = pump.TryGetComp<Comp_PortableCumPump>();
		if (comp == null || !comp.autoPump) return true;
		wasOn = true;
		comp.autoPump = false;
		return true;
	}

	/// <summary>访问结束：仅当本次为让路而关、且仍穿着同一泵时恢复开启。</summary>
	public static void TryResumeCumPumpAfterAccess(Pawn wearer, bool wasOn)
	{
		if (!wasOn || wearer == null) return;
		Apparel pump = GetWornCumPump(wearer);
		Comp_PortableCumPump comp = pump?.TryGetComp<Comp_PortableCumPump>();
		if (comp == null || comp.autoPump) return;
		comp.autoPump = true;
	}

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
		(SexFluidDef fluid, Pawn producer) picked = PickFluid(cf);
		SexFluidDef fluid = picked.fluid ?? DefOfs.Cum;
		float gained = CumflationUtility.FluidAmountRequiredToCumflatePawn(wearer, fluid)
			* drainedSev * Cumpilation.Leaking.Settings.DeflateMult;
		storedFluid += gained;

		if (!GatheringUtility.TryGetItemStep(fluid, out float fluidPerItem, out ThingDef itemDef))
			return;

		while (storedFluid >= fluidPerItem - 1e-4f)
		{
			storedFluid -= fluidPerItem;
			if (storedFluid < 0f) storedFluid = 0f;
			EmitOne(wearer, itemDef, picked.producer);
		}
	}

	(SexFluidDef fluid, Pawn producer) PickFluid(Hediff cf)
	{
		var sources = cf?.TryGetComp<HediffComp_SourceStorage>()?.sources;
		if (sources == null) return (DefOfs.Cum, null);
		sourceScratch.Clear();
		sourceScratch.AddRange(sources);
		if (sourceScratch.Count == 0) return (DefOfs.Cum, null);
		if (sourceScratch.TryRandomElementByWeight(s => Mathf.Max(0.01f, s.amount), out FluidSource chosen))
			return (chosen.fluid ?? DefOfs.Cum, chosen.pawn);
		return (DefOfs.Cum, null);
	}

	void EmitOne(Pawn wearer, ThingDef itemDef, Pawn producer)
	{
		if (itemDef == null) return;
		Thing thing = ThingMaker.MakeThing(itemDef);
		thing.stackCount = 1;
		var show = thing.TryGetComp<CompShowProducer>();
		if (show != null && producer != null)
		{
			show.producer = producer;
			show.producerKind = producer.kindDef;
		}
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
		=> parent?.def != null
			&& ((EMDefOf.EM_LockedPortableCumPump != null && parent.def == EMDefOf.EM_LockedPortableCumPump)
				|| (EMDefOf.EM_LockedPortableComboPump != null && parent.def == EMDefOf.EM_LockedPortableComboPump));

	static Texture2D _gizmoIcon;
	static Texture2D GizmoIcon =>
		_gizmoIcon ??= ContentFinder<Texture2D>.Get("Things/Item/Apparel/PortableCumPump", reportFailure: false)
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

	/// <summary>无锁自管；带锁仅当前选中或穿戴者本人且过 <see cref="GenitalAccessKind.TogglePump"/>（不扫全图）。</summary>
	bool TryAuthorizeToggle(Pawn wearer, out string failKey)
	{
		failKey = null;
		if (!IsLockedPumpDef())
			return true;
		if (wearer == null)
		{
			failKey = "EM.PortableCumPumpToggleDenied";
			return false;
		}
		if (Find.Selector?.SelectedPawns != null)
		{
			for (int i = 0; i < Find.Selector.SelectedPawns.Count; i++)
			{
				Pawn p = Find.Selector.SelectedPawns[i];
				if (GenitalAccess.Can(GenitalAccessKind.TogglePump, p, wearer, out failKey))
					return true;
			}
		}
		if (GenitalAccess.Can(GenitalAccessKind.TogglePump, wearer, wearer, out failKey))
			return true;
		if (failKey.NullOrEmpty())
			failKey = "EM.PortableCumPumpNeedKeyOperator";
		return false;
	}
}
