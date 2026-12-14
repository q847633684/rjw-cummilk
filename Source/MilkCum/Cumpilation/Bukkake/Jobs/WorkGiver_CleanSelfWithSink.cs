using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Verse.AI;
using Verse;
using Cumpilation.Gathering;

namespace Cumpilation.Bukkake;

public class WorkGiver_CleanSelfWithSink : WorkGiver_Scanner
{

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
    {
        // BUG-13/OPT-06：删除无用的 DefDatabase 死语句；改 listerBuildings，避免全图 spawnedThings 扫描。
        return pawn.Map.listerBuildings.allBuildingsColonist
            .Where(thing => thing.def.HasModExtension<FluidGatheringBuilding>());
    }

    public override PathEndMode PathEndMode => PathEndMode.ClosestTouch;
    public override bool ShouldSkip(Pawn pawn, bool forced = false)
    {
        return !pawn.health.hediffSet.hediffs.Any(hed => BukkakeUtility.IsSplashHediff(hed));
    }

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        // BUG-13：非建筑不再兜底 true；补 IsForbidden / CanReserve / CanReach 前置校验。
        if (t is not Building potentialSink) return false;
        if (t.IsForbidden(pawn)) return false;
        if (!pawn.CanReserveAndReach(t, PathEndMode.ClosestTouch, Danger.None)) return false;
        if (!GatheringUtility.IsFluidSink(potentialSink)) return false;
        return BukkakeUtility.SplashesOnPawn(pawn)
            .Any(hed => BukkakeUtility.IsSupportedSink(hed.def, potentialSink));
    }

    public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        return JobMaker.MakeJob(DefOfs.Cumpilation_CleanSelfWithSink, pawn, t);
    }

}
