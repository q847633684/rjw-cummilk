using System.Collections.Generic;
using Cumpilation;
using Cumpilation.Cumflation;
using Cumpilation.Gathering;
using Cumpilation.Leaking;
using MilkCum.Compat;
using MilkCum.Core;
using rjw;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Comps;

/// <summary>便携吸阴泵属性。按阴道 GirlCum 湿润产能持续装瓶。见 记忆库/逻辑.md §12.17。</summary>
public class CompProperties_PortableVaginaPump : CompProperties_PortableGenitalPumpBase
{
    public CompProperties_PortableVaginaPump()
    {
        compClass = typeof(Comp_PortableVaginaPump);
    }
}

/// <summary>便携吸阴泵：GirlCum 湿润库存 + 阴道 Cumflation 一并吸入装瓶。见 记忆库/逻辑.md §12.17。</summary>
public class Comp_PortableVaginaPump : Comp_PortableGenitalPumpBase
{
    static SexFluidDef _girlCum;
    static SexFluidDef GirlCumFluid =>
        _girlCum ??= DefDatabase<SexFluidDef>.GetNamedSilentFail("GirlCum");

    int lastCumflationWearerId = -1;

    protected override string AutoScribeKey => "MilkCum.PortableVaginaPumpAuto";
    protected override string KeyPrefix => "MilkCum.PortableVaginaPump";

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref lastCumflationWearerId, "MilkCum.PortableVaginaPumpCumWearerId", -1);
    }

    protected override float SampleFluid(Pawn wearer, out SexFluidDef primaryFluid)
    {
        primaryFluid = null;
        BodyPartRecord genitalBpr = Genital_Helper.get_genitalsBPR(wearer);
        if (genitalBpr == null) return 0f;
        List<Hediff> parts = Genital_Helper.get_PartsHediffList(wearer, genitalBpr);
        if (parts == null) return 0f;

        float bestAmt = -1f;
        float sum = 0f;
        for (int i = 0; i < parts.Count; i++)
        {
            Hediff h = parts[i];
            if (h is not ISexPartHediff isp || !Genital_Helper.is_vagina(h)) continue;
            if (!MilkCum.RJW.RJWSexPartExtensions.CanRjwVaginaProduceFluid(h)) continue;
            HediffComp_SexPart comp = isp.GetPartComp();
            SexFluidDef fluid = comp?.Fluid ?? GirlCumFluid;
            if (fluid == null || !GatheringUtility.TryGetItemStep(fluid, out _, out _)) continue;
            float amt = MilkCum.RJW.RJWSexPartExtensions.GetEffectiveGenitalFluidAmount(h);
            if (amt <= 0f) continue;
            sum += amt;
            if (amt > bestAmt)
            {
                bestAmt = amt;
                primaryFluid = fluid;
            }
        }
        return sum;
    }

    protected override void OnPumpRareTick(Pawn wearer, float hours, float health, float pumpWant)
    {
        if (wearer?.health?.hediffSet == null || pumpWant <= 0f) return;
        if (wearer.thingIDNumber != lastCumflationWearerId)
            lastCumflationWearerId = wearer.thingIDNumber;

        Hediff cumf = CumflationUtility.TryGetCumflationHediff(wearer);
        if (cumf == null || cumf.Severity <= 0f) return;

        SexFluidDef cumFluid = ResolveCumflationFluid(cumf, out Pawn cumProducer);
        if (cumFluid == null || !GatheringUtility.TryGetItemStep(cumFluid, out _, out _))
            cumFluid = DefOfs.Cum;
        if (cumFluid == null) return;

        float perSeverity = CumflationUtility.FluidAmountRequiredToCumflatePawn(wearer, cumFluid);
        if (perSeverity <= 0f) return;

        float severityDrain = pumpWant / perSeverity;
        severityDrain = Mathf.Min(severityDrain, cumf.Severity);
        if (severityDrain <= 1e-5f) return;

        CumflationUtility.DrainCumflation(wearer, cumf, severityDrain);

        float gained = perSeverity * severityDrain * Cumpilation.Leaking.Settings.DeflateMult * 0.2f;
        EmitFluidNow(wearer, cumFluid, gained, cumProducer);
    }

    static SexFluidDef ResolveCumflationFluid(Hediff cumf, out Pawn producer)
    {
        producer = null;
        IEnumerable<FluidSource> sources = cumf.TryGetComp<HediffComp_SourceStorage>()?.sources;
        if (sources != null && sources.TryRandomElementByWeight(s => s.amount, out FluidSource chosen) && chosen.fluid != null)
        {
            producer = chosen.pawn;
            return chosen.fluid;
        }
        return DefOfs.Cum;
    }
}
