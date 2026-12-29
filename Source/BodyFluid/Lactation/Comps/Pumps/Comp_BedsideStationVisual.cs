using System.Collections.Generic;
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

public class CompProperties_BedsideStationVisual : CompProperties
{
    public CompProperties_BedsideStationVisual() => compClass = typeof(Comp_BedsideStationVisual);
}

/// <summary>床边集液站通电且床上小人便携泵抽吸时：胸泵软管与性爱机同款液位条（站内储存 + 泵瓶缓冲）。</summary>
public class Comp_BedsideStationVisual : ThingComp
{
    readonly List<(Pawn pawn, Comp_PortableBreastPump pump)> _hoseUsersScratch = new();
    CompPowerTrader _power;
    Comp_BedsideStationStorage _storage;
    CompFacility _facility;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        _power = parent.TryGetComp<CompPowerTrader>();
        _storage = parent.TryGetComp<Comp_BedsideStationStorage>();
        _facility = parent.TryGetComp<CompFacility>();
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

        if (_storage != null)
            BodyFluidMapVisualHelper.DrawTankGauge(root + new Vector3(-0.18f, 0f, 0.14f), _storage.StorageFill01, altitude);

        Map map = parent.Map;
        if (map == null) return;

        Vector3 hook = root + new Vector3(0.12f, 0f, -0.1f);

        for (int ui = 0; ui < _hoseUsersScratch.Count; ui++)
        {
            var (pawn, pumpComp) = _hoseUsersScratch[ui];
            if (pawn == null || !pawn.Spawned || pawn.Dead || pawn.Map != map) continue;
            if (pumpComp == null || !pumpComp.AutoPump) continue;

            Vector3 userPos = pawn.DrawPos;
            userPos.y = altitude;
            Vector3 cup = userPos + new Vector3(-0.1f, 0f, 0.12f);
            float wiggle = (Find.TickManager.TicksGame + pawn.thingIDNumber) * 0.17f;
            BodyFluidMapVisualHelper.DrawHose(cup, hook, altitude, wiggle);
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
        List<Thing> linked = _facility?.LinkedBuildings;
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
                if (pump?.TryGetComp<Comp_PortableBreastPump>() is not { AutoPump: true } pumpComp) continue;
                if (pawn.GetRoom() != parent.GetRoom()) continue;
                _hoseUsersScratch.Add((pawn, pumpComp));
                if (pulse)
                    BodyFluidVisualHelper.PulseActivityRemindExisting(pawn);
            }
        }
    }
}