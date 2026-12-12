using System;
using System.Collections.Generic;
using System.Linq;
using MilkCum.Core;
using MilkCum.Milk.Helpers;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace MilkCum.UI;

public class MainTabWindow : MainTabWindow_PawnTable
{
    private string buttonText = Lang.All.CapitalizeFirst();
    private Func<IEnumerable<Pawn>> currentFilter;

    protected override float ExtraBottomSpace => 53f;
    protected override float ExtraTopSpace => 40f;
    protected override PawnTableDef PawnTableDef => MilkCumDefOf.Milk_PawnTable;

    protected override IEnumerable<Pawn> Pawns
    {
        get
        {
            if (Find.CurrentMap?.mapPawns == null)
                return Enumerable.Empty<Pawn>();
            currentFilter ??= AllPawnsOption();
            return currentFilter();
        }
    }

    public override void DoWindowContents(Rect rect)
    {
        base.DoWindowContents(rect);
        if (Widgets.ButtonText(new Rect(rect.x + 5f, rect.y + 5f, Mathf.Min(rect.width, 260f), 32f), buttonText, true, true, true))
            MakeMenu();
    }

    public override void PostOpen()
    {
        base.PostOpen();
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
            opts.Add(MakeOption(Lang.Entities, EntityPawnsOption()));
        return opts;
    }

    private FloatMenuOption MakeOption(string label, Func<IEnumerable<Pawn>> filter)
    {
        label = label.CapitalizeFirst();
        return new FloatMenuOption(label, () =>
        {
            currentFilter = filter;
            buttonText = label;
            Notify_ResolutionChanged();
        }, MenuOptionPriority.Default);
    }

    static bool HasMilkSettings(Pawn p) => p.CompMilkCumMilkable()?.MilkSettings != null;

    private static IEnumerable<Pawn> SafeMapPawns()
    {
        Map map = Find.CurrentMap;
        if (map?.mapPawns == null) yield break;
        foreach (Pawn p in map.mapPawns.AllPawns)
            yield return p;
    }

    private Func<IEnumerable<Pawn>> AllPawnsOption() => () => SafeMapPawns().Where(p =>
        (p.Faction == Faction.OfPlayer || p.IsPrisonerOfColony || p.IsSlaveOfColony || p.IsOnHoldingPlatform)
        && HasMilkSettings(p));

    private Func<IEnumerable<Pawn>> HumanPawnsOption() => () => SafeMapPawns().Where(p =>
        p.RaceProps.Humanlike
        && (p.Faction == Faction.OfPlayer || p.IsPrisonerOfColony || p.IsSlaveOfColony)
        && HasMilkSettings(p));

    private Func<IEnumerable<Pawn>> ColonistPawnsOption() => () => SafeMapPawns().Where(p =>
        p.IsColonist && !p.IsPrisonerOfColony && !p.IsSlaveOfColony && HasMilkSettings(p));

    private Func<IEnumerable<Pawn>> PrisonerPawnsOption() => () => SafeMapPawns().Where(p =>
        p.IsPrisonerOfColony && HasMilkSettings(p));

    private Func<IEnumerable<Pawn>> SlavePawnsOption() => () => SafeMapPawns().Where(p =>
        p.IsSlaveOfColony && HasMilkSettings(p));

    private Func<IEnumerable<Pawn>> AnimalPawnsOption() => () => SafeMapPawns().Where(p =>
        p.RaceProps.Animal && p.Faction == Faction.OfPlayer && HasMilkSettings(p));

    private Func<IEnumerable<Pawn>> MechanoidPawnsOption() => () => SafeMapPawns().Where(p =>
        p.IsColonyMech && HasMilkSettings(p));

    private Func<IEnumerable<Pawn>> EntityPawnsOption() => () => SafeMapPawns().Where(p =>
        p.IsOnHoldingPlatform && HasMilkSettings(p));
}
