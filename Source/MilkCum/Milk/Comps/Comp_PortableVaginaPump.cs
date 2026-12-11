using System.Collections.Generic;
using Cumpilation.Gathering;
using MilkCum.Core;
using MilkCum.Milk.Helpers;
using MilkCum.RJW;
using RimWorld;
using rjw;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Comps;

/// <summary>
/// 便携吸阴泵（贴肤 BeltsOnSkinBondage，与贞操带/笼/吸精泵互斥）。无锁：自管开/关。
/// 带锁：仅 Holokey 改开关；开=按阴道 GirlCum 湿润产能持续装 EM_GirlCum；关=与贞操带同级封阴。
/// RJW 阴道 FluidAmount 是湿润/产能（只读），不是 Cumflation 式可抽池。见 记忆库/逻辑.md §12.17。
/// </summary>
public class Comp_PortableVaginaPump : ThingComp
{
	CompProperties_PortableVaginaPump Props => (CompProperties_PortableVaginaPump)props;

	bool autoPump = true;
	float storedFluid;

	static SexFluidDef _girlCum;
	static SexFluidDef GirlCumFluid =>
		_girlCum ??= DefDatabase<SexFluidDef>.GetNamedSilentFail("GirlCum");

	public bool AutoPump => autoPump;
	public bool IsLockedPump => IsLockedPumpDef();

	/// <summary>穿戴中的便携吸阴泵（无锁或带锁）。</summary>
	public static Apparel GetWornVaginaPump(Pawn p)
	{
		if (p?.apparel?.WornApparel == null) return null;
		for (int i = 0; i < p.apparel.WornApparel.Count; i++)
		{
			Apparel a = p.apparel.WornApparel[i];
			if (a?.TryGetComp<Comp_PortableVaginaPump>() != null)
				return a;
		}
		return null;
	}

	/// <summary>接触前须能关泵。无锁任何人可关；带锁开着须 Holokey。</summary>
	public static bool CanActorStopVaginaPumpForAccess(Pawn wearer, Pawn actor)
	{
		Apparel pump = GetWornVaginaPump(wearer);
		if (pump == null) return true;
		Comp_PortableVaginaPump comp = pump.TryGetComp<Comp_PortableVaginaPump>();
		if (comp == null || !comp.autoPump) return true;
		if (!comp.IsLockedPumpDef()) return true;
		return actor != null && RjwBondageHelper.HasMatchingHolokey(actor, pump);
	}

	/// <summary>临时关泵。wasOn=关前是否开着，结束访问后应 TryResumeVaginaPumpAfterAccess。</summary>
	public static bool TryStopVaginaPumpForAccess(Pawn wearer, Pawn actor, out bool wasOn)
	{
		wasOn = false;
		if (!CanActorStopVaginaPumpForAccess(wearer, actor)) return false;
		Apparel pump = GetWornVaginaPump(wearer);
		if (pump == null) return true;
		Comp_PortableVaginaPump comp = pump.TryGetComp<Comp_PortableVaginaPump>();
		if (comp == null || !comp.autoPump) return true;
		wasOn = true;
		comp.autoPump = false;
		return true;
	}

	/// <summary>访问结束：仅当本次为让路而关、且仍穿着同一泵时恢复开启。</summary>
	public static void TryResumeVaginaPumpAfterAccess(Pawn wearer, bool wasOn)
	{
		if (!wasOn || wearer == null) return;
		Apparel pump = GetWornVaginaPump(wearer);
		Comp_PortableVaginaPump comp = pump?.TryGetComp<Comp_PortableVaginaPump>();
		if (comp == null || comp.autoPump) return;
		comp.autoPump = true;
	}

	public override void PostExposeData()
	{
		base.PostExposeData();
		Scribe_Values.Look(ref autoPump, "EM.PortableVaginaPumpAuto", true);
		Scribe_Values.Look(ref storedFluid, "EM.PortableVaginaPumpStored", 0f);
	}

	public override void CompTickRare()
	{
		base.CompTickRare();
		if (parent is not Apparel apparel) return;
		Pawn wearer = apparel.Wearer;
		if (wearer == null || wearer.Dead || wearer.Downed || !wearer.Spawned) return;

		if (!autoPump)
			return;

		if (RjwBondageHelper.IsOtherGenitalChastityBlocking(wearer))
			return;

		SexFluidDef fluid = GirlCumFluid;
		if (fluid == null) return;

		float wetness = SumVaginaGirlCumWetness(wearer, fluid);
		if (wetness < Props.minFluid)
			return;

		float hours = GenTicks.TickRareInterval / (float)GenDate.TicksPerHour;
		float health = Mathf.Clamp(wearer.HealthScale, 0.25f, 1f);
		// 湿润产能缩放：25≈一瓶 Gathering 配额；过低仍保底、过高封顶。
		float scale = Mathf.Clamp(wetness / 25f, 0.35f, 2.5f);
		float gained = Mathf.Max(0f, Props.fluidPerHour) * hours * health * scale;
		if (gained <= 0f) return;
		AccumulateAndEmit(wearer, fluid, gained);
	}

