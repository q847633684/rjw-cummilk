using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.RJW;

public class CompProperties_FuckMachineVisual : CompProperties
{
    public CompProperties_FuckMachineVisual() => compClass = typeof(Comp_FuckMachineVisual);
}

/// <summary>骑乘/灌精进行中：地图上可见往复杆、罐液位、到骑手与胸泵的软管；挂液仍走 BodyFluidVisualHelper。</summary>
public class Comp_FuckMachineVisual : ThingComp
{
    Pawn _cachedUser;
    Comp_PortableBreastPump _cachedPumpComp;

    public override void PostDraw()
    {
        base.PostDraw();
        if (parent is not Building_FuckMachine fm || !fm.Spawned) return;
        Pawn user = fm.VisualUser ?? _cachedUser;
        if (user == null || !user.Spawned || user.Dead) return;

        float altitude = AltitudeLayer.BuildingOnTop.AltitudeFor();
        Vector3 root = fm.DrawPos;
        root.y = altitude;
        Vector3 userPos = user.DrawPos;
        userPos.y = altitude;

        Vector3 facing = fm.Rotation.FacingCell.ToVector3();
        float stroke = FuckMachineThrustVisualHelper.TryGetStroke01(user, out float stroke01) ? stroke01 : 0f;
        Vector3 piston = root + facing * (0.11f + stroke * 0.085f);
        float wiggle = FuckMachineThrustVisualHelper.HoseWigglePhase(user, parent.thingIDNumber);

        Vector3 seat = userPos + facing * 0.06f;
        BodyFluidMapVisualHelper.DrawPiston(root, piston, altitude);
        BodyFluidMapVisualHelper.DrawPiston(piston, seat, altitude);

        if (fm.HasTank)
            FuckMachineVisualHelper.DrawTankGauge(fm, root + new Vector3(-0.18f, 0f, 0.14f), altitude);

        if (user != _cachedUser)
        {
            _cachedUser = user;
            _cachedPumpComp = Comp_PortableBreastPump.GetWornBreastPump(user)?.TryGetComp<Comp_PortableBreastPump>();
        }
        Comp_PortableBreastPump pumpComp = _cachedPumpComp;
        if (pumpComp != null)
        {
            Vector3 cup = userPos + new Vector3(-0.1f, 0f, 0.12f);
            Vector3 hook = root + new Vector3(0.12f, 0f, -0.1f);
            BodyFluidMapVisualHelper.DrawHose(cup, hook, altitude, wiggle + user.thingIDNumber * 0.01f);
            FuckMachineVisualHelper.DrawFillBar(cup + new Vector3(0f, 0f, 0.06f), pumpComp.MaxSideStoredUnits(), altitude);
        }
    }

    public override void CompTick()
    {
        base.CompTick();
        if (parent is not Building_FuckMachine fm || !parent.Spawned || !parent.IsHashIntervalTick(15)) return;
        Pawn user = fm.VisualUser;
        if (user != null && (!user.Spawned || user.Dead || user.CurJob?.targetA.Thing != fm))
        {
            fm.ClearVisualUser(user);
            user = null;
        }
        _cachedUser = user;
        _cachedPumpComp = user != null ? Comp_PortableBreastPump.GetWornBreastPump(user)?.TryGetComp<Comp_PortableBreastPump>() : null;
    }

    public override string CompInspectStringExtra()
    {
        if (parent is not Building_FuckMachine fm || !fm.HasTank) return null;
        return "BodyFluid.FM.TankFill".Translate(FuckMachineVisualHelper.TankFill01(fm).ToStringPercent());
    }

}

public static class FuckMachineVisualHelper
{
    public static float TankFill01(Building_FuckMachine fm)
    {
        if (fm == null || !fm.HasTank) return 0f;
        var group = fm.GetSlotGroup();
        if (group == null) return 0f;
        int stacks = 0;
        foreach (Thing t in group.HeldThings)
            stacks += t.stackCount;
        int cap = Mathf.Max(1, fm.OccupiedRect().Area * Mathf.Max(1, fm.def.building.maxItemsInCell));
        return Mathf.Clamp01(stacks / (float)cap);
    }

    public static void DrawTankGauge(Building_FuckMachine fm, Vector3 pos, float altitude)
        => BodyFluidMapVisualHelper.DrawTankGauge(pos, TankFill01(fm), altitude);

    public static void DrawFillBar(Vector3 center, float fill01, float altitude)
        => BodyFluidMapVisualHelper.DrawMiniFill(center, fill01, altitude);
}