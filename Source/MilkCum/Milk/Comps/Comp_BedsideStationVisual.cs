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
            Vector3 hoseStart = LatexPortVisualHelper.ResolveHoseStart(pawn, LatexPortVisualHelper.PortKind.Chest, cup, altitude);
            MilkCumMapVisualHelper.DrawHose(hoseStart, hook, altitude, wiggle);
            FuckMachineVisualHelper.DrawFillBar(cup + new Vector3(0f, 0f, 0.06f), pumpComp.MaxSideStoredUnits(), altitude);

            var genPump = Comp_PortableGenitalPumpBase.GetWornGenitalPump(pawn);
            var genComp = genPump?.TryGetComp<Comp_PortableGenitalPumpBase>();
            if (genComp != null && genComp.AutoPump && LatexPortVisualHelper.WearingPort(pawn, LatexPortVisualHelper.PortKind.Crotch))
            {
                Vector3 groin = userPos + new Vector3(0f, 0f, -0.08f);
                Vector3 crotchStart = LatexPortVisualHelper.ResolveHoseStart(pawn, LatexPortVisualHelper.PortKind.Crotch, groin, altitude);
                MilkCumMapVisualHelper.DrawHose(crotchStart, hook, altitude, wiggle + 2.1f);
            }
        }
    }

    public override void CompTick()
    {
        base.CompTick();
        if (!parent.Spawned || !parent.IsHashIntervalTick(15)) return;
        if (_power != null && !_power.PowerOn)
        {
            _hoseUsersScratch.Clear();
            return;
        }

        Map map = parent.Map;
        if (map == null) return;
        _hoseUsersScratch.Clear();
        bool pulseThisTick = parent.IsHashIntervalTick(105);
        foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
        {
            if (!pawn.Spawned || pawn.Dead || pawn.Map != map) continue;
            if (PortablePumpBedDrainHelper.GetActiveBedsideStation(pawn) != parent) continue;
            var pump = Comp_PortableBreastPump.GetWornBreastPump(pawn);
            if (pump?.TryGetComp<Comp_PortableBreastPump>() is not { AutoPump: true }) continue;
            if (pawn.GetRoom() != parent.GetRoom()) continue;
            _hoseUsersScratch.Add(pawn);
            if (pulseThisTick)
                BodyFluidVisualHelper.PulseActivityRemindExisting(pawn);
        }
    }
}