	static float SumVaginaGirlCumWetness(Pawn pawn, SexFluidDef fluid)
	{
		float sum = 0f;
		foreach (ISexPartHediff part in EnumerateVaginas(pawn))
		{
			HediffComp_SexPart comp = part.GetPartComp();
			if (comp?.Fluid != fluid) continue;
			sum += Mathf.Max(0f, comp.FluidAmount);
		}
		return sum;
	}

	static IEnumerable<ISexPartHediff> EnumerateVaginas(Pawn pawn)
	{
		BodyPartRecord genitalBpr = Genital_Helper.get_genitalsBPR(pawn);
		if (genitalBpr == null) yield break;
		List<Hediff> parts = Genital_Helper.get_PartsHediffList(pawn, genitalBpr);
		if (parts == null) yield break;
		for (int i = 0; i < parts.Count; i++)
		{
			Hediff h = parts[i];
			if (h is not ISexPartHediff isp) continue;
			if (!Genital_Helper.is_vagina(h)) continue;
			yield return isp;
		}
	}

	void AccumulateAndEmit(Pawn wearer, SexFluidDef fluid, float gained)
	{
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

	void EmitOne(Pawn wearer, ThingDef itemDef)
	{
		if (itemDef == null) return;
		Thing thing = ThingMaker.MakeThing(itemDef);
		thing.stackCount = 1;
		var show = thing.TryGetComp<CompShowProducer>();
		if (show != null && wearer != null)
		{
			show.producer = wearer;
			show.producerKind = wearer.kindDef;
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
		string state = autoPump ? "EM.PortableVaginaPumpOn".Translate() : "EM.PortableVaginaPumpOff".Translate();
		string stored = "EM.PortableVaginaPumpStored".Translate(storedFluid.ToString("F1"));
		string s = state + "\n" + stored;
		if (parent is Apparel ap && ap.Wearer != null)
		{
			if (RjwBondageHelper.IsOtherGenitalChastityBlocking(ap.Wearer))
				s += "\n" + "EM.PortableVaginaPumpBlockedByChastity".Translate();
			if (IsLockedPumpDef() && RjwBondageHelper.IsLockedVaginaPumpSealed(ap.Wearer))
				s += "\n" + "EM.PortableVaginaPumpLockedOffSeal".Translate();
			else if (!autoPump)
				s += "\n" + "EM.PortableVaginaPumpOffConsequence".Translate();
			else if (GirlCumFluid == null || SumVaginaGirlCumWetness(ap.Wearer, GirlCumFluid) < Props.minFluid)
				s += "\n" + "EM.PortableVaginaPumpEmptySuck".Translate();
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
			&& EMDefOf.EM_LockedPortableVaginaPump != null
			&& parent.def == EMDefOf.EM_LockedPortableVaginaPump;

	static Texture2D _gizmoIcon;
	static Texture2D GizmoIcon =>
		_gizmoIcon ??= ContentFinder<Texture2D>.Get("Things/Item/Apparel/PortableVaginaPump", reportFailure: false)
			?? BaseContent.BadTex;

	Command_Toggle MakeToggleGizmo()
	{
		Pawn wearer = (parent as Apparel)?.Wearer;
		bool locked = IsLockedPumpDef();
		var g = new Command_Toggle
		{
			defaultLabel = autoPump ? "EM.PortableVaginaPumpOn".Translate() : "EM.PortableVaginaPumpOff".Translate(),
			defaultDesc = locked
				? "EM.PortableVaginaPumpLockedToggleDesc".Translate()
				: "EM.PortableVaginaPumpToggleDesc".Translate(),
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
			g.Disable(reasonKey.NullOrEmpty() ? "EM.PortableVaginaPumpToggleDenied".Translate() : reasonKey.Translate());
		return g;
	}

	/// <summary>无锁自管；带锁仅当前选中或穿戴者本人且过 <see cref="GenitalAccessKind.TogglePump"/>。</summary>
	bool TryAuthorizeToggle(Pawn wearer, out string failKey)
	{
		failKey = null;
		if (!IsLockedPumpDef())
			return true;
		if (wearer == null)
		{
			failKey = "EM.PortableVaginaPumpToggleDenied";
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
			failKey = "EM.PortableVaginaPumpNeedKeyOperator";
		return false;
	}
}
