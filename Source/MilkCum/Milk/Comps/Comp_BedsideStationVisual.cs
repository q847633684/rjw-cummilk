using System.Collections.Generic;
using MilkCum.Milk.Helpers;
using MilkCum.RJW;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Comps;

public class CompProperties_BedsideStationVisual : CompProperties
{
    public CompProperties_BedsideStationVisual() => compClass = typeof(Comp_BedsideStationVisual);
}

/// <summary>床边集液站通电且床上小人便携泵抽吸时：胸泵软管与性爱机同款液位条（站内储存 + 泵瓶缓冲）。</summary>
public class Comp_BedsideStationVisual : ThingComp
{
    readonly List<Pawn> _hoseUsersScratch = new();
    CompPowerTrader _power;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        _power = parent.TryGetComp<CompPowerTrader>();
        RefreshHoseUsers(pulse: false);
    }

    public override void PostDraw()
    {
        base.PostDraw();
        if (!parent.Spawned) return;
        if (_power != null && !_power.PowerOn) return;

        float altitude = AltitudeLayer.BuildingOnTop.AltitudeFor();
        Vector3 root = parent.DrawPos;
        root.y = altitude;

        var storage = parent.TryGetComp<Comp_BedsideStationStorage>();
        if (storage != null)
            MilkCumMapVisualHelper.DrawTankGauge(root + new Vector3(-0.18f, 0f, 0.14f), storage.StorageFill01, altitude);

        Map map = parent.Map;
        if (map == null) return;

        Vector3 hook = root + new Vector3(0.12f, 0f, -0.1f);

        for (int ui = 0; ui < _hoseUsersScratch.Count; ui++)
        {
            Pawn pawn = _hoseUsersScratch[ui];
            if (pawn == null || !pawn.Spawned || pawn.Dead || pawn.Map != map) continue;

            var pump = Comp_PortableBreastPump.GetWornBreastPump(pawn);
            var pumpComp = pump?.TryGetComp<Comp_PortableBreastPump>();
            if (pumpComp == null || !pumpComp.AutoPump) continue;

            Vector3 userPos = pawn.DrawPos;
            userPos.y = altitude;
            Vector3 cup = userPos + new Vector3(-0.1f, 0f, 0.12f);
            float wiggle = (Find.TickManager.TicksGame + pawn.thingIDNumber) * 0.17f;
            MilkCumMapVisualHelper.DrawHose(cup, hook, altitude, wiggle);
            FuckMachineVisualHelper.DrawFillBar(cup + new Vector3(0f, 0f, 0.06f), pumpComp.MaxSideStoredUnits(), altitude);
        }
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        RefreshHoseUsers(pulse: true);
    }

    void RefreshHoseUsers(bool pulse)
    {
        _hoseUsersScratch.Clear();
        if (!parent.Spawned) return;
        if (_power != null && !_power.PowerOn) return;

        Map map = parent.Map;
        if (map == null) return;
        CompFacility facility = parent.TryGetComp<CompFacility>();
        List<Thing> linked = facility?.LinkedBuildings;
        if (linked == null || linked.Count == 0) return;
        for (int i = 0; i < linked.Count; i++)
        {
            if (linked[i] is not Building_Bed bed || bed.Destroyed) continue;
            int slots = bed.SleepingSlotsCount;
            for (int slot = 0; slot < slots; slot++)
            {
                Pawn pawn = bed.GetCurOccupant(slot);
                if (pawn == null || !pawn.Spawned || pawn.Dead || pawn.Map != map) continue;
                if (PortablePumpBedDrainHelper.GetActiveBedsideStation(pawn) != parent) continue;
                var pump = Comp_PortableBreastPump.GetWornBreastPump(pawn);
                if (pump?.TryGetComp<Comp_PortableBreastPump>() is not { AutoPump: true }) continue;
                if (pawn.GetRoom() != parent.GetRoom()) continue;
                _hoseUsersScratch.Add(pawn);
                if (pulse)
                    BodyFluidVisualHelper.PulseActivityRemindExisting(pawn);
            }
        }
    }
}