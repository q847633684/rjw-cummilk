using System.Collections.Generic;
using BodyFluid.Core;
using RimWorld;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Latex;

public class WorkGiver_RefuelLivingLatexTube : WorkGiver_Scanner
{
    public override ThingRequest PotentialWorkThingRequest
        => ThingRequest.ForDef(BodyFluidDefOf.BodyFluid_LivingLatexTube);

    public override PathEndMode PathEndMode => PathEndMode.InteractionCell;

    public override bool ShouldSkip(Pawn pawn, bool forced = false)
    {
        if (BodyFluidDefOf.BodyFluid_LivingLatex == null || BodyFluidDefOf.BodyFluid_LivingLatexTube == null)
            return true;
        var lister = pawn?.Map?.listerThings;
        if (lister == null) return true;
        return lister.ThingsOfDef(BodyFluidDefOf.BodyFluid_LivingLatex).Count == 0
               || lister.ThingsOfDef(BodyFluidDefOf.BodyFluid_LivingLatexTube).Count == 0;
    }

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (t is not Building_LivingLatexTube tube || !tube.Spawned || tube.Destroyed) return false;
        if (tube.IsForbidden(pawn)) return false;
        if (!forced && !tube.allowAutoRefuel) return false;
        if (tube.SpaceRemainingInt <= 0) return false;
        if (!pawn.CanReserve(tube, 1, -1, null, forced)) return false;
        return FindBestLatexForTube(pawn, tube) != null;
    }

    public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (t is not Building_LivingLatexTube tube) return null;
        Thing fluid = FindBestLatexForTube(pawn, tube);
        if (fluid == null) return null;
        Job job = JobMaker.MakeJob(BodyFluidDefOf.BodyFluid_RefuelLivingLatexTube, tube, fluid);
        job.count = System.Math.Min(tube.SpaceRemainingFor(fluid), fluid.stackCount);
        return job;
    }

    static Thing FindBestLatexForTube(Pawn pawn, Building_LivingLatexTube tube)
    {
        ThingDef latexDef = BodyFluidDefOf.BodyFluid_LivingLatex;
        if (latexDef == null || pawn?.Map?.listerThings == null) return null;

        List<Thing> candidates = pawn.Map.listerThings.ThingsOfDef(latexDef);
        if (candidates == null || candidates.Count == 0) return null;

        HashSet<Pawn> neededDamagedProducers = null;
        if (tube.storedAmount <= 0.01f && tube.targetProducer == null)
        {
            neededDamagedProducers = CollectDamagedSuitProducers(pawn.Map);
        }

        Thing bestPriority = null;
        float bestPriorityDist = float.MaxValue;
        Thing bestFallback = null;
        float bestFallbackDist = float.MaxValue;

        for (int i = 0; i < candidates.Count; i++)
        {
            Thing item = candidates[i];
            if (!item.Spawned || item.IsForbidden(pawn)) continue;
            if (!tube.AcceptsFluidThing(item)) continue;
            if (!pawn.CanReserve(item)) continue;
            if (!pawn.CanReach(item, PathEndMode.ClosestTouch, Danger.Some)) continue;

            float d = item.Position.DistanceToSquared(tube.Position) - BodyFluid.Fluids.CatheterLinkUtility.WorkSiteBias(pawn, item.Position);
            Pawn prod = item.TryGetComp<Comp_ShowProducer>()?.producer;
            bool isPriority = neededDamagedProducers != null && prod != null && neededDamagedProducers.Contains(prod);
            if (isPriority)
            {
                if (d < bestPriorityDist)
                {
                    bestPriorityDist = d;
                    bestPriority = item;
                }
            }
            else if (d < bestFallbackDist)
            {
                bestFallbackDist = d;
                bestFallback = item;
            }
        }
        return bestPriority ?? bestFallback;
    }

    static HashSet<Pawn> CollectDamagedSuitProducers(Map map)
    {
        var set = new HashSet<Pawn>();
        List<Pawn> colonists = map?.mapPawns?.FreeColonistsSpawned;
        if (colonists == null) return set;
        for (int i = 0; i < colonists.Count; i++)
        {
            List<Apparel> worn = colonists[i]?.apparel?.WornApparel;
            if (worn == null) continue;
            for (int j = 0; j < worn.Count; j++)
            {
                Apparel ap = worn[j];
                if (ap?.def?.useHitPoints != true || ap.HitPoints >= ap.MaxHitPoints) continue;
                if (ap.TryGetComp<Comp_LivingLatexSuit>() == null) continue;
                Pawn prod = ap.TryGetComp<Comp_ShowProducer>()?.producer;
                if (prod != null) set.Add(prod);
            }
        }
        return set;
    }
}

