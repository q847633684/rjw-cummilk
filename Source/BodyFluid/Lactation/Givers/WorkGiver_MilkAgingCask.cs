using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace BodyFluid.Lactation;

/// <summary>4.2 自动装填单产主极优母乳进恒温熟成乳桶。</summary>
public class WorkGiver_FillMilkAgingCask : WorkGiver_Scanner
{
    static ThingDef _caskDef;
    static JobDef _fillJobDef;

    static ThingDef CaskDef => _caskDef ??= DefDatabase<ThingDef>.GetNamedSilentFail("BodyFluid_MilkAgingCask");
    static JobDef FillJobDef => _fillJobDef ??= DefDatabase<JobDef>.GetNamedSilentFail("BodyFluid_FillMilkAgingCask");

    public override ThingRequest PotentialWorkThingRequest
        => CaskDef != null ? ThingRequest.ForDef(CaskDef) : ThingRequest.ForGroup(ThingRequestGroup.Nothing);

    public override PathEndMode PathEndMode => PathEndMode.Touch;

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (FillJobDef == null || pawn?.Map == null) return false;
        Comp_MilkAgingCask cask = t?.TryGetComp<Comp_MilkAgingCask>();
        if (cask == null || cask.ReadyToHarvest || cask.SpaceLeft <= 0) return false;
        if (t.IsForbidden(pawn) || t.IsBurning()) return false;
        if (!pawn.CanReserve(t, 1, -1, null, forced)) return false;

        if (cask.CurrentSpeedFactor <= 0.001f)
        {
            JobFailReason.Is("BadTemperature".Translate());
            return false;
        }

        if (FindEligibleMilk(pawn, cask) == null)
        {
            if (forced)
                JobFailReason.Is("BodyFluid.AgingCaskNoEligibleMilk".Translate());
            return false;
        }
        return true;
    }

    public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        Comp_MilkAgingCask cask = t?.TryGetComp<Comp_MilkAgingCask>();
        if (cask == null || FillJobDef == null) return null;
        Thing milk = FindEligibleMilk(pawn, cask);
        if (milk == null) return null;
        return JobMaker.MakeJob(FillJobDef, t, milk);
    }

    static Thing FindEligibleMilk(Pawn pawn, Comp_MilkAgingCask cask)
    {
        return GenClosest.ClosestThingReachable(
            pawn.Position,
            pawn.Map,
            ThingRequest.ForGroup(ThingRequestGroup.FoodSourceNotPlantOrTree),
            PathEndMode.ClosestTouch,
            TraverseParms.For(pawn),
            validator: x => !x.IsForbidden(pawn)
                && pawn.CanReserve(x)
                && cask.CanAcceptMilk(x, out _));
    }
}

/// <summary>4.2 自动从恒温熟成乳桶取出熟成完毕的臻选乳品。</summary>
public class WorkGiver_TakeAgedMilkFromCask : WorkGiver_Scanner
{
    static ThingDef _caskDef;
    static JobDef _takeJobDef;

    static ThingDef CaskDef => _caskDef ??= DefDatabase<ThingDef>.GetNamedSilentFail("BodyFluid_MilkAgingCask");
    static JobDef TakeJobDef => _takeJobDef ??= DefDatabase<JobDef>.GetNamedSilentFail("BodyFluid_TakeAgedMilkFromCask");

    public override ThingRequest PotentialWorkThingRequest
        => CaskDef != null ? ThingRequest.ForDef(CaskDef) : ThingRequest.ForGroup(ThingRequestGroup.Nothing);

    public override PathEndMode PathEndMode => PathEndMode.Touch;

    public override bool ShouldSkip(Pawn pawn, bool forced = false)
    {
        if (CaskDef == null || TakeJobDef == null || pawn?.Map == null) return true;
        List<Thing> casks = pawn.Map.listerThings.ThingsOfDef(CaskDef);
        for (int i = 0; i < casks.Count; i++)
        {
            if (casks[i]?.TryGetComp<Comp_MilkAgingCask>()?.ReadyToHarvest == true)
                return false;
        }
        return true;
    }

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        Comp_MilkAgingCask cask = t?.TryGetComp<Comp_MilkAgingCask>();
        if (cask == null || !cask.ReadyToHarvest || TakeJobDef == null) return false;
        if (t.IsForbidden(pawn) || t.IsBurning()) return false;
        return pawn.CanReserve(t, 1, -1, null, forced);
    }

    public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        return TakeJobDef != null ? JobMaker.MakeJob(TakeJobDef, t) : null;
    }
}
