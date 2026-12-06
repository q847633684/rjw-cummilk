using RimWorld;
using Verse;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using Verse.Sound;
using MilkCum.Milk.Helpers;
using MilkCum.Milk.Comps;
using static MilkCum.Milk.Helpers.Lang;

namespace MilkCum.UI;

/// <summary>产奶者指定：谁可以使用我的奶（名单默认子女+伴侣）、谁可以使用我产出的奶/奶制品（默认仅自己）。</summary>
public class Window_ProducerRestrictions : Window
{
    private readonly Pawn producer;
    private readonly CompEquallyMilkable comp;
    private const float EntryHeight = 32f;
    private const int ButtonWidth = 120;
    private const int SeparatorHeight = 6;
    private static readonly List<Pawn> tmpSorted = new();
    private Vector2 scrollPos;

    public Window_ProducerRestrictions(Pawn pawn)
    {
        producer = pawn;
        comp = pawn?.CompEquallyMilkable();
        closeOnClickedOutside = true;
        draggable = true;
        doCloseX = true;
    }

    public override Vector2 InitialSize => new(420f, 520f);

    private IEnumerable<Pawn> ColonyPawns()
    {
        // 跨地图候选，避免只认当前图（复审 U1）
        foreach (Pawn p in PawnsFinder.AllMaps_FreeColonistsAndPrisoners)
        {
            if (p != null && !p.Destroyed && p != producer)
                yield return p;
        }
    }

    public override void DoWindowContents(Rect inRect)
    {
        if (comp == null) return;
        comp.EnsureSaveCompatAllowedLists();

        Text.Font = GameFont.Medium;
        Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 36f), "EM.ProducerRestrictionsTitle".Translate(producer.LabelShort));
        Text.Font = GameFont.Small;

        Rect viewOuter = new(inRect.x, inRect.y + 40f, inRect.width, inRect.height - 40f);
        // 预估内容高度：两段名单 × 候选人数
        int n = ColonyPawns().Count() * 2 + 12;
        float viewH = Mathf.Max(viewOuter.height + 1f, n * EntryHeight);
        Rect viewInner = new(0f, 0f, viewOuter.width - 16f, viewH);
        Widgets.BeginScrollView(viewOuter, ref scrollPos, viewInner);

        float y = 0f;
        if (producer.gender == Gender.Female)
        {
            Widgets.Label(new Rect(0f, y, viewInner.width, EntryHeight), "EM.WhoCanSuckleFromMe".Translate());
            y += EntryHeight;
            GUI.color = Color.gray;
            Widgets.Label(new Rect(0f, y, viewInner.width, EntryHeight * 0.8f), "EM.WhoCanSuckleFromMeDefault".Translate());
            GUI.color = Color.white;
            y += EntryHeight;
            DrawListSection(viewInner.width, ref y, comp.allowedSucklers, Allow, Forbid, ColonyPawns().ToList(), null);
            y += SeparatorHeight * 2;
            Widgets.DrawLineHorizontal(0f, y, viewInner.width);
            y += SeparatorHeight * 2;
        }

        bool forCumProducts = producer.gender == Gender.Male && !producer.IsLactating();
        Widgets.Label(new Rect(0f, y, viewInner.width, EntryHeight), forCumProducts ? "EM.WhoCanUseMyCumProducts".Translate() : "EM.WhoCanUseMyMilkProducts".Translate());
        y += EntryHeight;
        GUI.color = Color.gray;
        Widgets.Label(new Rect(0f, y, viewInner.width, EntryHeight * 0.8f),
            forCumProducts ? "EM.WhoCanUseMyCumProductsDefault".Translate() : "EM.WhoCanUseMyMilkProductsDefault".Translate());
        GUI.color = Color.white;
        y += EntryHeight;
        DrawListSection(viewInner.width, ref y, comp.allowedConsumers, Allow, Forbid, ColonyPawns().ToList(), null);

        Widgets.EndScrollView();
    }

    private void DrawListSection(float width, ref float y, List<Pawn> list, string allowLabel, string forbidLabel, List<Pawn> allCandidates, HashSet<Pawn> exclude)
    {
        if (list == null) return;
        list.RemoveAll(p => p == null || p.Destroyed);
        var assigned = new List<Pawn>(list);
        var unassigned = allCandidates.Where(p => p != null && !p.Destroyed && !list.Contains(p) && (exclude == null || !exclude.Contains(p))).ToList();
        tmpSorted.Clear();
        tmpSorted.AddRange(assigned);
        tmpSorted.SortBy(x => x.LabelShort ?? "");
        float h = EntryHeight;
        foreach (Pawn p in tmpSorted)
        {
            if (p == null) continue;
            Rect row = new(0f, y, width, h);
            if (Widgets.ButtonText(new Rect(row.xMax - ButtonWidth - 4f, row.y, ButtonWidth, h - 2f), forbidLabel))
            {
                list.Remove(p);
                SoundDefOf.Click.PlayOneShotOnCamera();
            }
            Widgets.ThingIcon(new Rect(row.x, row.y, h, h), p);
            Widgets.Label(new Rect(row.x + h + 4f, row.y, row.width - h - ButtonWidth - 12f, h), p.LabelCap);
            y += h;
        }
        y += SeparatorHeight;
        tmpSorted.Clear();
        tmpSorted.AddRange(unassigned);
        tmpSorted.SortBy(x => x.LabelShort ?? "");
        foreach (Pawn p in tmpSorted)
        {
            if (p == null) continue;
            Rect row = new(0f, y, width, h);
            if (Widgets.ButtonText(new Rect(row.xMax - ButtonWidth - 4f, row.y, ButtonWidth, h - 2f), allowLabel))
            {
                list.Add(p);
                SoundDefOf.Click.PlayOneShotOnCamera();
            }
            Widgets.ThingIcon(new Rect(row.x, row.y, h, h), p);
            Widgets.Label(new Rect(row.x + h + 4f, row.y, row.width - h - ButtonWidth - 12f, h), p.LabelCap);
            y += h;
        }
    }
}
