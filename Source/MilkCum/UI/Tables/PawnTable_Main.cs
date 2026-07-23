using System;
using System.Collections.Generic;
using System.Linq;
using MilkCum.Core;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace MilkCum.UI;

public class MainTabWindow : MainTabWindow_PawnTable
{
    private string buttonText = Lang.All.CapitalizeFirst();
    protected override float ExtraBottomSpace => 53f; //default 53
    protected override float ExtraTopSpace => 40f; //default 0 //40 for button
    protected override PawnTableDef PawnTableDef => MilkCumDefOf.Milk_PawnTable;
    protected override IEnumerable<Pawn> Pawns => pawns ??= AllPawnsOption()();
    private IEnumerable<Pawn> pawns;

    public override void DoWindowContents(Rect rect)
    {
        base.DoWindowContents(rect);
        if (Widgets.ButtonText(new Rect(rect.x + 5f, rect.y + 5f, Mathf.Min(rect.width, 260f), 32f), buttonText, true, true, true))
        {
            MakeMenu();
        }
    }

    public override void PostOpen()
    {
        base.PostOpen();
        // 换图后重新按当前地图取默认「全部」列表，避免字段初始化时缓存旧图。
        pawns = AllPawnsOption()();
        buttonText = Lang.All.CapitalizeFirst();
        Find.World.renderer.wantedMode = WorldRenderMode.None;
    }

    public void MakeMenu()
    {
        Find.WindowStack.Add(new FloatMenu(MakeOptions()));
    }

    public List<FloatMenuOption> MakeOptions()
    {
        List<FloatMenuOption> opts = new()
        {
            MakeOption(Lang.All, AllPawnsOption()),
            MakeOption(Lang.Human, HumanPawnsOption()),
            MakeOption(Lang.Colonist, ColonistPawnsOption()),
            MakeOption(Lang.Prisoner, PrisonerPawnsOption()),
            MakeOption(Lang.Slave, SlavePawnsOption()),
            MakeOption(Lang.Animal, AnimalPawnsOption()),
            MakeOption(Lang.Mechanoid, MechanoidPawnsOption())
        };
        if (ModsConfig.AnomalyActive)
        {
            opts.Add(MakeOption(Lang.Entities, EntityPawnsOption()));
        }
        return opts;
    }
    private FloatMenuOption MakeOption(string label, Func<IEnumerable<Pawn>> action)
    {
        label = label.CapitalizeFirst();
        return new FloatMenuOption(label, () =>
        {
            pawns = action();
            buttonText = label;
            Notify_ResolutionChanged();
        }, MenuOptionPriority.Default);
    }
    private static Map MapOrNull => Find.CurrentMap;

    private Func<IEnumerable<Pawn>> AllPawnsOption() => () =>
    {
        Map map = MapOrNull;
        if (map?.mapPawns == null) return Enumerable.Empty<Pawn>();
        return map.mapPawns.AllPawns.Where(p => (p.Faction == Faction.OfPlayer || p.IsPrisonerOfColony || p.IsSlaveOfColony || p.IsEntity || p.IsOnHoldingPlatform) && p.CompEquallyMilkable()?.MilkSettings != null == true);
    };
    private Func<IEnumerable<Pawn>> HumanPawnsOption() => () =>
    {
        Map map = MapOrNull;
        if (map?.mapPawns == null) return Enumerable.Empty<Pawn>();
        return map.mapPawns.AllPawns.Where(p => p.RaceProps.Humanlike && (p.Faction == Faction.OfPlayer || p.IsPrisonerOfColony || p.IsSlaveOfColony) && p.CompEquallyMilkable()?.MilkSettings != null == true);
    };
    private Func<IEnumerable<Pawn>> ColonistPawnsOption() => () =>
    {
        Map map = MapOrNull;
        if (map?.mapPawns == null) return Enumerable.Empty<Pawn>();
        return map.mapPawns.AllPawns.Where(p => p.IsColonist && !p.IsPrisonerOfColony && !p.IsSlaveOfColony && p.CompEquallyMilkable()?.MilkSettings != null == true);
    };
    private Func<IEnumerable<Pawn>> PrisonerPawnsOption() => () =>
    {
        Map map = MapOrNull;
        if (map?.mapPawns == null) return Enumerable.Empty<Pawn>();
        return map.mapPawns.AllPawns.Where(p => p.IsPrisonerOfColony && p.CompEquallyMilkable()?.MilkSettings != null == true);
    };
    private Func<IEnumerable<Pawn>> SlavePawnsOption() => () =>
    {
        Map map = MapOrNull;
        if (map?.mapPawns == null) return Enumerable.Empty<Pawn>();
        return map.mapPawns.AllPawns.Where(p => p.IsSlaveOfColony && p.CompEquallyMilkable()?.MilkSettings != null == true);
    };
    private Func<IEnumerable<Pawn>> AnimalPawnsOption() => () =>
    {
        Map map = MapOrNull;
        if (map?.mapPawns == null) return Enumerable.Empty<Pawn>();
        return map.mapPawns.AllPawns.Where(p => p.RaceProps.Animal && p.Faction == Faction.OfPlayer && p.CompEquallyMilkable()?.MilkSettings != null == true);
    };
    private Func<IEnumerable<Pawn>> MechanoidPawnsOption() => () =>
    {
        Map map = MapOrNull;
        if (map?.mapPawns == null) return Enumerable.Empty<Pawn>();
        return map.mapPawns.AllPawns.Where(p => p.IsColonyMech && p.CompEquallyMilkable()?.MilkSettings != null == true);
    };
    private Func<IEnumerable<Pawn>> EntityPawnsOption() => () =>
    {
        Map map = MapOrNull;
        if (map?.mapPawns == null) return Enumerable.Empty<Pawn>();
        return map.mapPawns.AllPawns.Where(p => (p.IsEntity || p.IsOnHoldingPlatform) && p.CompEquallyMilkable()?.MilkSettings != null == true);
    };
}