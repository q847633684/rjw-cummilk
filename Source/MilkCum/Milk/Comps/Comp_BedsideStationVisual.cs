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
    public override void PostDraw()
    {
        base.PostDraw();
        if (!parent.Spawned) return;
        CompPowerTrader power = parent.TryGetComp<CompPowerTrader>();
        if (power != null && !power.PowerOn) return;

        float altitude = AltitudeLayer.BuildingOnTop.AltitudeFor();
        Vector3 root = parent.DrawPos;
        root.y = altitude;

        var storage = parent.TryGetComp<Comp_BedsideStationStorage>();
        if (storage != null)
            MilkCumMapVisualHelper.DrawTankGauge(root + new Vector3(-0.18f, 0f, 0.14f), storage.StorageFill01, altitude);

        Map map = parent.Map;
        if (map == null) return;

        Vector3 hook = root + new Vector3(0.12f, 0f, -0.1f);

        foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
        {
            if (!pawn.Spawned || pawn.Dead || pawn.Map != map) continue;
            if (PortablePumpBedDrainHelper.GetActiveBedsideStation(pawn) != parent) continue;

            var pump = Comp_PortableBreastPump.GetWornBreastPump(pawn);
            var pumpComp = pump?.TryGetComp<Comp_PortableBreastPump>();
            if (pumpComp == null || !pumpComp.AutoPump) continue;
            if (pawn.GetRoom() != parent.GetRoom()) continue;

            Vector3 userPos = pawn.DrawPos;
            userPos.y = altitude;
            Vector3 cup = userPos + new Vector3(-0.1f, 0f, 0.12f);
            MilkCumMapVisualHelper.DrawHose(cup, hook, altitude);
            FuckMachineVisualHelper.DrawFillBar(cup + new Vector3(0f, 0f, 0.06f), pumpComp.MaxSideStoredUnits(), altitude);
        }
    }
}