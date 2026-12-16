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
    static JobDef _useFm;
    static JobDef _receiveFm;

    static JobDef UseFm => _useFm ??= DefDatabase<JobDef>.GetNamedSilentFail("UseFM");
    static JobDef ReceiveFm => _receiveFm ??= DefDatabase<JobDef>.GetNamedSilentFail("ReceiveFM");

    public override void PostDraw()
    {
        base.PostDraw();
        if (parent is not Building_FuckMachine fm || !fm.Spawned) return;
        Pawn user = GetActiveUser(fm);
        if (user == null) return;

        float altitude = AltitudeLayer.BuildingOnTop.AltitudeFor();
        Vector3 root = fm.DrawPos;
        root.y = altitude;
        Vector3 userPos = user.DrawPos;
        userPos.y = altitude;

        float phase = Mathf.Sin((Find.TickManager.TicksGame + parent.thingIDNumber) * 0.23f);
        Vector3 facing = fm.Rotation.FacingCell.ToVector3();
        Vector3 piston = root + facing * (0.1f + phase * 0.07f);

        GenDraw.DrawLineBetween(root, piston, SimpleColor.Red);
        GenDraw.DrawLineBetween(piston, userPos + facing * 0.06f, SimpleColor.White);

        if (fm.HasTank)
            FuckMachineVisualHelper.DrawTankGauge(fm, root + new Vector3(-0.18f, 0f, 0.14f));

        var pump = Comp_PortableBreastPump.GetWornBreastPump(user);
        var pumpComp = pump?.TryGetComp<Comp_PortableBreastPump>();
        if (pumpComp != null)
        {
            Vector3 cup = userPos + new Vector3(-0.1f, 0f, 0.12f);
            GenDraw.DrawLineBetween(cup, root + new Vector3(0.12f, 0f, -0.1f), SimpleColor.White);
            FuckMachineVisualHelper.DrawFillBar(cup + new Vector3(0f, 0f, 0.06f), pumpComp.MaxSideStoredUnits());
        }
    }

    public override void CompTick()
    {
        base.CompTick();
        if (parent is not Building_FuckMachine fm || !fm.Spawned || !parent.IsHashIntervalTick(35)) return;
        Pawn user = GetActiveUser(fm);
        if (user?.Map == null) return;
        BodyFluidVisualHelper.PulseActivity(user, cum: 0.04f, girl: 0.03f, milk: user.IsLactating() ? 0.03f : 0f);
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

    public static void DrawTankGauge(Building_FuckMachine fm, Vector3 pos)
        => DrawFillBar(pos, TankFill01(fm));

    public static void DrawFillBar(Vector3 center, float fill01)
    {
        fill01 = Mathf.Clamp01(fill01);
        Vector3 a = center + new Vector3(-0.05f, 0f, 0f);
        Vector3 b = center + new Vector3(0.05f, 0f, 0f);
        GenDraw.DrawLineBetween(a, b, SimpleColor.White);
        if (fill01 <= 0.01f) return;
        Vector3 tip = Vector3.Lerp(a, b, fill01);
        GenDraw.DrawLineBetween(a, tip, SimpleColor.Red);
    }
}