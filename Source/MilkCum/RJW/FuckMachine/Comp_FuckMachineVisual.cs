using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace MilkCum.RJW;

public class CompProperties_FuckMachineVisual : CompProperties
{
    public CompProperties_FuckMachineVisual() => compClass = typeof(Comp_FuckMachineVisual);
}

/// <summary>骑乘/灌精进行中：地图上可见往复杆、罐液位、到骑手与胸泵的软管；挂液仍走 BodyFluidVisualHelper。</summary>
public class Comp_FuckMachineVisual : ThingComp
{
    Pawn _cachedUser;
    static JobDef _useFm;
    static JobDef _receiveFm;

    static JobDef UseFm => _useFm ??= DefDatabase<JobDef>.GetNamedSilentFail("UseFM");
    static JobDef ReceiveFm => _receiveFm ??= DefDatabase<JobDef>.GetNamedSilentFail("ReceiveFM");

    public override void PostDraw()
    {
        base.PostDraw();
        if (parent is not Building_FuckMachine fm || !fm.Spawned) return;
        Pawn user = _cachedUser;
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
        MilkCumMapVisualHelper.DrawPiston(root, piston, altitude);
        MilkCumMapVisualHelper.DrawPiston(piston, seat, altitude);

        if (fm.HasTank)
            FuckMachineVisualHelper.DrawTankGauge(fm, root + new Vector3(-0.18f, 0f, 0.14f), altitude);

        var pump = Comp_PortableBreastPump.GetWornBreastPump(user);
        var pumpComp = pump?.TryGetComp<Comp_PortableBreastPump>();
        if (pumpComp != null)
        {
            Vector3 cup = userPos + new Vector3(-0.1f, 0f, 0.12f);
            Vector3 hook = root + new Vector3(0.12f, 0f, -0.1f);
            Vector3 hoseStart = LatexPortVisualHelper.ResolveHoseStart(user, LatexPortVisualHelper.PortKind.Chest, cup, altitude);
            MilkCumMapVisualHelper.DrawHose(hoseStart, hook, altitude, wiggle + user.thingIDNumber * 0.01f);
            FuckMachineVisualHelper.DrawFillBar(cup + new Vector3(0f, 0f, 0.06f), pumpComp.MaxSideStoredUnits(), altitude);
        }
    }

    public override void CompTick()
    {
        base.CompTick();
        if (!parent.Spawned || !parent.IsHashIntervalTick(15)) return;
        _cachedUser = parent is Building_FuckMachine fm ? GetActiveUser(fm) : null;
    }

    public override string CompInspectStringExtra()
    {
        if (parent is not Building_FuckMachine fm || !fm.HasTank) return null;
        return "MilkCum.FM.TankFill".Translate(FuckMachineVisualHelper.TankFill01(fm).ToStringPercent());
    }

    static Pawn GetActiveUser(Building_FuckMachine fm)
    {
        Map map = fm.Map;
        if (map == null) return null;
        foreach (Pawn p in map.mapPawns.AllPawnsSpawned)
        {
            if (!p.Spawned || p.Dead) continue;
            Job cur = p.CurJob;
            if (cur?.targetA.Thing != fm) continue;
            if (UseFm != null && cur.def == UseFm) return p;
            if (ReceiveFm != null && cur.def == ReceiveFm) return p;
        }
        return null;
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
        => MilkCumMapVisualHelper.DrawTankGauge(pos, TankFill01(fm), altitude);

    public static void DrawFillBar(Vector3 center, float fill01, float altitude)
        => MilkCumMapVisualHelper.DrawMiniFill(center, fill01, altitude);
}