public class WorkGiver_RefuelFluidFeedMachine : WorkGiver_Scanner
{
    public override ThingRequest PotentialWorkThingRequest
        => ThingRequest.ForDef(BodyFluidDefOf.BodyFluid_FluidFeedMachine);

    public override PathEndMode PathEndMode => PathEndMode.InteractionCell;

    public override bool ShouldSkip(Pawn pawn, bool forced = false)
    {
        if (BodyFluidDefOf.BodyFluid_FluidFeedMachine == null) return true;
        var lister = pawn?.Map?.listerThings;
        return lister == null || lister.ThingsOfDef(BodyFluidDefOf.BodyFluid_FluidFeedMachine).Count == 0;
    }

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (t is not Building_FluidFeedMachine machine || !machine.Spawned || machine.Destroyed) return false;
        if (machine.IsForbidden(pawn)) return false;
        if (!forced && !machine.allowAutoRefuel) return false;
        if (machine.NutritionRemaining <= 0.05f) return false;
        if (!pawn.CanReserve(machine, 1, -1, null, forced)) return false;
        return FindBestFluidForMachine(pawn, machine) != null;
    }

    public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (t is not Building_FluidFeedMachine machine) return null;
        Thing fluid = FindBestFluidForMachine(pawn, machine);
        if (fluid == null) return null;
        Job job = JobMaker.MakeJob(BodyFluidDefOf.BodyFluid_RefuelFluidFeedMachine, machine, fluid);
        job.count = System.Math.Min(System.Math.Max(1, machine.NeededUnitsFor(fluid)), fluid.stackCount);
        return job;
    }

    static Thing FindBestFluidForMachine(Pawn pawn, Building_FluidFeedMachine machine)
    {
        DefModExtension_FluidFeedMachine ext = machine.def.GetModExtension<DefModExtension_FluidFeedMachine>();
        if (ext?.acceptedFluids == null || pawn?.Map?.listerThings == null) return null;

        Thing best = null;
        float bestDist = float.MaxValue;

        for (int e = 0; e < ext.acceptedFluids.Count; e++)
        {
            string defName = ext.acceptedFluids[e]?.thingDefName;
            if (defName.NullOrEmpty()) continue;
            ThingDef td = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            if (td == null) continue;

            List<Thing> items = pawn.Map.listerThings.ThingsOfDef(td);
            for (int i = 0; i < items.Count; i++)
            {
                Thing item = items[i];
                if (!item.Spawned || item.IsForbidden(pawn)) continue;
                if (!machine.AcceptsFluidThing(item)) continue;
                if (!pawn.CanReserve(item)) continue;
                if (!pawn.CanReach(item, PathEndMode.ClosestTouch, Danger.Some)) continue;

                float d = item.Position.DistanceToSquared(machine.Position) - BodyFluid.Fluids.CatheterLinkUtility.WorkSiteBias(pawn, item.Position);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = item;
                }
            }
        }
        return best;
    }
}

/// <summary>
/// Auto-routes hungry colonists wearing a locked oral-blocking hood to a loaded feeding machine hose port.
/// </summary>
public class WorkGiver_UseFluidFeedMachine : WorkGiver_Scanner
{
    public override ThingRequest PotentialWorkThingRequest
        => ThingRequest.ForDef(BodyFluidDefOf.BodyFluid_FluidFeedMachine);

    public override PathEndMode PathEndMode => PathEndMode.InteractionCell;

    public override bool ShouldSkip(Pawn pawn, bool forced = false)
    {
        if (BodyFluidDefOf.BodyFluid_FluidFeedMachine == null) return true;
        if (pawn?.needs?.food == null || pawn.Drafted) return true;
        if (pawn.needs.food.CurCategory < HungerCategory.Hungry) return true;
        if (!Building_FluidFeedMachine.IsMouthBlockedByApparel(pawn)) return true;
        var lister = pawn.Map?.listerThings;
        return lister == null || lister.ThingsOfDef(BodyFluidDefOf.BodyFluid_FluidFeedMachine).Count == 0;
    }

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (t is not Building_FluidFeedMachine machine || !machine.Spawned || machine.Destroyed) return false;
        if (pawn?.needs?.food == null || pawn.Drafted) return false;
        if (pawn.needs.food.CurCategory < HungerCategory.Hungry) return false;
        if (!Building_FluidFeedMachine.IsMouthBlockedByApparel(pawn)) return false;
        if (machine.IsForbidden(pawn)) return false;
        if (!machine.HasUsableFluidFor(pawn, forced: false)) return false;
        if (!pawn.CanReserve(machine, 1, -1, null, forced)) return false;
        return pawn.CanReach(machine.InteractionCell, PathEndMode.OnCell, Danger.Some);
    }

    public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        return JobMaker.MakeJob(BodyFluidDefOf.BodyFluid_UseFluidFeedMachine, t);
    }
}
