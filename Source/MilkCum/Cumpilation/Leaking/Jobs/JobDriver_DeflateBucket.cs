using System.Collections.Generic;
using Verse;
using Verse.AI;
using rjw;
using Cumpilation.Cumflation;
using Cumpilation.Gathering;
using MilkCum.Milk.HarmonyPatches;

namespace Cumpilation.Leaking;

class JobDriver_DeflateBucket : JobDriver_DeflateClean
{
    private float amountDeflated = 0f;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref amountDeflated, "amountDeflated", 0f);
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
            SpawnCum(chosenFluid.fluid);
        }
        else
        {
            SpawnCum(DefOfs.Cum);
        }
    }

    private void SpawnCum(SexFluidDef fluid)
    {
        if (pawn?.Map == null) return;
        float deflateMult = TargetA.Thing?.TryGetComp<Comp_DeflateBucket>()?.deflateMult ?? 1f;
        amountDeflated += CumflationUtility.FluidAmountRequiredToCumflatePawn(pawn, fluid) * 0.01f * deflateMult * Settings.DeflateMult;
        if (!GatheringUtility.TryGetItemStep(fluid, out float fluidPerItem, out ThingDef itemDef)) return;
        while (amountDeflated >= fluidPerItem)
        {
            CumpilationIntegration.CumProducerForNextSpawn = pawn;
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
}
