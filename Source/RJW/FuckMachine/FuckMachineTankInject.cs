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

	public static bool IsCumBottle(Thing t)
	{
		if (t?.def == null) return false;
		if (t.def == DefOfs.Cumpilation_Cum) return true;
		// 其它流体收集瓶：有 Gathering 映射即可
		return DefDatabase<FluidGatheringDef>.AllDefs
			.Any(g => g.thingDef == t.def && g.fluidDef != null);
	}

	public static SexFluidDef FluidFromBottle(Thing bottle)
	{
		if (bottle?.def == null) return DefOfs.Cum;
		FluidGatheringDef g = DefDatabase<FluidGatheringDef>.AllDefs
			.FirstOrDefault(x => x.thingDef == bottle.def && x.fluidDef != null);
		return g?.fluidDef ?? DefOfs.Cum;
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
		if (!FuckMachineAccess.CanUseOrifice(recipient, orifice, out failKey))
			return false;

		// 封精/贞操门面（自己坐上灌自己）
		if (!GenitalAccess.Can(GenitalAccessKind.Contact, recipient, recipient, out failKey))
			return false;

		if (!CumflationUtility.CanBeCumflated(recipient) && orifice == FuckMachineOrifice.Vagina)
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

	/// <summary>消耗一瓶并注入；成功返回 true。</summary>
	public static bool TryInjectOne(Building_FuckMachine fm, Pawn recipient, FuckMachineOrifice orifice)
	{
		if (!TryFindInjectableBottle(fm, recipient, out Thing bottle)) return false;

		SexFluidDef fluid = FluidFromBottle(bottle);
		CompShowProducer show = bottle.TryGetComp<CompShowProducer>();
		Pawn producer = show?.producer ?? recipient;

		float fluidAmount = 1f;
		if (GatheringUtility.TryGetItemStep(fluid, out float perItem, out _))
			fluidAmount = perItem;
		else
			fluidAmount = CumflationUtility.FluidAmountRequiredToCumflatePawn(recipient, fluid) * 0.25f;

		if (bottle.stackCount > 1)
			bottle.SplitOff(1).Destroy();
		else
			bottle.Destroy();

		if (orifice == FuckMachineOrifice.Vagina)
			ApplyCumflation(recipient, producer, fluid, fluidAmount);
		else
			ApplyStuffing(recipient, producer, fluid, fluidAmount);

		return true;
	}

	static void ApplyCumflation(Pawn recipient, Pawn producer, SexFluidDef fluid, float fluidAmount)
	{
		if (!CumflationUtility.CanBeCumflated(recipient)) return;
		float sev = CumflationUtility.DetermineCumflationSeverity(recipient, fluidAmount, fluid);
		if (sev <= 0f) return;
		Hediff hed = CumflationUtility.GetOrCreateCumflationHediff(recipient);
		hed.Severity += sev;
		FluidUtility.StoreFluidSource(hed, producer, fluid, fluidAmount);
		if (hed.Severity >= 0.6f)
			CumflationUtility.GiveCumflationThoughts(recipient);
		if (hed.Severity > 1.01f)
			CumflationUtility.TryQueueOverflowingCumflation(recipient);
	}

	static void ApplyStuffing(Pawn recipient, Pawn producer, SexFluidDef fluid, float fluidAmount)
	{
		if (!StuffingUtility.CanBeStuffed(recipient)) return;
		float sev = StuffingUtility.DetermineStuffingSeverity(recipient, fluidAmount, fluid);
		if (sev <= 0f) return;
		Hediff hed = StuffingUtility.GetOrCreateStuffHediff(recipient, fluid);
		if (hed == null) return;
		hed.Severity = Mathf.Min(1f, hed.Severity + Mathf.Min(1f, sev));
		FluidUtility.StoreFluidSource(hed, producer, fluid, fluidAmount);
	}
}
