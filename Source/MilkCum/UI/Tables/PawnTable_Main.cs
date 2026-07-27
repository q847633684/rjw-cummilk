using System;
using System.Collections.Generic;
using System.Linq;
using MilkCum.Core;
using MilkCum.Core.Settings;
using MilkCum.Fluids.Lactation.Helpers;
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

    /// <summary>
    /// 奶表格行：需有 Equally Comp 与 MilkSettings。
    /// Comp 收窄后异种族可能缺 props——打开表格时对候选 Pawn 惰性补 props/Comp，避免空表。
    /// </summary>
    private static bool AppearsInMilkTable(Pawn p)
    {
        if (p?.def == null) return false;
        if (p.CompEquallyMilkable()?.MilkSettings != null) return true;
        // 惰性：Humanlike，或已有 Milkable / 设置可挤时补 Def props 再取 Comp
        if (!p.RaceProps.Humanlike
            && p.def.GetCompProperties<CompProperties_Milkable>() == null
            && !MilkCumSettings.IsMilkable(p))
            return false;
        MilkCumSettings.EnsureEqualMilkableCompOnDef(p.def);
        return p.CompEquallyMilkable()?.MilkSettings != null;
    }

    private Func<IEnumerable<Pawn>> AllPawnsOption() => () =>
    {
        Map map = MapOrNull;
        if (map?.mapPawns == null) return Enumerable.Empty<Pawn>();
        return map.mapPawns.AllPawns.Where(p => (p.Faction == Faction.OfPlayer || p.IsPrisonerOfColony || p.IsSlaveOfColony || p.IsEntity || p.IsOnHoldingPlatform) && AppearsInMilkTable(p));
    };
    private Func<IEnumerable<Pawn>> HumanPawnsOption() => () =>
    {
        Map map = MapOrNull;
        if (map?.mapPawns == null) return Enumerable.Empty<Pawn>();
        return map.mapPawns.AllPawns.Where(p => p.RaceProps.Humanlike && (p.Faction == Faction.OfPlayer || p.IsPrisonerOfColony || p.IsSlaveOfColony) && AppearsInMilkTable(p));
    };
    private Func<IEnumerable<Pawn>> ColonistPawnsOption() => () =>
    {
        Map map = MapOrNull;
        if (map?.mapPawns == null) return Enumerable.Empty<Pawn>();
        return map.mapPawns.AllPawns.Where(p => p.IsColonist && !p.IsPrisonerOfColony && !p.IsSlaveOfColony && AppearsInMilkTable(p));
    };
    private Func<IEnumerable<Pawn>> PrisonerPawnsOption() => () =>
    {
        Map map = MapOrNull;
        if (map?.mapPawns == null) return Enumerable.Empty<Pawn>();
        return map.mapPawns.AllPawns.Where(p => p.IsPrisonerOfColony && AppearsInMilkTable(p));
    };
    private Func<IEnumerable<Pawn>> SlavePawnsOption() => () =>
    {
        Map map = MapOrNull;
        if (map?.mapPawns == null) return Enumerable.Empty<Pawn>();
        return map.mapPawns.AllPawns.Where(p => p.IsSlaveOfColony && AppearsInMilkTable(p));
    };
    private Func<IEnumerable<Pawn>> AnimalPawnsOption() => () =>
    {
        Map map = MapOrNull;
        if (map?.mapPawns == null) return Enumerable.Empty<Pawn>();
        return map.mapPawns.AllPawns.Where(p => p.RaceProps.Animal && p.Faction == Faction.OfPlayer && AppearsInMilkTable(p));
    };
    private Func<IEnumerable<Pawn>> MechanoidPawnsOption() => () =>
    {
        Map map = MapOrNull;
        if (map?.mapPawns == null) return Enumerable.Empty<Pawn>();
        return map.mapPawns.AllPawns.Where(p => p.IsColonyMech && AppearsInMilkTable(p));
    };
    private Func<IEnumerable<Pawn>> EntityPawnsOption() => () =>
    {
        Map map = MapOrNull;
        if (map?.mapPawns == null) return Enumerable.Empty<Pawn>();
        return map.mapPawns.AllPawns.Where(p => (p.IsEntity || p.IsOnHoldingPlatform) && AppearsInMilkTable(p));
    };
}
