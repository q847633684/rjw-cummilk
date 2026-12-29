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

public class WorkGiver_RefuelLatexPool : WorkGiver_Scanner
{
    public override ThingRequest PotentialWorkThingRequest
        => ThingRequest.ForGroup(ThingRequestGroup.BuildingArtificial);

    public override PathEndMode PathEndMode => PathEndMode.Touch;

    public override bool ShouldSkip(Pawn pawn, bool forced = false)
    {
        var lister = pawn?.Map?.listerThings;
        if (lister == null) return true;
        bool hasPool = BodyFluidDefOf.BodyFluid_LatexPool != null && lister.ThingsOfDef(BodyFluidDefOf.BodyFluid_LatexPool).Count > 0;
        bool hasTub = BodyFluidDefOf.BodyFluid_LatexHotTub != null && lister.ThingsOfDef(BodyFluidDefOf.BodyFluid_LatexHotTub).Count > 0;
        return !hasPool && !hasTub;
    }

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
    {
        var lister = pawn?.Map?.listerThings;
        if (lister == null) yield break;
        if (BodyFluidDefOf.BodyFluid_LatexPool != null)
        {
            var pools = lister.ThingsOfDef(BodyFluidDefOf.BodyFluid_LatexPool);
            for (int i = 0; i < pools.Count; i++)
                yield return pools[i];
        }
        if (BodyFluidDefOf.BodyFluid_LatexHotTub != null)
        {
            var tubs = lister.ThingsOfDef(BodyFluidDefOf.BodyFluid_LatexHotTub);
            for (int i = 0; i < tubs.Count; i++)
                yield return tubs[i];
        }
    }

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (t is not Building_LatexPool pool || (!forced && !pool.allowAutoRefuel)) return false;
        if (pool.storedAmount >= pool.MaxCapacity - 0.5f) return false;
        if (t.IsForbidden(pawn) || !pawn.CanReserve(t, 1, -1, null, forced)) return false;
        return FindFluidFor(pawn, pool) != null;
    }

    public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (t is not Building_LatexPool pool) return null;
        Thing fluid = FindFluidFor(pawn, pool);
        if (fluid == null) return null;
        Job job = JobMaker.MakeJob(BodyFluidDefOf.BodyFluid_RefuelLatexPool, pool, fluid);
        job.count = pool.SpaceRemainingFor(fluid);
        return job;
    }

    static Thing FindFluidFor(Pawn pawn, Building_LatexPool pool)
    {
        ThingDef wantDef = pool.fluidMode == PoolFluidMode.ActiveEssence
            ? BodyFluidDefOf.BodyFluid_LivingLatex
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
        if (pawn?.Map?.listerBuildings == null || BodyFluidDefOf.BodyFluid_SoakLatexPool == null)
            return null;

        Building_LatexPool best = null;
        float bestDist = float.MaxValue;

        CheckDef(pawn, BodyFluidDefOf.BodyFluid_LatexPool, ref best, ref bestDist);
        CheckDef(pawn, BodyFluidDefOf.BodyFluid_LatexHotTub, ref best, ref bestDist);

        if (best == null) return null;
        IntVec3 cell = best.GetSoakCellFor(pawn);
        return JobMaker.MakeJob(BodyFluidDefOf.BodyFluid_SoakLatexPool, best, cell);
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
                Pawn ap = LatexAssimilationSystem.GetPawnAssimilationProducer(pawn);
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
        if (pawn?.Map?.listerBuildings == null || BodyFluidDefOf.BodyFluid_LatexRecreationPod == null || BodyFluidDefOf.BodyFluid_EnterLatexRecPod == null)
            return null;

        foreach (Building b in pawn.Map.listerBuildings.AllBuildingsColonistOfDef(BodyFluidDefOf.BodyFluid_LatexRecreationPod))
        {
            if (b is not Building_LatexRecreationPod pod) continue;
            if (!pod.IsPowered || pod.HasOccupant || pod.IsForbidden(pawn)) continue;
            if (!pawn.CanReserveAndReach(pod, PathEndMode.InteractionCell, Danger.Some)) continue;
            return JobMaker.MakeJob(BodyFluidDefOf.BodyFluid_EnterLatexRecPod, pod);
        }
        return null;
    }
}
