using System.Collections.Generic;
using System.Linq;
using Cumpilation;
using Cumpilation.Common;
using Cumpilation.Cumflation;
using Cumpilation.Gathering;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using RimWorld;
using rjw;
using UnityEngine;
using Verse;

namespace MilkCum.RJW;

/// <summary>
/// 自动椅精液罐：泵出的盖章瓶入储位 → 坐上按孔注入（阴=Cumflation，肛=Stuffing）。
/// 权限同吃制品：产主 allowedConsumers。见 记忆库/要点.md。
/// </summary>
public static class FuckMachineTankInject
{
	public static bool HasInjectableBottles(Building_FuckMachine fm, Pawn recipient)
	{
		return TryFindInjectableBottle(fm, recipient, out _);
	}

	public static bool TryFindInjectableBottle(Building_FuckMachine fm, Pawn recipient, out Thing bottle)
	{
		bottle = null;
		if (fm?.Map == null || recipient == null || !fm.Props.collectCumToTank) return false;

		foreach (IntVec3 cell in fm.AllSlotCells())
		{
			List<Thing> things = cell.GetThingList(fm.Map);
			for (int i = 0; i < things.Count; i++)
			{
				Thing t = things[i];
				if (t == null || t.Destroyed || t.stackCount < 1) continue;
				if (!IsCumBottle(t)) continue;
				if (!CanReceiveBottle(recipient, t)) continue;
				bottle = t;
				return true;
			}
		}
		return false;
	}

	public static bool CanReceiveBottle(Pawn recipient, Thing bottle)
	{
		if (recipient == null || bottle == null) return false;
		CompShowProducer show = bottle.TryGetComp<CompShowProducer>();
		Pawn producer = show?.producer;
		return recipient.CanReceiveProducerFluid(producer);
	}

	/// <summary>与自动椅储位 filter 对齐：仅 Cumpilation_Cum。</summary>
	public static bool IsCumBottle(Thing t)
		=> t?.def != null && t.def == DefOfs.Cumpilation_Cum;

	static Dictionary<ThingDef, SexFluidDef> _fluidByThing;

	public static SexFluidDef FluidFromBottle(Thing bottle)
	{
		if (bottle?.def == null) return DefOfs.Cum;
		EnsureFluidCache();
		return _fluidByThing.TryGetValue(bottle.def, out SexFluidDef fluid) && fluid != null
			? fluid
			: DefOfs.Cum;
	}

	static void EnsureFluidCache()
	{
		if (_fluidByThing != null) return;
		_fluidByThing = new Dictionary<ThingDef, SexFluidDef>();
		foreach (FluidGatheringDef g in DefDatabase<FluidGatheringDef>.AllDefs)
		{
			if (g?.thingDef == null || g.fluidDef == null) continue;
			if (!_fluidByThing.ContainsKey(g.thingDef))
				_fluidByThing[g.thingDef] = g.fluidDef;
		}
	}

	public static bool CanStartInject(Pawn recipient, Building_FuckMachine fm, out string failKey)
	{
		failKey = null;
		if (recipient == null || fm == null)
		{
			failKey = "EM.FM.FailUnavailable";
			return false;
		}
		if (!fm.Props.collectCumToTank)
		{
			failKey = "EM.FM.FailNoTank";
			return false;
		}
		if (!fm.CanUse(recipient))
		{
			failKey = "EM.FM.FailAccess";
			return false;
		}
		if (fm.IsForbidden(recipient))
		{
			failKey = "EM.FM.FailForbidden";
			return false;
		}
		CompPowerTrader power = fm.TryGetComp<CompPowerTrader>();
		if (power != null && !power.PowerOn)
		{
			failKey = "EM.FM.FailNoPower";
			return false;
		}

		FuckMachineOrifice orifice = fm.ResolveOrificeFor(recipient);
		// 孔位解剖/塞具；封精走 GenitalAccess（持钥可 Prepare 临时开锁，见 逻辑.md §12.17）
		if (!FuckMachineAccess.CanUseOrifice(recipient, orifice, out failKey, requireAccessibleSeal: false))
			return false;

		if (!GenitalAccess.Can(GenitalAccessKind.Contact, recipient, recipient, out failKey))
			return false;

		if (orifice == FuckMachineOrifice.Vagina && !CumflationUtility.CanBeCumflated(recipient))
		{
			failKey = "EM.FM.FailCannotInflate";
			return false;
		}
		if (orifice == FuckMachineOrifice.Anus && !StuffingUtility.CanBeStuffed(recipient))
		{
			failKey = "EM.FM.FailCannotInflate";
			return false;
		}

		if (!TryFindInjectableBottle(fm, recipient, out _))
		{
			failKey = "EM.FM.FailNoAllowedBottle";
			return false;
		}
		return true;
	}

