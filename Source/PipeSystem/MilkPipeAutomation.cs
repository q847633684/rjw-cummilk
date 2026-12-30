using System;
using System.Collections.Generic;
using BodyFluid.Core;
using BodyFluid.Fluids;
using BodyFluid.Gear;
using BodyFluid.Lactation;
using PipeSystem;
using RimWorld;
using UnityEngine;
using Verse;

namespace BodyFluid.PipeSystem;

/// <summary>
/// 4.8 管道恒温奶槽组件：仅从 BodyFluid_MilkNet 抽取原版动物奶（Milk）并维持槽内鲜奶堆叠，
/// 供幼畜与动物直接进食饮用；严格禁止人奶与精液进入。
/// </summary>
public class CompProperties_MilkPipeTrough : CompProperties
{
    public int targetStackCount = 25;
    public int refillIntervalTicks = 250;
    public float pipeUnitsPerMilkItem = 1f;

    public CompProperties_MilkPipeTrough()
    {
        compClass = typeof(Comp_MilkPipeTrough);
    }
}

public class Comp_MilkPipeTrough : ThingComp
{
    static ThingDef _animalMilkDef;
    static bool _milkDefResolved;

    CompResource _compResource;
    CompPowerTrader _powerComp;

    public CompProperties_MilkPipeTrough Props => (CompProperties_MilkPipeTrough)props;

    static ThingDef AnimalMilkDef
    {
        get
        {
            if (!_milkDefResolved)
            {
                _milkDefResolved = true;
                _animalMilkDef = DefDatabase<ThingDef>.GetNamedSilentFail("Milk");
            }
            return _animalMilkDef;
        }
    }

    bool HasPower => _powerComp == null || _powerComp.PowerOn;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        _compResource = parent.TryGetComp<CompResource>();
        _powerComp = parent.TryGetComp<CompPowerTrader>();
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        TryRefillTrough();
    }

    public override void CompTick()
    {
        base.CompTick();
        int interval = Math.Max(60, Props.refillIntervalTicks);
        if (parent.IsHashIntervalTick(interval))
            TryRefillTrough();
    }

    void TryRefillTrough()
    {
        if (!BuiltInPipeSystemToggle.IsEnabled) return;
        if (parent == null || !parent.Spawned || parent.Map == null) return;
        if (!HasPower) return;

        ThingDef milkDef = AnimalMilkDef;
        if (milkDef == null) return;

        PipeNet pipeNet = _compResource?.PipeNet;
        if (pipeNet == null || pipeNet.Destroyed || pipeNet.def?.defName != "BodyFluid_MilkNet") return;

        float unitsPerItem = Mathf.Max(0.1f, Props.pipeUnitsPerMilkItem);
        int targetCount = Mathf.Clamp(Props.targetStackCount, 1, milkDef.stackLimit);

        // 统计槽格上当前动物奶数量，并延长鲜奶保质（恒温保鲜）
        int currentCount = 0;
        Thing existingMilk = null;
        List<Thing> things = parent.Position.GetThingList(parent.Map);
        for (int i = 0; i < things.Count; i++)
        {
            Thing t = things[i];
            if (t == null || t.Destroyed || t.def != milkDef) continue;
            currentCount += t.stackCount;
            existingMilk ??= t;
            // 恒温奶槽内未腐败鲜奶缓慢回退腐败进度，保持新鲜
            CompRottable rot = t.TryGetComp<CompRottable>();
            if (rot != null && rot.Stage == RotStage.Fresh && rot.RotProgress > 0f)
                rot.RotProgress = 0f;
        }

        int needItems = targetCount - currentCount;
        if (needItems <= 0) return;

        int maxAffordable = Mathf.FloorToInt(pipeNet.Stored / unitsPerItem + 1e-4f);
        int toSpawn = Mathf.Min(needItems, maxAffordable);
        if (toSpawn <= 0) return;

        float cost = toSpawn * unitsPerItem;
        pipeNet.DrawAmongStorage(cost, out float drawn, pipeNet.storages, drawFromOverflow: true);
        int actualItems = Mathf.Min(toSpawn, Mathf.FloorToInt(drawn / unitsPerItem + 1e-4f));
        if (actualItems <= 0) return;

        if (existingMilk != null && !existingMilk.Destroyed)
        {
            int add = Mathf.Min(actualItems, Mathf.Max(0, milkDef.stackLimit - existingMilk.stackCount));
            if (add > 0)
            {
                existingMilk.stackCount += add;
                actualItems -= add;
            }
        }

        while (actualItems > 0)
        {
            int batch = Mathf.Min(actualItems, milkDef.stackLimit);
            Thing spawned = ThingMaker.MakeThing(milkDef);
            spawned.stackCount = batch;
            var show = spawned.TryGetComp<Comp_ShowProducer>();
            if (show != null && show.milkQuality < 0f)
                show.milkQuality = 0.65f;
            GenPlace.TryPlaceThing(spawned, parent.Position, parent.Map, ThingPlaceMode.Direct);
            actualItems -= batch;
        }
    }

    public override string CompInspectStringExtra()
    {
        if (!BuiltInPipeSystemToggle.IsEnabled) return null;
        string status = HasPower
            ? "BodyFluid.PipeTrough.StatusActive".Translate(Props.targetStackCount)
            : "BodyFluid.PipeTrough.StatusUnpowered".Translate();
        return status;
    }
}

