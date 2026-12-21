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
[StaticConstructorOnStartup]
public class Comp_PortableVaginaPump : Comp_PortableGenitalPumpBase
{
    static SexFluidDef _girlCum;
    static SexFluidDef GirlCumFluid =>
        _girlCum ??= DefDatabase<SexFluidDef>.GetNamedSilentFail("GirlCum");

    float storedCumflationFluid;
    int lastCumflationWearerId = -1;

    protected override string AutoScribeKey => "MilkCum.PortableVaginaPumpAuto";
    protected override string StoredScribeKey => "MilkCum.PortableVaginaPumpStored";
    protected override string KeyPrefix => "MilkCum.PortableVaginaPump";

    static Texture2D _gizmoIcon;
    protected override Texture2D GizmoIcon =>
        _gizmoIcon ??= ContentFinder<Texture2D>.Get("Things/Item/Apparel/PortableVaginaPump", reportFailure: false)
            ?? BaseContent.BadTex;

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref storedCumflationFluid, "MilkCum.PortableVaginaPumpCumStored", 0f);
        Scribe_Defs.Look(ref storedCumflationDef, "MilkCum.PortableVaginaPumpCumStoredDef");
        Scribe_Values.Look(ref lastCumflationWearerId, "MilkCum.PortableVaginaPumpCumWearerId", -1);
    }

    protected override float SampleFluid(Pawn wearer, out SexFluidDef fluid)
    {
        fluid = GirlCumFluid;
        if (fluid == null) return 0f;
        BodyPartRecord genitalBpr = Genital_Helper.get_genitalsBPR(wearer);
        if (genitalBpr == null) return 0f;
        List<Hediff> parts = Genital_Helper.get_PartsHediffList(wearer, genitalBpr);
        if (parts == null) return 0f;

        float sum = 0f;
        for (int i = 0; i < parts.Count; i++)
        {
            Hediff h = parts[i];
            if (h is not ISexPartHediff isp || !Genital_Helper.is_vagina(h)) continue;
            HediffComp_SexPart comp = isp.GetPartComp();
            if (comp?.Fluid != fluid) continue;
            sum += Mathf.Max(0f, comp.FluidAmount);
        }
        return sum;
    }

    SexFluidDef storedCumflationDef;

    protected override void RetryStoredFluids(Pawn wearer)
    {
        base.RetryStoredFluids(wearer);
        if (storedCumflationFluid <= 1e-4f || wearer == null) return;
        if (lastCumflationWearerId != -1 && wearer.thingIDNumber != lastCumflationWearerId) return;
        TryEmitBufferedFluid(wearer, storedCumflationDef ?? DefOfs.Cum, ref storedCumflationFluid, wearer);
    }

    protected override void OnPumpRareTick(Pawn wearer, float hours, float health, float pumpWant)
    {
        if (wearer?.health?.hediffSet == null || pumpWant <= 0f) return;
        if (wearer.thingIDNumber != lastCumflationWearerId)
        {
            lastCumflationWearerId = wearer.thingIDNumber;
            storedCumflationFluid = 0f;
        }

        Hediff cumf = CumflationUtility.TryGetCumflationHediff(wearer);
        if (cumf == null || cumf.Severity <= 0f) return;

        SexFluidDef cumFluid = ResolveCumflationFluid(cumf);
        if (cumFluid == null || !GatheringUtility.TryGetItemStep(cumFluid, out _, out _))
            cumFluid = DefOfs.Cum;
        if (cumFluid == null) return;

        float perSeverity = CumflationUtility.FluidAmountRequiredToCumflatePawn(wearer, cumFluid);
        if (perSeverity <= 0f) return;

        float severityDrain = pumpWant / perSeverity;
        severityDrain = Mathf.Min(severityDrain, cumf.Severity);
        if (severityDrain <= 1e-5f) return;

        cumf.Severity = Mathf.Max(0f, cumf.Severity - severityDrain);
        if (cumf.Severity <= 0.001f)
            wearer.health.RemoveHediff(cumf);
        MenstruationCompat.NotifyCumflationSeverityReduced(wearer, severityDrain);

        float gained = perSeverity * severityDrain * Cumpilation.Leaking.Settings.DeflateMult * 0.2f;
        storedCumflationDef = cumFluid;
        AccumulateAndEmit(wearer, cumFluid, ref storedCumflationFluid, gained, wearer);
    }

    static SexFluidDef ResolveCumflationFluid(Hediff cumf)
    {
        IEnumerable<FluidSource> sources = cumf.TryGetComp<HediffComp_SourceStorage>()?.sources;
        if (sources != null && sources.TryRandomElementByWeight(s => s.amount, out FluidSource chosen) && chosen.fluid != null)
            return chosen.fluid;
        return DefOfs.Cum;
    }
}
