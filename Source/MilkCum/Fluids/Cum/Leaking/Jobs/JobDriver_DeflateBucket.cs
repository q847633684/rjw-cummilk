using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;
using Verse.AI;
using RimWorld;
using rjw;
using MilkCum.Fluids.Cum;
using MilkCum.Fluids.Cum.Common;
using MilkCum.Fluids.Cum.Gathering;

namespace MilkCum.Fluids.Cum.Leaking;

class JobDriver_DeflateBucket : JobDriver_DeflateClean
{
    float amountDeflated;

    public override void DoDeflate()
    {
        base.DoDeflate();
        IEnumerable<FluidsCumWithHediff> sources = CreateFluidList.GetSources(cumflationHediff);
        if (sources.TryRandomElementByWeight(source => source.fluidVolume, out FluidsCumWithHediff chosenFluid))
            SpawnCum(chosenFluid.sexFluid, chosenFluid);
        else
            SpawnCum(DefOfs.Cum);
    }

    void SpawnCum(SexFluidDef sexfluid, FluidsCumWithHediff fluid = null)
    {
        sexfluid ??= DefOfs.Cum;
        if (fluid == null)
        {
            ModLog.Debug("Creating placeholder fluid hediff");
            fluid = new FluidsCumWithHediff
            {
                sourcePawn = pawn,
                sexFluid = sexfluid,
                fluidVolume = 1f,
                fluidColor = new Color(1f, 1f, 1f),
                container = null,
                MfAnalCumEntry = null
            };
        }

        float deflateMult = TargetA.Thing?.TryGetComp<Comp_DeflateBucket>()?.deflateMult ?? 1f;
        float newamountDeflated = Math.Max((fluid.fluidVolume - FluidUtility.GetCumflationFluidCapacity(fluid)) / 10f, 1f) * 5f * deflateMult * Settings.DeflateMult;
        amountDeflated += newamountDeflated;
        FluidGatheringDef fgDef = GatheringUtility.LookupFluidGatheringDef(sexfluid);
        if (fgDef == null)
        {
            Log.Warning($"[MilkCum] No FluidGatheringDef for fluid '{sexfluid?.defName ?? "null"}' in DeflateBucket, skipping spawn.");
            return;
        }
        ModLog.Debug($"deflating {amountDeflated}, new: {newamountDeflated}, capacity: {FluidUtility.GetCumflationFluidCapacity(fluid)}, mult {deflateMult}, per item {fgDef.fluidRequiredForOneUnit}");

        if (fluid.container != null)
        {
            ModLog.Debug("removing from cum lists");
            Hediff containinghediff = fluid.container;
            if (MenstruationFluidsReflection.TryGetFluidsCumComp(containinghediff, out var fluidInCumhold))
            {
                object fluidReference = fluid.MfAnalCumEntry
                    ?? MenstruationFluidsReflection.FindAnalEntryBySourcePawn(fluidInCumhold, fluid.sourcePawn, highestVolume: true);
                if (fluidReference == null)
                    Log.Error("Couldn't find fluid in anal list");
                else
                {
                    MenstruationFluidsReflection.ReadFluidsCumEntry(fluidReference, out _, out _, out float curVol, out _);
                    float newVol = curVol - newamountDeflated;
                    if (newVol <= 0f)
                    {
                        Log.Warning($"[MilkCum] deflated too much: {newamountDeflated} now at {newVol}");
                        newVol = 0f;
                    }

                    MenstruationFluidsReflection.SetFluidVolume(fluidReference, newVol);
                    MenstruationFluidsReflection.AddToTotalCumVolumeAnal(fluidInCumhold, newVol - curVol);
                    ModLog.Debug($"Remove successful, now at {newVol}");
                }

                var next = MenstruationFluidsReflection.InvokeSetAnalCumflatedStage(fluidInCumhold);
                if (next != null) cumflationHediff = next;
            }
            else if (containinghediff.def is HediffDef_SexPart sexPart && sexPart.genitalFamily == GenitalFamily.Vagina)
            {
                HediffComp vaginalCumhold = RjwMenstruationCoreReflection.TryGetMenstruationComp(containinghediff);
                object fluidReference = MenstruationFluidsReflection.FindVaginalEntryBySourcePawn(vaginalCumhold, fluid.sourcePawn, highestVolume: true);
                if (fluidReference == null)
                    Log.Error("Couldn't find fluid in vaginal list");
                else
                {
                    MenstruationFluidsReflection.ReduceVaginalCumVolume(fluidReference, newamountDeflated);
                    float volAfter = RjwMenstruationCoreReflection.GetCumVolume(fluidReference);
                    if (volAfter == 0f)
                        Log.Warning($"[MilkCum] deflated too much: {newamountDeflated} now at {volAfter}");
                    else
                        ModLog.Debug($"Remove successful, now at {volAfter}");
                    cumflationHediff = MenstruationFluidsReflection.InvokeSetVaginalCumflatedStage(vaginalCumhold);
                }
            }
            else
                Log.Error("[MilkCum] Did not find valid heddiff to remove cum from");
        }

        while (amountDeflated >= fgDef.fluidRequiredForOneUnit)
        {
            Thing thing = ThingMaker.MakeThing(fgDef.thingDef);
            GenPlace.TryPlaceThing(thing, job.GetTarget(TargetIndex.A).Cell, pawn.Map, ThingPlaceMode.Near);
            pawn.Reserve(thing, job, 1, -1, null);
            amountDeflated -= fgDef.fluidRequiredForOneUnit;
        }
    }
}
