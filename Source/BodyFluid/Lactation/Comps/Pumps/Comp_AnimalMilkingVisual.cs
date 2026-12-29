using BodyFluid.Core;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

public class CompProperties_AnimalMilkingVisual : CompProperties
{
    public CompProperties_AnimalMilkingVisual() => compClass = typeof(Comp_AnimalMilkingVisual);
}

/// <summary>动物挤奶站工作中：液位条和通向动物的软管。不画人形活塞。</summary>
public class Comp_AnimalMilkingVisual : ThingComp
{
    public override void PostDraw()
    {
        base.PostDraw();
        if (parent is not Building_Milking station || !station.Spawned) return;

        float altitude = AltitudeLayer.BuildingOnTop.AltitudeFor();
        Vector3 root = station.DrawPos;
        root.y = altitude;
        BodyFluidMapVisualHelper.DrawTankGauge(root + new Vector3(-0.35f, 0f, 0.2f), station.MilkingVisualProgress01, altitude);

        Pawn animal = station.MilkingVisualUser;
        if (animal == null || !animal.Spawned || animal.Dead || animal.RaceProps.Humanlike) return;
        if (!station.VisualSessionMatches(animal)) return;

        Vector3 animalPos = animal.DrawPos;
        animalPos.y = altitude;
        float wiggle = (Find.TickManager.TicksGame + animal.thingIDNumber) * 0.17f;
        BodyFluidMapVisualHelper.DrawHose(animalPos, root + new Vector3(0.2f, 0f, -0.1f), altitude, wiggle);
    }
}
