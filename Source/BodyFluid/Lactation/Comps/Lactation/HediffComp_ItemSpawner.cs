using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace BodyFluid.Lactation;

public class HediffCompProperties_ItemSpawner : HediffCompProperties
{
    public float DaysForItemSpawning;
    public ThingDef thingToSpawn;
    public int spawnCount = 1;
    public HediffDef PreventedByHediff;

    public HediffCompProperties_ItemSpawner() => compClass = typeof(HediffComp_ItemSpawner);
}

/// <summary>振动器高潮周期掉落潮吹液等（自 S16 Extensions 收编；默认 <c>BodyFluid_GirlCum</c>）。</summary>
public class HediffComp_ItemSpawner : HediffComp
{
    int spawningTicker;

    HediffCompProperties_ItemSpawner Props => (HediffCompProperties_ItemSpawner)props;

    public override void CompPostTickInterval(ref float severityAdjustment, int delta)
    {
        base.CompPostTickInterval(ref severityAdjustment, delta);
        int threshold = Mathf.RoundToInt(Props.DaysForItemSpawning * GenDate.TicksPerDay);
        if (threshold <= 0) return;
        spawningTicker += delta;
        while (spawningTicker >= threshold)
        {
            spawningTicker -= threshold;
            if (!TrySpawnItemOnce()) break;
        }
    }

    public override void CompExposeData()
    {
        base.CompExposeData();
        Scribe_Values.Look(ref spawningTicker, "spawningTicker", 0);
    }

    bool TrySpawnItemOnce()
    {
        var pawn = parent?.pawn;
        if (pawn == null || pawn.Map == null || pawn.Downed)
            return false;
        if (pawn.Faction != Faction.OfPlayer && !(pawn.IsPrisoner && pawn.Map.IsPlayerHome))
            return false;
        if (Props.PreventedByHediff != null &&
            pawn.health?.hediffSet?.hediffs != null &&
            pawn.health.hediffSet.hediffs.Any(h => h.def == Props.PreventedByHediff))
            return false;
        if (Props.thingToSpawn == null)
            return false;

        var thing = ThingMaker.MakeThing(Props.thingToSpawn);
        thing.stackCount = Props.spawnCount;
        GenPlace.TryPlaceThing(thing, pawn.Position, pawn.Map, ThingPlaceMode.Near);
        return true;
    }
}