using System.Collections.Generic;
using System.Linq;
using Cumpilation;
using Cumpilation.Common;
using Cumpilation.Cumflation;
using Cumpilation.Gathering;
using BodyFluid.Compat;
using BodyFluid.Core;
using RimWorld;
using rjw;
using UnityEngine;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.RJW;

/// <summary>
/// 自动椅精液罐：泵出的盖章瓶入储位 → 坐上按孔注入（阴=Cumflation，肛=Stuffing）。
/// 权限同吃精：优先产主 allowedCumConsumers，空则回退 allowedConsumers。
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
        Comp_ShowProducer show = bottle.TryGetComp<Comp_ShowProducer>();
        Pawn producer = show?.producer;
        return recipient.CanReceiveProducerFluid(producer);
    }

    /// <summary>可注入瓶：仅精液。潮吹液可进自动椅储位，但不走灌入。</summary>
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

    /// <summary>菜单/作业里选定孔位的编码：job.count = Offset + 孔位值；未编码（默认 1）时回退到建筑偏好。</summary>
    const int JobOrificeOffset = 10;

    public static Job MakeReceiveJob(JobDef def, Building_FuckMachine fm, FuckMachineOrifice orifice)
    {
        Job job = JobMaker.MakeJob(def, fm);
        job.count = JobOrificeOffset + (int)orifice;
        return job;
    }

    public static FuckMachineOrifice ReadReceiveOrifice(Job job, Building_FuckMachine fm, Pawn pawn)
    {
        int code = job.count - JobOrificeOffset;
        if (code >= 0 && code <= (int)FuckMachineOrifice.Both)
            return (FuckMachineOrifice)code;
        return fm.ResolveOrificeFor(pawn);
    }

    public static bool CanStartInject(Pawn recipient, Building_FuckMachine fm, out string failKey)
    {
        FuckMachineOrifice orifice = (recipient != null && fm != null)
            ? fm.ResolveOrificeFor(recipient)
            : FuckMachineOrifice.Anus;
        return CanStartInject(recipient, fm, orifice, out failKey);
    }

    public static bool CanStartInject(Pawn recipient, Building_FuckMachine fm, FuckMachineOrifice orifice, out string failKey)
    {
        failKey = null;
        if (recipient == null || fm == null)
        {
            failKey = "BodyFluid.FM.FailUnavailable";
            return false;
        }
        if (!fm.Props.collectCumToTank)
        {
            failKey = "BodyFluid.FM.FailNoTank";
            return false;
        }
        if (!fm.CanUse(recipient))
        {
            failKey = "BodyFluid.FM.FailAccess";
            return false;
        }
        if (fm.IsForbidden(recipient))
        {
            failKey = "BodyFluid.FM.FailForbidden";
            return false;
        }
        CompPowerTrader power = fm.TryGetComp<CompPowerTrader>();
        if (power != null && !power.PowerOn)
        {
            failKey = "BodyFluid.FM.FailNoPower";
            return false;
        }

        // 孔位解剖/塞具；封精走 AccessPolicy/AccessExecutor（持钥可临时开口，见 逻辑.md §12.17）
        if (orifice == FuckMachineOrifice.Both && !fm.Props.allowDualOrifice)
        {
            failKey = "BodyFluid.FM.FailUnavailable";
            return false;
        }
        if (!FuckMachineAccess.CanUseOrifice(recipient, orifice, out failKey, requireAccessibleSeal: false))
            return false;

        if (!BodyFluid.Lactation.AccessPolicy.CanUsePort(recipient, recipient, ResolveTankAccessPort(orifice), out failKey))
            return false;

        if (orifice == FuckMachineOrifice.Both)
        {
            if (!CumflationUtility.CanBeCumflated(recipient) && !StuffingUtility.CanBeStuffed(recipient))
            {
                failKey = "BodyFluid.FM.FailCannotInflate";
                return false;
            }
        }
        else if (orifice == FuckMachineOrifice.Vagina && !CumflationUtility.CanBeCumflated(recipient))
        {
            failKey = "BodyFluid.FM.FailCannotInflate";
            return false;
        }
        else if (orifice == FuckMachineOrifice.Anus && !StuffingUtility.CanBeStuffed(recipient))
        {
            failKey = "BodyFluid.FM.FailCannotInflate";
            return false;
        }

        if (!TryFindInjectableBottle(fm, recipient, out _))
        {
            failKey = "BodyFluid.FM.FailNoAllowedBottle";
            return false;
        }
        return true;
    }

    /// <summary>单步注入：双孔模式时阴+肛各尝试 1 瓶（最多 2 瓶）；返回实际消耗瓶数。</summary>
    public static int TryInjectStep(Building_FuckMachine fm, Pawn recipient, FuckMachineOrifice orifice)
    {
        if (orifice == FuckMachineOrifice.Both)
        {
            int count = 0;
            if (TryInjectOne(fm, recipient, FuckMachineOrifice.Vagina)) count++;
            if (TryInjectOne(fm, recipient, FuckMachineOrifice.Anus)) count++;
            return count;
        }
        return TryInjectOne(fm, recipient, orifice) ? 1 : 0;
    }

    /// <summary>有效灌入才耗瓶；失败不消耗。成功返回 true。</summary>
    public static bool TryInjectOne(Building_FuckMachine fm, Pawn recipient, FuckMachineOrifice orifice)
    {
        if (!FuckMachineAccess.CanUseOrifice(recipient, orifice, out _, requireAccessibleSeal: false))
            return false;
        var injectPort = orifice == FuckMachineOrifice.Anus
            ? BodyFluid.Data.UnifiedBodyPort.Anus
            : BodyFluid.Data.UnifiedBodyPort.Vagina;
        if (!BodyFluid.Lactation.AccessPolicy.CanUsePort(recipient, recipient, injectPort, out _))
            return false;
        if (!TryFindInjectableBottle(fm, recipient, out Thing bottle)) return false;

        SexFluidDef fluid = FluidFromBottle(bottle);
        Comp_ShowProducer show = bottle.TryGetComp<Comp_ShowProducer>();
        // 只记瓶子原本的产主；产主缺失或无效时不拿接收者补上，也不写入来源记录。
        Pawn producer = show?.producer;
        if (!BodyFluid.Fluids.FluidProducerUtility.IsValidProducer(producer))
            producer = null;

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
        float room = BodyFluid.Fluids.FluidInfusionUtility.GetChamberRoom(
            recipient, BodyFluid.Fluids.FluidInfusionChamber.Womb, BodyFluid.Fluids.InfusedFluidKind.Cum);
        sev = Mathf.Min(sev, room);
        return sev > 1e-4f;
    }

    static void ApplyCumflation(Pawn recipient, Pawn producer, SexFluidDef fluid, float fluidAmount, float sev)
    {
        Hediff hed = CumflationUtility.GetOrCreateCumflationHediff(recipient);
        hed.Severity = Mathf.Min(1.05f, hed.Severity + sev);
        if (producer != null)
            FluidUtility.StoreFluidSource(hed, producer, fluid, fluidAmount);
        if (hed.Severity >= 0.6f)
            CumflationUtility.GiveCumflationThoughts(recipient);
        if (hed.Severity > 1.01f)
            CumflationUtility.TryQueueOverflowingCumflation(recipient);
        RjwGenesCompat.NotifyExternalInflation(recipient);
    }

    static bool CanApplyStuffing(Pawn recipient, SexFluidDef fluid, float fluidAmount, out float sev, out Hediff hed)
    {
        sev = 0f;
        hed = null;
        if (!StuffingUtility.CanBeStuffed(recipient)) return false;
        sev = StuffingUtility.DetermineStuffingSeverity(recipient, fluidAmount, fluid);
        float room = BodyFluid.Fluids.FluidInfusionUtility.GetChamberRoom(
            recipient, BodyFluid.Fluids.FluidInfusionChamber.Anus, BodyFluid.Fluids.InfusedFluidKind.Cum);
        sev = Mathf.Min(sev, room);
        if (sev <= 1e-4f) return false;
        hed = StuffingUtility.GetOrCreateStuffHediff(recipient, fluid);
        if (hed == null) return false;
        float next = Mathf.Min(1f, hed.Severity + Mathf.Min(1f, sev));
        return next > hed.Severity + 1e-4f;
    }

    static void ApplyStuffing(Pawn recipient, Pawn producer, SexFluidDef fluid, float fluidAmount, float sev, Hediff hed)
    {
        hed.Severity = Mathf.Min(1f, hed.Severity + Mathf.Min(1f, sev));
        if (producer != null)
            FluidUtility.StoreFluidSource(hed, producer, fluid, fluidAmount);
        RjwGenesCompat.NotifyExternalInflation(recipient);
    }

    public static bool HasDrainableFluid(Pawn pawn, FuckMachineOrifice orifice, float minSeverity = 0.001f)
        => FindDrainableHediff(pawn, orifice, minSeverity, out _) != null;

    static Hediff FindDrainableHediff(Pawn pawn, FuckMachineOrifice orifice, float minSeverity, out bool isStuffing)
    {
        isStuffing = false;
        if (pawn?.health?.hediffSet == null) return null;

        bool checkVag = orifice == FuckMachineOrifice.Vagina
            || (orifice == FuckMachineOrifice.Both && FuckMachineAccess.CanUseOrifice(pawn, FuckMachineOrifice.Vagina, out _, requireAccessibleSeal: false));
        bool checkAnus = orifice == FuckMachineOrifice.Anus
            || (orifice == FuckMachineOrifice.Both && FuckMachineAccess.CanUseOrifice(pawn, FuckMachineOrifice.Anus, out _, requireAccessibleSeal: false));

        if (checkVag)
        {
            Hediff cumf = pawn.health.hediffSet.GetFirstHediffOfDef(DefOfs.Cumpilation_Cumflation);
            if (cumf != null && cumf.Severity > minSeverity) return cumf;
        }
        if (checkAnus)
        {
            Hediff stuff = StuffingUtility.GetAllSharedSeverityHediffsInPawn(pawn)
                .FirstOrDefault(h => h != null && h.Severity > minSeverity);
            if (stuff != null)
            {
                isStuffing = true;
                return stuff;
            }
        }
        return null;
    }

    /// <summary>泻精模式：检查是否可将充盈（Cumflation）或肛门填充（Stuffing）排入储位。</summary>
    public static bool CanStartDrain(Pawn pawn, Building_FuckMachine fm, out string failKey)
    {
        failKey = null;
        if (pawn == null || fm == null)
        {
            failKey = "BodyFluid.FM.FailUnavailable";
            return false;
        }
        if (!fm.HasTank)
        {
            failKey = "BodyFluid.FM.FailNoTank";
            return false;
        }
        if (!fm.CanUse(pawn))
        {
            failKey = "BodyFluid.FM.FailAccess";
            return false;
        }
        if (fm.IsForbidden(pawn))
        {
            failKey = "BodyFluid.FM.FailForbidden";
            return false;
        }
        CompPowerTrader power = fm.TryGetComp<CompPowerTrader>();
        if (power != null && !power.PowerOn)
        {
            failKey = "BodyFluid.FM.FailNoPower";
            return false;
        }
        FuckMachineOrifice orifice = fm.ResolveOrificeFor(pawn);
        if (orifice == FuckMachineOrifice.Both)
        {
            bool canVag = FuckMachineAccess.CanUseOrifice(pawn, FuckMachineOrifice.Vagina, out string vagFail, requireAccessibleSeal: false);
            bool canAnus = FuckMachineAccess.CanUseOrifice(pawn, FuckMachineOrifice.Anus, out string anusFail, requireAccessibleSeal: false);
            if (!canVag && !canAnus)
            {
                failKey = vagFail ?? anusFail;
                return false;
            }
        }
        else if (!FuckMachineAccess.CanUseOrifice(pawn, orifice, out failKey, requireAccessibleSeal: false))
        {
            return false;
        }
        if (!BodyFluid.Lactation.AccessPolicy.CanUsePort(pawn, pawn, ResolveTankAccessPort(orifice), out failKey))
            return false;
        if (!HasDrainableFluid(pawn, orifice, 0.01f))
        {
            failKey = "BodyFluid.FM.FailNotInflated";
            return false;
        }
        return true;
    }

    public static BodyFluid.Data.UnifiedBodyPort ResolveTankAccessPort(FuckMachineOrifice orifice) => orifice switch
    {
        FuckMachineOrifice.Anus => BodyFluid.Data.UnifiedBodyPort.Anus,
        FuckMachineOrifice.Vagina => BodyFluid.Data.UnifiedBodyPort.Vagina,
        FuckMachineOrifice.Both => BodyFluid.Data.UnifiedBodyPort.Vagina | BodyFluid.Data.UnifiedBodyPort.Anus,
        _ => BodyFluid.Data.UnifiedBodyPort.Vagina
    };

    /// <summary>泻精单步：降低 Cumflation / Stuffing 严重度并把排出的精液装瓶放进储位。</summary>
    public static bool TryDrainStep(Building_FuckMachine fm, Pawn pawn, FuckMachineOrifice orifice, ref float fluidBuffer, out int bottlesSpawned)
    {
        bottlesSpawned = 0;
        if (fm?.Map == null || pawn == null) return false;
        if (!BodyFluid.Lactation.AccessPolicy.CanUsePort(pawn, pawn, ResolveTankAccessPort(orifice), out _)) return false;

        Hediff target = FindDrainableHediff(pawn, orifice, 0.001f, out bool isStuffing);
        if (target == null) return false;

        float step = fm.intensityMode switch
        {
            MilkingIntensityMode.Gentle => 0.035f,
            MilkingIntensityMode.Force => 0.08f,
            _ => 0.05f
        };
        if (orifice == FuckMachineOrifice.Both) step *= 1.3f;

        float delta = CumflationUtility.DrainCumflation(
            pawn, target, step, removeThreshold: 0.001f, notifyMenstruation: !isStuffing);

        SexFluidDef fluid = PickFluidFromCumflation(target, out Pawn producer);
        float required = isStuffing
            ? StuffingUtility.FluidAmountRequiredToStuffPawn(pawn, fluid)
            : CumflationUtility.FluidAmountRequiredToCumflatePawn(pawn, fluid);
        fluidBuffer += required * delta * Cumpilation.Leaking.Settings.DeflateMult;

        if (GatheringUtility.TryGetItemStep(fluid, out float perItem, out ThingDef itemDef) && perItem > 0f)
        {
            while (fluidBuffer >= perItem)
            {
                fluidBuffer -= perItem;
                CumpilationIntegration.CumProducerForNextSpawn = producer;
                try
                {
                    Thing bottle = ThingMaker.MakeThing(itemDef);
                    bottle.stackCount = 1;
                    if (!GenPlace.TryPlaceThing(bottle, fm.Position, fm.Map, ThingPlaceMode.Direct))
                        GenPlace.TryPlaceThing(bottle, fm.Position, fm.Map, ThingPlaceMode.Near);
                    bottlesSpawned++;
                }
                finally
                {
                    CumpilationIntegration.CumProducerForNextSpawn = null;
                }
            }
        }

        if (target.Severity <= 0.001f)
            pawn.health?.RemoveHediff(target);

        return true;
    }

    static SexFluidDef PickFluidFromCumflation(Hediff cumf, out Pawn producer)
    {
        producer = null;
        var sources = cumf?.TryGetComp<HediffComp_SourceStorage>()?.sources;
        if (sources != null && sources.Count > 0)
        {
            FluidSource chosen = sources.Where(s => s?.fluid != null).RandomElementByWeightWithFallback(s => Mathf.Max(0.01f, s.amount), null);
            if (chosen != null)
            {
                producer = chosen.pawn;
                return chosen.fluid;
            }
        }
        return DefOfs.Cum;
    }
}
