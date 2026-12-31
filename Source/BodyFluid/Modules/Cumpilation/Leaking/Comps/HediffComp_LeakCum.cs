using Verse;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse.Noise;
using RimWorld.QuestGen;
using rjw;
using Cumpilation.Cumflation;
using Cumpilation;
using Cumpilation.Gathering;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace Cumpilation.Leaking;

public class HediffCompProperties_LeakCum : HediffCompProperties
{
    public float leakRate = 1;
    public float leakMult = 1;

    public HediffCompProperties_LeakCum()
    {
        compClass = typeof(HediffComp_LeakCum);
    }
}

public class HediffComp_LeakCum : HediffComp
{
    private HediffCompProperties_LeakCum Props => (HediffCompProperties_LeakCum)props;
    private float amountLeaked = 0f;
    // OPT-04：60Hz CompPostTick 不再每 tick 拉 RJW 部位列表；松紧度每 250 tick 刷新一次。
    private float _cachedLooseness;
    private int _loosenessTick = -1;

    const int CheckInterval = 15;

    public override void CompPostTickInterval(ref float severityAdjustment, int delta)
    {
        base.CompPostTickInterval(ref severityAdjustment, delta);
        if (parent?.pawn == null || !parent.pawn.IsHashIntervalTick(CheckInterval, delta)) return;
        parent.pawn.TryGetComp(out Comp_SealCum seal);
        bool sealedShut = seal != null
            ? seal.IsEffectivelySealed()
            : BodyFluid.RJW.RjwBondageHelper.WearingVaginaChastity(parent.pawn);
        if (!sealedShut)
        {
            float num = (parent.Severity + GetAverageLooseness() + 0.05f) * Props.leakRate * Settings.LeakRate * 0.004f;
            if (Rand.Chance(Mathf.Clamp01(num * CheckInterval)))
            {
                CumflationUtility.DrainCumflation(parent.pawn, parent, 0.005f);
                if (parent.pawn.MapHeld == null) return;
                DropCumFilth(0.005f);
            }
            return;
        }
        // 贞操带：仅高胀腹临界渗漏（大幅降低自然漏出；懒求值避免无谓查询）
        if (parent.Severity >= 0.95f
            && BodyFluid.RJW.RjwBondageHelper.WearingVaginaChastity(parent.pawn)
            && Rand.Chance(Mathf.Clamp01((parent.Severity - 0.9f) * Props.leakRate * Settings.LeakRate * 0.0004f * CheckInterval)))
        {
            CumflationUtility.DrainCumflation(parent.pawn, parent, 0.002f);
            if (parent.pawn.MapHeld == null) return;
            DropCumFilth(0.002f);
        }
    }

    private float GetAverageLooseness()
    {
        int now = Find.TickManager.TicksGame;
        if (_loosenessTick >= 0 && now - _loosenessTick < 250)
            return _cachedLooseness;
        _loosenessTick = now;
        float num = 0f;
        int count = 1;
        foreach (var part in rjw.Genital_Helper.get_AllPartsHediffList(parent.pawn))
        {
            if (rjw.Genital_Helper.is_vagina(part))
            {
                num += part.Severity;
                count++;
            }
        }
        _cachedLooseness = num / count;
        return _cachedLooseness;
    }

    private void DropCumFilth(float severityDelta)
    {
        if (!Settings.EnableFilthGeneration) { return; }
        rjw.SexFluidDef fluid;
        Pawn producer = null;
        IEnumerable<FluidSource> sources = parent.TryGetComp<HediffComp_SourceStorage>()?.sources;
        if (sources != null && sources.TryRandomElementByWeight(source => source.amount, out FluidSource chosenFluid))
        {
            fluid = chosenFluid.fluid;
            producer = chosenFluid.pawn;
        }
        else
        {
            fluid = DefOfs.Cum;
        }
        amountLeaked += CumflationUtility.FluidAmountRequiredToCumflatePawn(parent.pawn, fluid) * severityDelta * Props.leakMult * Settings.LeakMult;
        amountLeaked = ApparelFluidHelper.AbsorbGenitalLeakAmount(parent.pawn, amountLeaked);
        if (amountLeaked <= 0f || fluid?.filth == null) return;
        // 保留 GatheringUtility.LookupFluidGatheringDef(fluid) 局部赋值 IL 锚点，
        // 供 RJW Onahole Extension 的 DropCumFilth_Transpiler 注入床体集液（禁止内联到外部 helper）。
        FluidGatheringDef fgDef = GatheringUtility.LookupFluidGatheringDef(fluid);
        float fluidPerFilth = (fgDef != null && fgDef.fluidRequiredForOneUnit > 0f && fgDef.filthNecessaryForOneUnit > 0f)
            ? (fgDef.fluidRequiredForOneUnit / fgDef.filthNecessaryForOneUnit)
            : 2.5f;
        if (BodyFluid.Compat.OnaholeCompat.ShouldSelfDivertLeakedCum)
            amountLeaked = BodyFluid.Compat.OnaholeCompat.TryDivertLeakedCum(parent.pawn, amountLeaked, fluid, fgDef);
        while (amountLeaked >= fluidPerFilth)
        {
            FilthMaker.TryMakeFilth(parent.pawn.PositionHeld, parent.pawn.MapHeld, fluid.filth);
            FilthProducerRegistry.Record(parent.pawn.MapHeld, parent.pawn.PositionHeld, fluid.filth, producer);
            amountLeaked -= fluidPerFilth;
        }
    }
}
