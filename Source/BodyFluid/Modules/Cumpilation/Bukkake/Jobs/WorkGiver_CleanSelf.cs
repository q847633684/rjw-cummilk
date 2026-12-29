using RimWorld;
using rjw;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Verse.AI;
using Verse;

namespace Cumpilation.Bukkake;

public class WorkGiver_CleanSelf : WorkGiver_Scanner
{
    public override PathEndMode PathEndMode
    {
        get
        {
            return PathEndMode.InteractionCell;
        }
    }

    public override Danger MaxPathDanger(Pawn pawn)
    {
        return Danger.Deadly;
    }

    public override ThingRequest PotentialWorkThingRequest
    {
        get
        {
            return ThingRequest.ForGroup(ThingRequestGroup.Pawn);
        }
    }

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
    {
        if (pawn != null)
            yield return pawn;
    }

    public override bool ShouldSkip(Pawn pawn, bool forced = false)
    {
        var hediffs = pawn?.health?.hediffSet?.hediffs;
        if (hediffs == null) return true;
        int minAge = 3 * 2500;
        for (int i = 0; i < hediffs.Count; i++)
        {
            Hediff h = hediffs[i];
            if (!BukkakeUtility.IsSplashHediff(h)) continue;
            if (forced || h.ageTicks > minAge)
                return false;
        }
        return true;
    }

    //conditions for self-cleaning job to be available
    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (pawn != t || !pawn.CanReserve(t, 1, -1, null, forced))
            return false;

        var hediffs = pawn.health?.hediffSet?.hediffs;
        if (hediffs == null) return false;
        int minAge = 3 * 2500;//3 hours in-game must have passed
        for (int i = 0; i < hediffs.Count; i++)
        {
            Hediff h = hediffs[i];
            if (!BukkakeUtility.IsSplashHediff(h)) continue;
            if (forced || h.ageTicks > minAge)
                return true;
        }
        return false;
    }

    public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        return JobMaker.MakeJob(DefOfs.Cumpilation_CleanSelf, pawn);
    }
}
