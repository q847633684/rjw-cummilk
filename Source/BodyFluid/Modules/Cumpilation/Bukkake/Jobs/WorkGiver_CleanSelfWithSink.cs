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
        var hediffs = pawn?.health?.hediffSet?.hediffs;
        if (hediffs == null) return true;
        for (int i = 0; i < hediffs.Count; i++)
        {
            if (BukkakeUtility.IsSplashHediff(hediffs[i]))
                return false;
        }
        return true;
    }

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        // BUG-13：非建筑不再兜底 true；先做廉价检查（IsFluidSink / 污渍匹配），再做昂贵的 CanReserveAndReach。
        if (t is not Building potentialSink) return false;
        if (t.IsForbidden(pawn)) return false;
        if (!GatheringUtility.IsFluidSink(potentialSink)) return false;
        var hediffs = pawn.health?.hediffSet?.hediffs;
        if (hediffs == null) return false;
        bool supportsAny = false;
        for (int i = 0; i < hediffs.Count; i++)
        {
            Hediff h = hediffs[i];
            if (BukkakeUtility.IsSplashHediff(h) && BukkakeUtility.IsSupportedSink(h.def, potentialSink))
            {
                supportsAny = true;
                break;
            }
        }
        if (!supportsAny) return false;
        return pawn.CanReserveAndReach(t, PathEndMode.ClosestTouch, Danger.None);
    }

    public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        return JobMaker.MakeJob(DefOfs.Cumpilation_CleanSelfWithSink, pawn, t);
    }

}
