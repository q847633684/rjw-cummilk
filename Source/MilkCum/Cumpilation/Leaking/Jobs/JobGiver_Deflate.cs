using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace Cumpilation.Leaking;

public class JobGiver_Deflate : ThinkNode_JobGiver
{
    /// <summary>隐私检测复用，避免每个候选 new List。</summary>
    private static readonly List<Pawn> PrivacyExcludeScratch = new();

    protected override Job TryGiveJob(Pawn pawn)
    {
        if (pawn.TryGetComp(out Comp_SealCum comp) && !comp.CanStartDeflateJob())
            return null;
        if (Settings.EnableAutoDeflateBucket && TryFindBucketFor(pawn, out Thing bucket))
            return JobMaker.MakeJob(DefOfs.DeflateBucket, bucket);
        if (Settings.EnableAutoDeflateClean && TryFindCleanFor(pawn, out Thing clean))
            return JobMaker.MakeJob(DefOfs.DeflateClean, clean);
        if (Settings.EnableAutoDeflateDirty && TryFindDirtyFor(pawn, out IntVec3 cell))
            return JobMaker.MakeJob(DefOfs.DeflateDirty, cell);
        return null;
    }

    private bool TryFindBucketFor(Pawn pawn, out Thing thing)
    {
        return TryFindDeflateTarget(
            pawn,
            ThingDefsDeflate.bucketDefs,
            extraValidator: null,
            t => (t.TryGetComp<Comp_DeflateBucket>()?.deflateMult ?? 1f) * 100f,
            out thing);
    }

    private bool TryFindCleanFor(Pawn pawn, out Thing thing)
    {
        return TryFindDeflateTarget(
            pawn,
            ThingDefsDeflate.cleanDefs,
            extraValidator: null,
            t => t.TryGetComp<Comp_DeflateClean>()?.deflateRate ?? 1f,
            out thing);
    }

    private static bool TryFindDeflateTarget(
        Pawn pawn,
        IEnumerable<ThingDef> defs,
        Predicate<Thing> extraValidator,
        Func<Thing, float> basePriority,
        out Thing thing)
    {
        thing = null;
        if (pawn?.Map == null || defs == null) return false;
        var things = new List<Thing>();
        foreach (ThingDef thingDef in defs)
            things.AddRange(pawn.MapHeld.listerThings.ThingsOfDef(thingDef));
        thing = GenClosest.ClosestThing_Global_Reachable(
            pawn.Position,
            pawn.Map,
            things,
            PathEndMode.OnCell,
            TraverseParms.For(pawn),
            Settings.AutoDeflateMaxDistance,
            t =>
            {
                if ((int)t.Position.GetDangerFor(pawn, pawn.MapHeld) > (int)Danger.None) return false;
                if (t.IsForbidden(pawn) || !pawn.CanReserve(t)) return false;
                return extraValidator == null || extraValidator(t);
            },
            t =>
            {
                float priority = basePriority(t);
                if (Settings.EnablePrivacy)
                {
                    PrivacyExcludeScratch.Clear();
                    PrivacyExcludeScratch.Add(pawn);
                    if (!LeakCum_PrivacyUtil.CanSeeDeflateSpot(PrivacyExcludeScratch, t.Position, t.MapHeld, out _))
                        priority += 10f;
                }
                return priority;
            });
        return thing != null;
    }

    private bool TryFindDirtyFor(Pawn pawn, out IntVec3 cell)
    {
        Map map = pawn.Map;
        IntVec3 position = pawn.Position;
        if (IsValidCell(pawn, position))
        {
            cell = position;
            return true;
        }
        for (int i = 0; i < 2; i++)
        {
            int radius = (i == 0) ? 4 : 12;
            if (CellFinder.TryRandomClosewalkCellNear(position, map, radius, out var result, c => IsValidCell(pawn, c)))
            {
                cell = result;
                return true;
            }
        }
        cell = CellFinder.RandomClosewalkCellNearNotForbidden(pawn, 4, c => IsValidCell(pawn, c));
        return IsValidCell(pawn, cell);
    }

    private static bool IsValidCell(Pawn pawn, IntVec3 cell)
    {
        if (!cell.IsForbidden(pawn) && !cell.GetTerrain(pawn.Map).avoidWander)
            return pawn.CanReserve(cell);
        return false;
    }
}
