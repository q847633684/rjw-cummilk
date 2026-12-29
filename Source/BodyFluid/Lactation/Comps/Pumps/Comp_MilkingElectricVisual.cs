using BodyFluid.Core;
using BodyFluid.RJW;
using RimWorld;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

public class CompProperties_MilkingElectricVisual : CompProperties
{
    public CompProperties_MilkingElectricVisual() => compClass = typeof(Comp_MilkingElectricVisual);
}

/// <summary>电动挤奶台：机挤进行时活塞/罐体液位/胸泵软管与进度条同拍；叠层贴图走 BodyFluidMapVisualHelper。</summary>
public class Comp_MilkingElectricVisual : ThingComp
{
    const float StrokeCount = 7f;
    Pawn _cachedUser;
    Comp_PortableBreastPump _cachedPumpComp;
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

        Pawn user = bench.MilkingVisualUser ?? _cachedUser;
        if (user == null || !user.Spawned || user.Dead || !user.RaceProps.Humanlike) return;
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
        BodyFluidMapVisualHelper.DrawPiston(root, pistonTip, altitude);
        BodyFluidMapVisualHelper.DrawPiston(pistonTip, chestHub, altitude);

        Vector3 lateral = new Vector3(-toUser.z, 0f, toUser.x);
        float beat = bench.MilkingVisualProgress01 * StrokeCount;
        float wiggle = beat * Mathf.PI * 2f + bench.thingIDNumber * 0.03f;

        Vector3 hookL = root + new Vector3(-0.1f, 0f, -0.08f);
        Vector3 hookR = root + new Vector3(0.1f, 0f, -0.08f);
        Vector3 cupL = chestHub + lateral * -0.09f;
        Vector3 cupR = chestHub + lateral * 0.09f;

        float cupFill = bench.MilkingVisualProgress01;
        BodyFluidMapVisualHelper.DrawHose(cupL, hookL, altitude, wiggle);
        BodyFluidMapVisualHelper.DrawHose(cupR, hookR, altitude, wiggle + 1.7f);
        FuckMachineVisualHelper.DrawFillBar(cupL + new Vector3(0f, 0f, 0.05f), cupFill, altitude);
        FuckMachineVisualHelper.DrawFillBar(cupR + new Vector3(0f, 0f, 0.05f), cupFill, altitude);

        if (user != _cachedUser)
        {
            _cachedUser = user;
            _cachedPumpComp = Comp_PortableBreastPump.GetWornBreastPump(user)?.TryGetComp<Comp_PortableBreastPump>();
        }
        Comp_PortableBreastPump pumpComp = _cachedPumpComp;
        if (pumpComp != null)
        {
            Vector3 hook = root + new Vector3(0.12f, 0f, -0.1f);
            Vector3 cup = userPos + new Vector3(-0.1f, 0f, 0.12f);
            BodyFluidMapVisualHelper.DrawHose(cup, hook, altitude, wiggle + 0.9f);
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
            _cachedPumpComp = null;
            return;
        }

        _cachedUser = bench.MilkingVisualUser;
        if (_cachedUser != null && (!_cachedUser.Spawned || _cachedUser.Dead || !bench.VisualSessionMatches(_cachedUser)))
            _cachedUser = null;
        _cachedPumpComp = _cachedUser != null ? Comp_PortableBreastPump.GetWornBreastPump(_cachedUser)?.TryGetComp<Comp_PortableBreastPump>() : null;
        if (!parent.IsHashIntervalTick(105)) return;
        Pawn user = _cachedUser;
        if (user == null) return;
        BodyFluidVisualHelper.PulseActivityRemindExisting(user);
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
        => BodyFluidMapVisualHelper.DrawTankGauge(pos, TankFill01(bench), altitude);
}