	/// <summary>有效灌入才耗瓶；失败不消耗。成功返回 true。</summary>
	public static bool TryInjectOne(Building_FuckMachine fm, Pawn recipient, FuckMachineOrifice orifice)
	{
		if (!FuckMachineAccess.CanUseOrifice(recipient, orifice, out _, requireAccessibleSeal: false))
			return false;
		if (GenitalAccess.ShouldFail(recipient, recipient))
			return false;
		if (!TryFindInjectableBottle(fm, recipient, out Thing bottle)) return false;

		SexFluidDef fluid = FluidFromBottle(bottle);
		CompShowProducer show = bottle.TryGetComp<CompShowProducer>();
		Pawn producer = show?.producer ?? recipient;

		float fluidAmount = 1f;
		if (GatheringUtility.TryGetItemStep(fluid, out float perItem, out _))
			fluidAmount = perItem;
		else
			fluidAmount = CumflationUtility.FluidAmountRequiredToCumflatePawn(recipient, fluid) * 0.25f;

		if (orifice == FuckMachineOrifice.Vagina)
		{
			if (!CanApplyCumflation(recipient, fluid, fluidAmount, out float sev))
				return false;
			ConsumeOne(bottle);
			ApplyCumflation(recipient, producer, fluid, fluidAmount, sev);
			return true;
		}

		if (!CanApplyStuffing(recipient, fluid, fluidAmount, out float stuffSev, out Hediff hed))
			return false;
		ConsumeOne(bottle);
		ApplyStuffing(recipient, producer, fluid, fluidAmount, stuffSev, hed);
		return true;
	}

	static void ConsumeOne(Thing bottle)
	{
		if (bottle.stackCount > 1)
			bottle.SplitOff(1).Destroy();
		else
			bottle.Destroy();
	}

	static bool CanApplyCumflation(Pawn recipient, SexFluidDef fluid, float fluidAmount, out float sev)
	{
		sev = 0f;
		if (!CumflationUtility.CanBeCumflated(recipient)) return false;
		sev = CumflationUtility.DetermineCumflationSeverity(recipient, fluidAmount, fluid);
		return sev > 0f;
	}

	static void ApplyCumflation(Pawn recipient, Pawn producer, SexFluidDef fluid, float fluidAmount, float sev)
	{
		Hediff hed = CumflationUtility.GetOrCreateCumflationHediff(recipient);
		hed.Severity += sev;
		FluidUtility.StoreFluidSource(hed, producer, fluid, fluidAmount);
		if (hed.Severity >= 0.6f)
			CumflationUtility.GiveCumflationThoughts(recipient);
		if (hed.Severity > 1.01f)
			CumflationUtility.TryQueueOverflowingCumflation(recipient);
	}

	static bool CanApplyStuffing(Pawn recipient, SexFluidDef fluid, float fluidAmount, out float sev, out Hediff hed)
	{
		sev = 0f;
		hed = null;
		if (!StuffingUtility.CanBeStuffed(recipient)) return false;
		sev = StuffingUtility.DetermineStuffingSeverity(recipient, fluidAmount, fluid);
		if (sev <= 0f) return false;
		hed = StuffingUtility.GetOrCreateStuffHediff(recipient, fluid);
		if (hed == null) return false;
		float next = Mathf.Min(1f, hed.Severity + Mathf.Min(1f, sev));
		return next > hed.Severity + 1e-4f;
	}

	static void ApplyStuffing(Pawn recipient, Pawn producer, SexFluidDef fluid, float fluidAmount, float sev, Hediff hed)
	{
		hed.Severity = Mathf.Min(1f, hed.Severity + Mathf.Min(1f, sev));
		FluidUtility.StoreFluidSource(hed, producer, fluid, fluidAmount);
	}
}
