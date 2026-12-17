using System.Linq;
using RimWorld;
using Verse;

namespace MilkCum.Milk.Comps;

public class HediffCompProperties_ItemSpawner : HediffCompProperties
{
    public float DaysForItemSpawning;
    public ThingDef thingToSpawn;
    public int spawnCount = 1;
    public HediffDef PreventedByHediff;

    public HediffCompProperties_ItemSpawner() => compClass = typeof(HediffComp_ItemSpawner);
}

/// <summary>振动器高潮周期掉落妹汁等（自 S16 Extensions 收编；默认 <c>MilkCum_GirlCum</c>）。</summary>
public class HediffComp_ItemSpawner : HediffComp
{
    int spawningTicker;

    HediffCompProperties_ItemSpawner Props => (HediffCompProperties_ItemSpawner)props;

    public override void CompPostTick(ref float severityAdjustment)
    {
        SpawnItemIfReady();
    }

    public override void CompExposeData()
    {
        base.CompExposeData();
        Scribe_Values.Look(ref spawningTicker, "spawningTicker", 0);
    }

    void SpawnItemIfReady()
    {
        if (spawningTicker < Props.DaysForItemSpawning * GenDate.TicksPerDay)
        {
            spawningTicker++;
            return;
        }

        spawningTicker = 0;
        var pawn = parent.pawn;
        if (pawn.Map == null || pawn.Downed)
            return;
        if (pawn.Faction != Faction.OfPlayer && !(pawn.IsPrisoner && pawn.Map.IsPlayerHome))
            return;
        if (Props.PreventedByHediff != null &&
            pawn.health.hediffSet.hediffs.Any(h => h.def == Props.PreventedByHediff))
            return;
        if (Props.thingToSpawn == null)
            return;

        var thing = ThingMaker.MakeThing(Props.thingToSpawn);
        thing.stackCount = Props.spawnCount;
        GenPlace.TryPlaceThing(thing, pawn.Position, pawn.Map, ThingPlaceMode.Near);
    }
}