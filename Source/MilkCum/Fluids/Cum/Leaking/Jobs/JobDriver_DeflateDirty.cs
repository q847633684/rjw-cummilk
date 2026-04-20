using System;
using System.Collections.Generic;
using System.Linq;
using Verse;
using Verse.AI;
using RimWorld;
using rjw;
using MilkCum.Fluids.Cum.Common;
using MilkCum.Fluids.Cum;
using MilkCum.Fluids.Cum.Gathering;

namespace MilkCum.Fluids.Cum.Leaking;

class JobDriver_DeflateDirty : JobDriver_DeflateClean
{
    float amountDeflated;

    public override bool TryMakePreToilReservations(bool errorOnFailed)
    {
        return pawn.Reserve(job.GetTarget(TargetIndex.A).Cell, job, 1, -1, null, errorOnFailed);
    }

    public override void DoDeflate()
    {
        base.DoDeflate();
        IEnumerable<FluidsCumWithHediff> sources = CreateFluidList.GetSources(cumflationHediff);
        if (sources.TryRandomElementByWeight(source => source.fluidVolume, out FluidsCumWithHediff chosenFluid))
            SpawnFilth(chosenFluid.sexFluid, chosenFluid);
        else
            SpawnFilth(DefOfs.Cum);
    }

    void SpawnFilth(SexFluidDef sexfluid, FluidsCumWithHediff fluid = null)
    {
        if (sexfluid == null)
            amountDeflated += 0.01f;
        else
            amountDeflated += FluidUtility.GetCumflationFluidCapacity(fluid) * 0.1f;

        SexFluidDef effectiveFluid = sexfluid ?? DefOfs.Cum;
        FluidGatheringDef fgDef = GatheringUtility.LookupFluidGatheringDef(effectiveFluid);
        if (fgDef == null || effectiveFluid?.filth == null)
        {
            Log.Warning($"[MilkCum] Missing gathering def/filth for fluid '{effectiveFluid?.defName ?? "null"}' in DeflateDirty, skipping filth spawn.");
            return;
        }
        if (fluid?.container != null)
        {
            Hediff containinghediff = fluid.container;
            if (MenstruationFluidsReflection.TryGetFluidsCumComp(containinghediff, out var fluidInCumhold))
            {
                object fluidReference = fluid.MfAnalCumEntry
                    ?? MenstruationFluidsReflection.FindAnalEntryBySourceAndVolume(fluidInCumhold, fluid.sourcePawn, fluid.fluidVolume);
                if (fluidReference == null)
                    Log.Error("Couldn't find fluid in anal list");
                else
                {
                    MenstruationFluidsReflection.ReadFluidsCumEntry(fluidReference, out _, out _, out float curVol, out _);
                    float newVol = curVol - amountDeflated;
                    if (newVol <= 0)
                    {
                        Log.Warning($"[MilkCum] Deflated too much: {amountDeflated} now at {newVol}");
                        newVol = 0;
                    }

                    MenstruationFluidsReflection.SetFluidVolume(fluidReference, newVol);
                    MenstruationFluidsReflection.AddToTotalCumVolumeAnal(fluidInCumhold, newVol - curVol);
                    MenstruationFluidsReflection.InvokeSetAnalCumflatedStage(fluidInCumhold);
                }
            }
            else if (containinghediff.def is HediffDef_SexPart sexPart && sexPart.genitalFamily == GenitalFamily.Vagina)
            {
                HediffComp vaginalCumhold = RjwMenstruationCoreReflection.TryGetMenstruationComp(containinghediff);
                object fluidReference = MenstruationFluidsReflection.FindVaginalEntryBySourceAndVolume(vaginalCumhold, fluid.sourcePawn, fluid.fluidVolume);
                if (fluidReference != null)
                {
                    MenstruationFluidsReflection.ReduceVaginalCumVolume(fluidReference, amountDeflated);
                    float volAfter = RjwMenstruationCoreReflection.GetCumVolume(fluidReference);
                    if (volAfter == 0f)
                        Log.Warning($"[MilkCum] deflated too much: {amountDeflated} now at {volAfter}");
                    MenstruationFluidsReflection.InvokeSetVaginalCumflatedStage(vaginalCumhold);
                }
            }
            else
                Log.Error("[MilkCum] Did not find valid heddiff to remove cum from");
        }

        while (amountDeflated >= fgDef.fluidRequiredForOneUnit / fgDef.filthNecessaryForOneUnit)
        {
            FilthMaker.TryMakeFilth(pawn.Position, pawn.Map, effectiveFluid.filth);
            FilthProducerRegistry.Record(pawn.Map, pawn.Position, effectiveFluid.filth, pawn);
            amountDeflated -= fgDef.fluidRequiredForOneUnit / fgDef.filthNecessaryForOneUnit;
        }
    }
}
