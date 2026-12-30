using RimWorld;
using System.Collections.Generic;
using Verse;

namespace Cumpilation.Bukkake;

public class Hediff_CoverageController : HediffWithComps
{
    sealed class ControllerDefIndex
    {
        public readonly List<HediffDef> SpawnerDefs = new List<HediffDef>();
        public readonly HashSet<HediffDef> SpawnerSet = new HashSet<HediffDef>();
        public HediffCompProperties_SpawnOrAdjustControllerHediff SpawnProps;
    }

    static Dictionary<HediffDef, ControllerDefIndex> controllerIndex;

    public override bool TryMergeWith(Hediff other)
    {
        if (other == null || other.def != this.def)
        {
            return false;
        }
        CalculateSeverity();
        return true;
    }

    public override void TickInterval(int delta)
    {
        base.TickInterval(delta);

        // For Performance: Only check every hour for reduction.
        if (pawn != null && pawn.IsHashIntervalTick(60000 / 24, delta))
            CalculateSeverity();
    }

    static Dictionary<HediffDef, ControllerDefIndex> ControllerIndex()
    {
        if (controllerIndex != null) return controllerIndex;
        var built = new Dictionary<HediffDef, ControllerDefIndex>();
        List<HediffDef> all = DefDatabase<HediffDef>.AllDefsListForReading;
        for (int i = 0; i < all.Count; i++)
        {
            HediffDef hed = all[i];
            if (hed?.comps == null) continue;
            for (int c = 0; c < hed.comps.Count; c++)
            {
                if (hed.comps[c] is not HediffCompProperties_SpawnOrAdjustControllerHediff props || props.controller == null)
                    continue;
                if (!built.TryGetValue(props.controller, out ControllerDefIndex index))
                {
                    index = new ControllerDefIndex();
                    built[props.controller] = index;
                }
                if (index.SpawnerSet.Add(hed))
                    index.SpawnerDefs.Add(hed);
                index.SpawnProps ??= props;
            }
        }
        controllerIndex = built;
        return controllerIndex;
    }

    static ControllerDefIndex IndexFor(HediffDef controller)
    {
        if (controller == null) return null;
        ControllerIndex().TryGetValue(controller, out ControllerDefIndex index);
        return index;
    }

    public void CalculateSeverity()
    {
        HediffCompProperties_SpawnOrAdjustControllerHediff spawnProps = LookupMySpawnProperties();
        if (spawnProps == null)
        {
            ModLog.Debug($"Failed to find spawnProps for {this.def.defName}");
            return;
        }

        float totalSplashSeverity = 0f;
        ControllerDefIndex index = IndexFor(this.def);
        if (index != null && pawn?.health?.hediffSet?.hediffs != null)
        {
            List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
            for (int i = 0; i < hediffs.Count; i++)
            {
                Hediff hed = hediffs[i];
                if (hed != null && index.SpawnerSet.Contains(hed.def))
                    totalSplashSeverity += hed.Severity;
            }
        }

        this.Severity = totalSplashSeverity / spawnProps.summedSeverityRequiredForFullController;
        if (pawn != null)
            global::Cumpilation.Bukkake.Visuals.BukkakeTierCache.Refresh(pawn, this);
    }

    public override void PostRemoved()
    {
        base.PostRemoved();
        if (pawn != null)
            global::Cumpilation.Bukkake.Visuals.BukkakeTierCache.Remove(pawn, def);
    }

    public static List<HediffDef> FindHediffDefsThatSpawnController(HediffDef controller)
    {
        ControllerDefIndex index = IndexFor(controller);
        if (index == null) return new List<HediffDef>();
        return new List<HediffDef>(index.SpawnerDefs);
    }

    public static List<Hediff> FindHediffsThatSpawnController(HediffDef controller, Pawn carrier)
    {
        if (carrier == null || controller == null) return new List<Hediff>();

        ControllerDefIndex index = IndexFor(controller);
        var found = new List<Hediff>();
        if (index == null || carrier.health?.hediffSet?.hediffs == null) return found;
        List<Hediff> hediffs = carrier.health.hediffSet.hediffs;
        for (int i = 0; i < hediffs.Count; i++)
        {
            Hediff hed = hediffs[i];
            if (hed != null && index.SpawnerSet.Contains(hed.def))
                found.Add(hed);
        }
        return found;
    }

    HediffCompProperties_SpawnOrAdjustControllerHediff LookupMySpawnProperties()
    {
        return IndexFor(this.def)?.SpawnProps;
    }
}
