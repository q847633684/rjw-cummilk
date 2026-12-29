using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;
using rjw;
using Cumpilation.Cumflation;
using Cumpilation.Gathering;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace Cumpilation.Leaking;

class JobDriver_DeflateBucket : JobDriver_DeflateClean
{
    private float amountDeflated = 0f;
    private SexFluidDef lastFluid;
    private Pawn lastProducer;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref amountDeflated, "amountDeflated", 0f);
        Scribe_Defs.Look(ref lastFluid, "lastFluid");
        Scribe_References.Look(ref lastProducer, "lastProducer");
    }

    protected override IEnumerable<Toil> MakeNewToils()
    {
        AddFinishAction(_ => FlushRemainderFilth());
        foreach (Toil toil in base.MakeNewToils())
            yield return toil;
    }

    protected override float ResolveDeflateRate()
    {
        return TargetA.Thing?.TryGetComp<Comp_DeflateBucket>()?.deflateRate ?? 1f;
    }

    public override void DoDeflate()
    {
        base.DoDeflate();
        IEnumerable<FluidSource> sources = cumflationHediff?.TryGetComp<HediffComp_SourceStorage>()?.sources;
        if (sources != null && sources.TryRandomElementByWeight(source => source.amount, out FluidSource chosenFluid))
        {
            SpawnCum(chosenFluid.fluid, chosenFluid.pawn);
        }
        else
        {
            SpawnCum(DefOfs.Cum, null);
        }
    }

    private void SpawnCum(SexFluidDef fluid, Pawn producer)
    {
        if (pawn?.Map == null) return;
        lastFluid = fluid;
        lastProducer = producer;
        float deflateMult = TargetA.Thing?.TryGetComp<Comp_DeflateBucket>()?.deflateMult ?? 1f;
        amountDeflated += CumflationUtility.FluidAmountRequiredToCumflatePawn(pawn, fluid) * 0.01f * deflateMult * Settings.DeflateMult;
        if (!GatheringUtility.TryGetItemStep(fluid, out float fluidPerItem, out ThingDef itemDef)) return;
        while (amountDeflated >= fluidPerItem)
        {
            CumpilationIntegration.CumProducerForNextSpawn = producer;
            Thing thing;
            try
            {
                thing = ThingMaker.MakeThing(itemDef);
            }
            finally
            {
                CumpilationIntegration.CumProducerForNextSpawn = null;
            }
            GenPlace.TryPlaceThing(thing, job.GetTarget(TargetIndex.A).Cell, pawn.Map, ThingPlaceMode.Near);
            amountDeflated -= fluidPerItem;
        }
    }

    void FlushRemainderFilth()
    {
        if (amountDeflated <= 1e-4f || pawn?.Map == null || !pawn.Spawned) return;
        SexFluidDef fluid = lastFluid ?? DefOfs.Cum;
        if (fluid?.filth == null || !GatheringUtility.TryGetFilthStep(fluid, out float fluidPerFilth) || fluidPerFilth <= 0f)
            return;
        IntVec3 cell = job?.GetTarget(TargetIndex.A).Cell ?? pawn.Position;
        if (!cell.IsValid) cell = pawn.Position;
        while (amountDeflated >= fluidPerFilth)
        {
            FilthMaker.TryMakeFilth(cell, pawn.Map, fluid.filth);
            FilthProducerRegistry.Record(pawn.Map, cell, fluid.filth, lastProducer);
            amountDeflated -= fluidPerFilth;
        }
        if (amountDeflated > 1e-4f)
        {
            FilthMaker.TryMakeFilth(cell, pawn.Map, fluid.filth);
            FilthProducerRegistry.Record(pawn.Map, cell, fluid.filth, lastProducer);
            amountDeflated = 0f;
        }
    }
}
