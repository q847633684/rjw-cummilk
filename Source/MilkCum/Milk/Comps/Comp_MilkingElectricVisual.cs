using MilkCum.Core;
using MilkCum.Milk.Helpers;
using MilkCum.Milk.Jobs;
using MilkCum.RJW;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Comps;

public class CompProperties_MilkingElectricVisual : CompProperties
{
    public CompProperties_MilkingElectricVisual() => compClass = typeof(Comp_MilkingElectricVisual);
}

/// <summary>电动挤奶台：机挤进行时活塞/罐体液位/胸泵软管与进度条同拍；叠层贴图走 MilkCumMapVisualHelper。</summary>
public class Comp_MilkingElectricVisual : ThingComp
{
    const float StrokeCount = 7f;
    Pawn _cachedUser;
    CompPowerTrader _power;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        _power = parent.TryGetComp<CompPowerTrader>();
    }

    public override void PostDraw()
    {
        base.PostDraw();
        if (parent is not Building_Milking bench || !bench.Spawned) return;
        if (_power != null && !_power.PowerOn) return;

        float altitude = AltitudeLayer.BuildingOnTop.AltitudeFor();
        Vector3 root = bench.DrawPos;
        root.y = altitude;

        MilkingElectricVisualHelper.DrawTankGauge(bench, root + new Vector3(-0.18f, 0f, 0.14f), altitude);

        Pawn user = _cachedUser;
        if (user == null || !user.Spawned || user.Dead || !user.IsAdult() || !user.RaceProps.Humanlike) return;
        if (!bench.VisualSessionMatches(user)) return;

        Vector3 userPos = user.DrawPos;
        userPos.y = altitude;
        Vector3 toUser = userPos - root;
        toUser.y = 0f;
        if (toUser.sqrMagnitude < 1e-4f) toUser = Vector3.forward;
        toUser.Normalize();

        float phase = Mathf.Sin(bench.MilkingVisualProgress01 * Mathf.PI * 2f * StrokeCount);
        Vector3 pistonTip = root + toUser * (0.11f + phase * 0.085f);
        Vector3 chestHub = userPos + toUser * 0.1f;
        MilkCumMapVisualHelper.DrawPiston(root, pistonTip, altitude);
        MilkCumMapVisualHelper.DrawPiston(pistonTip, chestHub, altitude);

        Vector3 lateral = new Vector3(-toUser.z, 0f, toUser.x);
        float beat = bench.MilkingVisualProgress01 * StrokeCount;
        float wiggle = beat * Mathf.PI * 2f + bench.thingIDNumber * 0.03f;

        Vector3 hookL = root + new Vector3(-0.1f, 0f, -0.08f);
        Vector3 hookR = root + new Vector3(0.1f, 0f, -0.08f);
        Vector3 cupL = chestHub + lateral * -0.09f;
        Vector3 cupR = chestHub + lateral * 0.09f;

        float cupFill = bench.MilkingVisualProgress01;
        Vector3 hoseStartL = LatexPortVisualHelper.ResolveHoseStart(user, LatexPortVisualHelper.PortKind.Chest, cupL, altitude);
        Vector3 hoseStartR = LatexPortVisualHelper.ResolveHoseStart(user, LatexPortVisualHelper.PortKind.Chest, cupR, altitude);
        MilkCumMapVisualHelper.DrawHose(hoseStartL, hookL, altitude, wiggle);
        MilkCumMapVisualHelper.DrawHose(hoseStartR, hookR, altitude, wiggle + 1.7f);
        FuckMachineVisualHelper.DrawFillBar(cupL + new Vector3(0f, 0f, 0.05f), cupFill, altitude);
        FuckMachineVisualHelper.DrawFillBar(cupR + new Vector3(0f, 0f, 0.05f), cupFill, altitude);

        var pump = Comp_PortableBreastPump.GetWornBreastPump(user);
        var pumpComp = pump?.TryGetComp<Comp_PortableBreastPump>();
        if (pumpComp != null)
        {
            Vector3 hook = root + new Vector3(0.12f, 0f, -0.1f);
            Vector3 cup = userPos + new Vector3(-0.1f, 0f, 0.12f);
            Vector3 hoseStart = LatexPortVisualHelper.ResolveHoseStart(user, LatexPortVisualHelper.PortKind.Chest, cup, altitude);
            MilkCumMapVisualHelper.DrawHose(hoseStart, hook, altitude, wiggle + 0.9f);
            FuckMachineVisualHelper.DrawFillBar(cup + new Vector3(0f, 0f, 0.06f), pumpComp.MaxSideStoredUnits(), altitude);
        }
    }

    public override void CompTick()
    {
        base.CompTick();
        if (parent is not Building_Milking bench || !bench.Spawned || !parent.IsHashIntervalTick(15)) return;
        if (_power != null && !_power.PowerOn)
        {
            _cachedUser = null;
            return;
        }

        _cachedUser = GetActiveUser(bench);
        if (!parent.IsHashIntervalTick(105)) return;
        Pawn user = _cachedUser;
        if (user == null || !user.IsAdult()) return;
        BodyFluidVisualHelper.PulseActivityRemindExisting(user);
    }

    static Pawn GetActiveUser(Building_Milking bench)
    {
        Map map = bench.Map;
        if (map == null) return null;
        foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
        {
            if (!pawn.Spawned || pawn.Dead || pawn.Map != map) continue;
            if (pawn.Position != bench.Position) continue;
            if (pawn.jobs?.curDriver is not JobDriver_MilkCumMilk driver) continue;
            if (driver.MilkBuilding != bench) continue;
            return pawn;
        }
        return null;
    }
}

public static class MilkingElectricVisualHelper
{
    public static float TankFill01(Building_Milking bench)
    {
        if (bench == null) return 0f;
        var group = bench.GetSlotGroup();
        if (group == null) return 0f;
        int stacks = 0;
        foreach (Thing t in group.HeldThings)
            stacks += t.stackCount;
        int cap = Mathf.Max(1, bench.OccupiedRect().Area * Mathf.Max(1, bench.def.building.maxItemsInCell));
        return Mathf.Clamp01(stacks / (float)cap);
    }

    public static void DrawTankGauge(Building_Milking bench, Vector3 pos, float altitude)
        => MilkCumMapVisualHelper.DrawTankGauge(pos, TankFill01(bench), altitude);
}