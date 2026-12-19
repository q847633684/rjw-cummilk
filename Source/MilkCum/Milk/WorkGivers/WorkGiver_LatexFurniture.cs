using System.Collections.Generic;
using MilkCum.Core;
using MilkCum.Milk.Buildings;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.WorkGivers;

public class WorkGiver_RefuelLatexPool : WorkGiver_Scanner
{
    public override ThingRequest PotentialWorkThingRequest
        => ThingRequest.ForGroup(ThingRequestGroup.BuildingArtificial);

    public override PathEndMode PathEndMode => PathEndMode.Touch;

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (t is not Building_LatexPool pool || !pool.allowAutoRefuel) return false;
        if (pool.storedAmount >= pool.MaxCapacity - 0.5f) return false;
        if (t.IsForbidden(pawn) || !pawn.CanReserve(t, 1, -1, null, forced)) return false;
        return FindFluidFor(pawn, pool) != null;
    }

    public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (t is not Building_LatexPool pool) return null;
        Thing fluid = FindFluidFor(pawn, pool);
        if (fluid == null) return null;
        Job job = JobMaker.MakeJob(MilkCumDefOf.MilkCum_RefuelLatexPool, pool, fluid);
        job.count = pool.SpaceRemainingFor(fluid);
        return job;
    }

    static Thing FindFluidFor(Pawn pawn, Building_LatexPool pool)
    {
        ThingDef wantDef = pool.fluidMode == PoolFluidMode.ActiveEssence
            ? MilkCumDefOf.MilkCum_LivingLatex
            : DefDatabase<ThingDef>.GetNamedSilentFail("Latex");
        if (wantDef == null) return null;

        return GenClosest.ClosestThingReachable(
            pool.Position,
            pool.Map,
            ThingRequest.ForDef(wantDef),
            PathEndMode.ClosestTouch,
            TraverseParms.For(pawn),
            9999f,
            t => !t.IsForbidden(pawn) && pawn.CanReserve(t) && pool.AcceptsFluidThing(t));
    }
}

public class JoyGiver_SoakLatexPool : JoyGiver
{
    public override Job TryGiveJob(Pawn pawn)
    {
        if (pawn?.Map?.listerBuildings == null || MilkCumDefOf.MilkCum_SoakLatexPool == null)
            return null;

        Building_LatexPool best = null;
        float bestDist = float.MaxValue;

        CheckDef(pawn, MilkCumDefOf.MilkCum_LatexPool, ref best, ref bestDist);
        CheckDef(pawn, MilkCumDefOf.MilkCum_LatexHotTub, ref best, ref bestDist);

        if (best == null) return null;
        IntVec3 cell = best.GetSoakCellFor(pawn);
        return JobMaker.MakeJob(MilkCumDefOf.MilkCum_SoakLatexPool, best, cell);
    }

    static void CheckDef(Pawn pawn, ThingDef def, ref Building_LatexPool best, ref float bestDist)
    {
        if (def == null) return;
        foreach (Building b in pawn.Map.listerBuildings.AllBuildingsColonistOfDef(def))
        {
            if (b is not Building_LatexPool pool) continue;
            if (pool.storedAmount <= 0.5f || pool.IsForbidden(pawn)) continue;
            if (pool.CurrentSoakerCount() >= pool.MaxSoakers) continue;
            if (pool.fluidMode == PoolFluidMode.ActiveEssence && pool.storedProducer != null)
            {
                Pawn ap = Comps.LatexAssimilationSystem.GetPawnAssimilationProducer(pawn);
                if (ap != null && ap != pool.storedProducer) continue;
            }
            if (!pawn.CanReach(pool, PathEndMode.Touch, Danger.Some)) continue;
            float dist = (pool.Position - pawn.Position).LengthHorizontalSquared;
            if (dist < bestDist)
            {
                bestDist = dist;
                best = pool;
            }
        }
    }
}

public class JoyGiver_UseLatexRecPod : JoyGiver
{
    public override Job TryGiveJob(Pawn pawn)
    {
        if (pawn?.Map?.listerBuildings == null || MilkCumDefOf.MilkCum_LatexRecreationPod == null || MilkCumDefOf.MilkCum_EnterLatexRecPod == null)
            return null;

        foreach (Building b in pawn.Map.listerBuildings.AllBuildingsColonistOfDef(MilkCumDefOf.MilkCum_LatexRecreationPod))
        {
            if (b is not Building_LatexRecreationPod pod) continue;
            if (!pod.IsPowered || pod.HasOccupant || pod.IsForbidden(pawn)) continue;
            if (!pawn.CanReserveAndReach(pod, PathEndMode.InteractionCell, Danger.Some)) continue;
            return JobMaker.MakeJob(MilkCumDefOf.MilkCum_EnterLatexRecPod, pod);
        }
        return null;
    }
}