/// <summary>
/// 4.8 动物奶管网 ↔ Building_FluidFeedMachine 自动补奶软桥（仅原版动物奶 Milk，绝不碰人奶与精液）。
/// 当喂食机所在格或邻格接入活跃的 BodyFluid_MilkNet 管道且玩家开启 autoPipeRefillAnimalMilk 时，
/// 每 250 tick 定期从奶管拉取原版动物奶注入喂食机。
/// </summary>
public class MapComponent_FeedMachineMilkPipeBridge : MapComponent
{
    const int RefillIntervalTicks = 250;
    const float MaxUnitsPerPulse = 20f;

    static ThingDef _animalMilkDef;
    static bool _milkDefResolved;
    static PipeNetDef _milkNetDef;
    static bool _milkNetDefResolved;

    public MapComponent_FeedMachineMilkPipeBridge(Map map) : base(map) { }

    static ThingDef AnimalMilkDef
    {
        get
        {
            if (!_milkDefResolved)
            {
                _milkDefResolved = true;
                _animalMilkDef = DefDatabase<ThingDef>.GetNamedSilentFail("Milk");
            }
            return _animalMilkDef;
        }
    }

    static PipeNetDef MilkNetDef
    {
        get
        {
            if (!_milkNetDefResolved)
            {
                _milkNetDefResolved = true;
                _milkNetDef = DefDatabase<PipeNetDef>.GetNamedSilentFail("BodyFluid_MilkNet");
            }
            return _milkNetDef;
        }
    }

    /// <summary>查找喂食机占地或紧邻格上可用的 BodyFluid_MilkNet 活跃管网。</summary>
    public static PipeNet FindAdjacentMilkPipeNet(Building_FluidFeedMachine machine)
    {
        if (machine == null || !machine.Spawned || machine.Map == null) return null;
        if (!BuiltInPipeSystemToggle.IsEnabled) return null;
        PipeNetDef netDef = MilkNetDef;
        if (netDef == null) return null;

        PipeNetManager manager = machine.Map.GetComponent<PipeNetManager>();
        if (manager == null) return null;

        CellRect occupied = machine.OccupiedRect();
        CellRect expanded = occupied.ExpandedBy(1);
        PipeNet bestWithStorage = null;
        PipeNet anyNet = null;
        foreach (IntVec3 cell in expanded)
        {
            if (!cell.InBounds(machine.Map)) continue;
            PipeNet net = manager.GetPipeNetAt(cell, netDef);
            if (net == null || net.Destroyed) continue;
            anyNet ??= net;
            if (net.Stored > 0.01f && (bestWithStorage == null || net.Stored > bestWithStorage.Stored))
                bestWithStorage = net;
        }
        return bestWithStorage ?? anyNet;
    }

    public static bool IsMilkPipeAvailableForFeedMachine(Building_FluidFeedMachine machine)
        => FindAdjacentMilkPipeNet(machine) != null;

    public override void MapComponentTick()
    {
        base.MapComponentTick();
        if (!BuiltInPipeSystemToggle.IsEnabled) return;
        if (map?.listerBuildings == null) return;
        if (Find.TickManager == null || Find.TickManager.TicksGame % RefillIntervalTicks != 0) return;

        ThingDef machineDef = BodyFluidDefOf.BodyFluid_FluidFeedMachine;
        ThingDef milkDef = AnimalMilkDef;
        if (machineDef == null || milkDef == null) return;

        foreach (Building b in map.listerBuildings.AllBuildingsColonistOfDef(machineDef))
        {
            if (b is not Building_FluidFeedMachine machine || machine.Destroyed || !machine.Spawned) continue;
            if (!machine.IsPowered || !machine.autoPipeRefillAnimalMilk) continue;
            if (!machine.CanAcceptExternalAnimalMilk(milkDef)) continue;

            PipeNet net = FindAdjacentMilkPipeNet(machine);
            if (net == null || net.Stored < 1f) continue;

            float offer = Mathf.Floor(Mathf.Min(MaxUnitsPerPulse, net.Stored));
            if (offer < 1f) continue;

            float consumed = machine.TryAcceptExternalAnimalMilk(milkDef, offer);
            if (consumed > 0.0001f)
                net.DrawAmongStorage(consumed, out _, net.storages, drawFromOverflow: true);
        }
    }
}
