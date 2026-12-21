using System;
using System.Collections.Generic;
using System.Linq;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Data;
using MilkCum.Milk.Helpers;
using MilkCum.Milk.Fluids;
using MilkCum.RJW;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace MilkCum.UI;

/// <summary>
/// 体液权限窗（阶段一）：穿戴条 + 四部位卡片 + 折叠细项 + 卡片联动权限表。
/// </summary>
public class Window_ProducerRestrictions : Window
{
    const float RowH = 30f;
    const float IconH = 28f;
    const float CheckColW = 52f;
    const float RelColW = 80f;
    const float HeaderH = 22f;
    const float HintH = 36f;
    const float SelfBarH = 28f;
    const float CardH = 78f;
    const float WearStripH = 28f;
    const float DetailCollapsedH = 22f;
    const float DetailExpandedH = 160f;
    /// <summary>穿戴面板：4 排形态/外观按钮 + 头套锁 + 远程待机，高于普通细项面板。</summary>
    const float WearDetailExpandedH = 236f;
    const float ScrollGutter = 16f;
    const int SnapshotIntervalTicks = 30;
    const int KindCheckedOnly = 4;

    readonly Pawn producer;
    readonly CompMilkCumMilkable comp;
    readonly QuickSearchWidget searchWidget = new();
    readonly List<string> filterChipLabels = new();
    readonly List<int> filterChipKinds = new();

    Vector2 scrollPos;
    int filterChipIndex;
    List<Pawn> cachedRows;
    string cachedRowsKey;
    HashSet<Pawn> cachedCandidateSet;
    bool chipLabelsDirty = true;

    FluidAccessPartFocus focus = FluidAccessPartFocus.All;
    bool detailExpanded;
    FluidAccessSnapshot snap;
    int snapBuiltTick = -99999;
    bool snapDirty = true;

    public Window_ProducerRestrictions(Pawn pawn)
    {
        producer = pawn;
        comp = pawn?.CompMilkCumMilkable();
        closeOnClickedOutside = true;
        draggable = true;
        doCloseX = true;
        comp?.EnsureAllowedLists();
        RebuildFilterChips();
    }

    void InvalidateRows()
    {
        cachedRows = null;
        cachedRowsKey = null;
        cachedCandidateSet = null;
        chipLabelsDirty = true;
    }

    void InvalidateSnapshot() => snapDirty = true;

    /// <summary>
    /// 锁 / 开口 / 泵档位 / 形态等真实状态变化时调用：让打开中的该角色体液权限弹窗在下一次绘制立即重建 30 Tick 快照。
    /// 非远程调整在 JobDriver_KeyholderAdjustGear 完成后才真正改状态，因此也只在那时刷新。
    /// </summary>
    internal static void NotifyStateChanged(Pawn pawn)
    {
        if (pawn == null) return;
        IList<Window> windows = Find.WindowStack?.Windows;
        if (windows == null) return;
        for (int i = 0; i < windows.Count; i++)
        {
            if (windows[i] is Window_ProducerRestrictions w && w.producer == pawn)
                w.snapDirty = true;
        }
    }

    FluidAccessSnapshot Snap()
    {
        int now = Find.TickManager?.TicksGame ?? 0;
        if (snap == null || snapDirty || now - snapBuiltTick >= SnapshotIntervalTicks)
        {
            snap = FluidAccessSnapshot.Build(producer, comp);
            snapBuiltTick = now;
            snapDirty = false;
        }
        return snap;
    }

    string RowsCacheKey()
    {
        int kind = filterChipKinds.Count > 0
            ? filterChipKinds[Mathf.Clamp(filterChipIndex, 0, filterChipKinds.Count - 1)]
            : 0;
        string q = searchWidget.filter is { Active: true } ? (searchWidget.filter.Text ?? "") : "";
        return kind.ToString() + "|" + q + "|" + ((int)focus).ToString();
    }

    List<Pawn> GetRowsCached()
    {
        string key = RowsCacheKey();
        if (cachedRows == null || cachedRowsKey != key)
        {
            cachedRows = BuildRows();
            cachedRowsKey = key;
        }
        return cachedRows;
    }

    public override Vector2 InitialSize => new(Mathf.Min(860f, Verse.UI.screenWidth - 40f), Mathf.Min(760f, Verse.UI.screenHeight - 60f));

    public override void PreClose()
    {
        PawnColumnWorker_ProducerRestrictions.InvalidateCellCache(producer);
        base.PreClose();
    }

    bool ShowMilkColumns =>
        PawnColumnWorker_ProducerRestrictions.TryGetProducerFlags(producer, out bool showMilk, out _) && showMilk;

    enum ConsumeLabelMode { Milk, Cum, Both }

    static Breastfeed PolicyFor(Pawn producer, out bool overseerBreastfeed)
    {
        overseerBreastfeed = false;
        if (producer?.RaceProps == null) return null;
        if (producer.RaceProps.Humanlike)
        {
            overseerBreastfeed = MilkCumSettings.humanlikeBreastfeed?.OverseerBreastfeed == true;
            return MilkCumSettings.humanlikeBreastfeed;
        }
        if (producer.RaceProps.Animal)
            return MilkCumSettings.animalBreastfeed;
        if (producer.RaceProps.IsMechanoid)
            return MilkCumSettings.mechanoidBreastfeed;
        return null;
    }

    static IEnumerable<Pawn> EnumerateColonyPawns()
    {
        if (Find.Maps == null) yield break;
        foreach (Map map in Find.Maps)
        {
            if (map?.mapPawns == null) continue;
            foreach (Pawn p in map.mapPawns.PawnsInFaction(Faction.OfPlayer))
            {
                if (p != null && !p.Destroyed)
                    yield return p;
            }
            foreach (Pawn p in map.mapPawns.PrisonersOfColony)
            {
                if (p != null && !p.Destroyed)
                    yield return p;
            }
        }
    }

    void RebuildFilterChips()
    {
        filterChipLabels.Clear();
        filterChipKinds.Clear();
        filterChipKinds.Add(0);
        filterChipKinds.Add(1);
        if (ShowMilkColumns)
        {
            Breastfeed bf = PolicyFor(producer, out bool overseerBf);
            if (bf is { AllowBreastfeeding: true, BreastfeedAnimal: true })
                filterChipKinds.Add(2);
            if (bf is { AllowBreastfeeding: true, BreastfeedMechanoid: true } || overseerBf)
                filterChipKinds.Add(3);
        }
        filterChipKinds.Add(KindCheckedOnly);
        for (int i = 0; i < filterChipKinds.Count; i++)
            filterChipLabels.Add(BaseFilterLabel(filterChipKinds[i]));
        if (filterChipIndex >= filterChipLabels.Count)
            filterChipIndex = 0;
    }

    static string BaseFilterLabel(int kind) => kind switch
    {
        1 => "MilkCum.RestrictFilterHumanlike".Translate(),
        2 => "MilkCum.RestrictFilterAnimal".Translate(),
        3 => "MilkCum.RestrictFilterMechanoid".Translate(),
        KindCheckedOnly => "MilkCum.RestrictFilterChecked".Translate(),
        _ => "MilkCum.RestrictFilterAll".Translate(),
    };

    void SyncFilterChipLabels(bool showMilk)
    {
        if (!chipLabelsDirty) return;
        chipLabelsDirty = false;
        HashSet<Pawn> set = GetCandidateSet();
        int all = set.Count;
        int humanlike = 0, animal = 0, mechanoid = 0, checkedOnly = 0;
        foreach (Pawn p in set)
        {
            switch (KindOf(p))
            {
                case 1: humanlike++; break;
                case 2: animal++; break;
                case 3: mechanoid++; break;
            }
            if (IsCheckedAny(p, showMilk)) checkedOnly++;
        }
        for (int i = 0; i < filterChipKinds.Count; i++)
        {
            int kind = filterChipKinds[i];
            int count = kind switch
            {
                1 => humanlike,
                2 => animal,
                3 => mechanoid,
                KindCheckedOnly => checkedOnly,
                _ => all,
            };
            filterChipLabels[i] = BaseFilterLabel(kind) + "(" + count + ")";
        }
    }

    bool IsSucklerCandidate(Pawn p, Breastfeed bf, bool overseerBf)
    {
        if (p == null || bf == null || !bf.AllowBreastfeeding) return false;
        if (p.RaceProps.Humanlike) return bf.BreastfeedHumanlike;
        if (p.RaceProps.Animal) return bf.BreastfeedAnimal;
        if (p.RaceProps.IsMechanoid)
        {
            if (bf.BreastfeedMechanoid) return true;
            return overseerBf && MechanitorUtility.IsMechanitor(producer)
                && MechanitorUtility.GetOverseer(p) == producer;
        }
        return false;
    }

    static bool IsConsumerCandidate(Pawn p) => p?.RaceProps?.Humanlike == true;
    static bool IsMilkerCandidate(Pawn p) => p?.RaceProps?.Humanlike == true;

    static int KindOf(Pawn p)
    {
        if (p.RaceProps.Humanlike) return 1;
        if (p.RaceProps.Animal) return 2;
        if (p.RaceProps.IsMechanoid) return 3;
        return 0;
    }

    bool IsCheckedAny(Pawn p, bool? showMilkOverride = null)
    {
        bool showMilk = showMilkOverride ?? ShowMilkColumns;
        bool suck = showMilk && (comp.allowedSucklers?.Contains(p) ?? false);
        bool hand = showMilk && (comp.allowedHandMilkers?.Contains(p) ?? false);
        bool machine = showMilk && (comp.allowedMachineMilkers?.Contains(p) ?? false);
        bool eat = (comp.allowedConsumers?.Contains(p) ?? false) || (comp.allowedCumConsumers?.Contains(p) ?? false);
        return suck || hand || machine || eat;
    }

    void AddListMembers(HashSet<Pawn> set, List<Pawn> list)
    {
        if (list == null) return;
        foreach (Pawn p in list)
            if (p != null && !p.Destroyed && p != producer)
                set.Add(p);
    }

    HashSet<Pawn> GetCandidateSet()
    {
        if (cachedCandidateSet != null) return cachedCandidateSet;
        Breastfeed bf = PolicyFor(producer, out bool overseerBf);
        var set = new HashSet<Pawn>();
        foreach (Pawn p in EnumerateColonyPawns())
        {
            if (p == producer) continue;
            bool suckle = ShowMilkColumns && IsSucklerCandidate(p, bf, overseerBf);
            bool milker = ShowMilkColumns && IsMilkerCandidate(p);
            bool consume = IsConsumerCandidate(p);
            if (suckle || milker || consume)
                set.Add(p);
        }
        // 产主行：小红对照需要显示；勾选逻辑沿用已有 isProducerRow / forceOn
        if (producer != null)
            set.Add(producer);
        AddListMembers(set, comp.allowedSucklers);
        AddListMembers(set, comp.allowedHandMilkers);
        AddListMembers(set, comp.allowedMachineMilkers);
        AddListMembers(set, comp.allowedConsumers);
        AddListMembers(set, comp.allowedCumConsumers);
        cachedCandidateSet = set;
        return set;
    }

    List<Pawn> BuildRows()
    {
        HashSet<Pawn> set = GetCandidateSet();
        int kindFilter = filterChipKinds.Count > 0
            ? filterChipKinds[Mathf.Clamp(filterChipIndex, 0, filterChipKinds.Count - 1)]
            : 0;
        QuickSearchFilter filter = searchWidget.filter;

        return set
            .Where(p =>
            {
                if (kindFilter == KindCheckedOnly)
                {
                    if (!IsCheckedAny(p)) return false;
                }
                else if (kindFilter != 0 && KindOf(p) != kindFilter)
                    return false;
                if (filter is { Active: true })
                {
                    string rel = RelationLabel(producer, p);
                    string role = RoleTag(p, producer);
                    if (!filter.Matches(p.LabelCap) && !filter.Matches(p.LabelShort) && !filter.Matches(rel)
                        && (role.NullOrEmpty() || !filter.Matches(role)))
                        return false;
                }
                return true;
            })
            .OrderBy(p => RelationLabel(producer, p))
            .ThenBy(p => p.LabelShort ?? "")
            .ToList();
    }

    void SetInList(List<Pawn> list, Pawn p, bool on, bool playSound = true)
    {
        if (list == null || p == null) return;
        if (on)
        {
            if (!list.Contains(p))
            {
                list.Add(p);
                if (playSound) SoundDefOf.Click.PlayOneShotOnCamera();
                InvalidateRows();
            }
        }
        else if (list.Remove(p))
        {
            if (playSound) SoundDefOf.Click.PlayOneShotOnCamera();
            InvalidateRows();
        }
    }

    void BulkSetColumn(List<Pawn> list, bool on, Func<Pawn, bool> canToggle)
    {
        comp?.EnsureAllowedLists();
        if (list == null || canToggle == null) return;
        bool any = false;
        foreach (Pawn p in GetRowsCached())
        {
            if (!canToggle(p)) continue;
            if (on)
            {
                if (!list.Contains(p))
                {
                    list.Add(p);
                    any = true;
                }
            }
            else if (list.Remove(p))
                any = true;
        }
        if (any)
        {
            SoundDefOf.Click.PlayOneShotOnCamera();
            InvalidateRows();
        }
    }

    static string RelationLabel(Pawn producer, Pawn other)
    {
        if (producer?.relations == null || other == null)
            return "MilkCum.RestrictRelNone".Translate();
        PawnRelationDef def = producer.GetMostImportantRelation(other);
        if (def == null)
            return "MilkCum.RestrictRelNone".Translate();
        if (ChineseKinshipHelper.ShouldApply
            && ChineseKinshipHelper.TryGetChineseRelationLabel(producer, other, def, out string zh)
            && !string.IsNullOrEmpty(zh))
            return zh;
        return def.GetGenderSpecificLabelCap(other);
    }

    static string RoleTag(Pawn p) => RoleTag(p, null);

    static string RoleTag(Pawn p, Pawn producer)
    {
        if (p == null) return null;
        if (producer != null && p == producer) return "MilkCum.RestrictRoleProducer".Translate();
        if (producer != null && HasAnyRelevantLock(producer) && ActorHasKeyForProducer(p, producer))
            return "MilkCum.FluidAccessTagKey".Translate();
        if (p.IsPrisonerOfColony) return "MilkCum.RestrictRolePrisoner".Translate();
        if (p.IsSlaveOfColony) return "MilkCum.RestrictRoleSlave".Translate();
        if (p.IsColonist) return "MilkCum.RestrictRoleColonist".Translate();
        return null;
    }

    void ToggleFocus(FluidAccessPartFocus next)
    {
        if (focus == next && detailExpanded)
        {
            detailExpanded = false;
            focus = FluidAccessPartFocus.All;
        }
        else
        {
            focus = next;
            detailExpanded = true;
        }
        InvalidateRows();
        SoundDefOf.Click.PlayOneShotOnCamera();
    }

    float DrawWearStrip(Rect inRect, float y, FluidAccessSnapshot s)
    {
        if (!s.ShowWearStrip) return y;
        Rect row = new(inRect.x, y, inRect.width, WearStripH);
        bool active = focus == FluidAccessPartFocus.Wear && detailExpanded;
        Widgets.DrawBoxSolid(row, active ? new Color(0.35f, 0.22f, 0.45f, 0.55f) : new Color(0.15f, 0.15f, 0.18f, 0.55f));
        Widgets.DrawBox(row);
        GameFont old = Text.Font;
        Text.Font = GameFont.Tiny;
        float rightW = 150f;
        Rect left = new(row.x + 4f, row.y + 2f, row.width - rightW - 8f, row.height - 4f);
        Widgets.Label(left, s.WearLeft ?? "");
        Rect right = new(row.xMax - rightW - 4f, row.y + 4f, rightW, row.height - 8f);
        if (s.FullyAssimilated)
        {
            GUI.color = new Color(0.75f, 0.45f, 0.95f);
            Widgets.Label(right, "MilkCum.FluidAccessFullyLatexBadge".Translate());
            GUI.color = Color.white;
        }
        else if (s.AssimProgress > 0.001f)
        {
            Widgets.FillableBar(right, s.AssimProgress);
            Text.Anchor = TextAnchor.MiddleCenter;
            Widgets.Label(right, s.AssimProgress.ToStringPercent());
            Text.Anchor = TextAnchor.UpperLeft;
        }
        Text.Font = old;
        TooltipHandler.TipRegion(row, "MilkCum.FluidAccessWearStripTip".Translate());
        if (Widgets.ButtonInvisible(row))
            ToggleFocus(FluidAccessPartFocus.Wear);
        return y + WearStripH + 4f;
    }

    float DrawPartCards(Rect inRect, float y, FluidAccessSnapshot s)
    {
        var cards = new List<(FluidAccessPartFocus focus, bool show, string title, string body, string foot, string cap, string badge)>(4);
        if (s.ShowBreasts)
            cards.Add((FluidAccessPartFocus.Breasts, true, s.BreastTitle, s.BreastBody, s.BreastFooter, s.BreastStatusCapsule, s.BreastAssimBadge));
        if (s.ShowGenitals)
            cards.Add((FluidAccessPartFocus.Genitals, true, s.GenitalTitle, s.GenitalBody, s.GenitalFooter, s.GenitalStatusCapsule, s.GenitalAssimBadge));
        if (s.ShowBladder)
            cards.Add((FluidAccessPartFocus.Bladder, true, s.BladderTitle, s.BladderBody, s.BladderFooter, s.BladderStatusCapsule, s.BladderAssimBadge));
        if (s.ShowAnus)
            cards.Add((FluidAccessPartFocus.Anus, true, s.AnusTitle, s.AnusBody, s.AnusFooter, s.AnusStatusCapsule, s.AnusAssimBadge));
        if (cards.Count == 0) return y;

        float gap = 4f;
        float cardW = (inRect.width - gap * (cards.Count - 1)) / cards.Count;
        float x = inRect.x;
        GameFont old = Text.Font;
        TextAnchor oldA = Text.Anchor;
        for (int i = 0; i < cards.Count; i++)
        {
            var c = cards[i];
            Rect r = new(x, y, cardW, CardH);
            bool active = focus == c.focus && detailExpanded;
            Widgets.DrawBoxSolid(r, active ? new Color(0.25f, 0.35f, 0.45f, 0.65f) : new Color(0.12f, 0.12f, 0.14f, 0.65f));
            Widgets.DrawBox(r);

            Text.Font = GameFont.Tiny;
            Widgets.Label(new Rect(r.x + 4f, r.y + 2f, r.width * 0.45f, 16f), c.title ?? "");
            Text.Anchor = TextAnchor.UpperRight;
            string badges = ((c.cap ?? "") + "  " + (c.badge ?? "")).Trim();
            Widgets.Label(new Rect(r.x + r.width * 0.35f, r.y + 2f, r.width * 0.65f - 4f, 16f), badges);
            Text.Anchor = TextAnchor.UpperLeft;

            Text.Font = GameFont.Small;
            Widgets.Label(new Rect(r.x + 4f, r.y + 20f, r.width - 8f, 34f), c.body ?? "-");
            Text.Font = GameFont.Tiny;
            GUI.color = Color.gray;
            Widgets.Label(new Rect(r.x + 4f, r.yMax - 18f, r.width - 8f, 16f), c.foot ?? "");
            GUI.color = Color.white;

            if (Widgets.ButtonInvisible(r))
                ToggleFocus(c.focus);
            TooltipHandler.TipRegion(r, "MilkCum.FluidAccessCardTip".Translate(c.title ?? ""));
            x += cardW + gap;
        }
        Text.Font = old;
        Text.Anchor = oldA;
        return y + CardH + 4f;
    }

    float DrawDetailPanel(Rect inRect, float y, FluidAccessSnapshot s)
    {
        if (!detailExpanded || focus == FluidAccessPartFocus.All)
        {
            Rect hint = new(inRect.x, y, inRect.width, DetailCollapsedH);
            GUI.color = Color.gray;
            Text.Font = GameFont.Tiny;
            Widgets.Label(hint, "MilkCum.FluidAccessDetailCollapsed".Translate());
            GUI.color = Color.white;
            Text.Font = GameFont.Small;
            return y + DetailCollapsedH + 4f;
        }

        float panelH = focus == FluidAccessPartFocus.Wear ? WearDetailExpandedH : DetailExpandedH;
        Rect panel = new(inRect.x, y, inRect.width, panelH);
        Widgets.DrawMenuSection(panel);
        float innerY = panel.y + 4f;
        float pad = 6f;

        string title = focus switch
        {
            FluidAccessPartFocus.Wear => "MilkCum.FluidAccessWearPanelTitle".Translate(),
            FluidAccessPartFocus.Breasts => s.BreastTitle,
            FluidAccessPartFocus.Genitals => s.GenitalTitle,
            FluidAccessPartFocus.Bladder => s.BladderTitle,
            FluidAccessPartFocus.Anus => s.AnusTitle,
            _ => ""
        };
        string capsule = focus switch
        {
            FluidAccessPartFocus.Breasts => s.BreastStatusCapsule,
            FluidAccessPartFocus.Genitals => s.GenitalStatusCapsule,
            FluidAccessPartFocus.Bladder => s.BladderStatusCapsule,
            FluidAccessPartFocus.Anus => s.AnusStatusCapsule,
            _ => ""
        };
        Text.Font = GameFont.Small;
        string detailTitle = title.NullOrEmpty() ? "" : "MilkCum.FluidAccessDetailTitle".Translate(title);
        Widgets.Label(new Rect(panel.x + pad, innerY, panel.width - pad * 2, 20f), detailTitle + (capsule.NullOrEmpty() ? "" : "  [" + capsule + "]"));
        innerY += 22f;
        string jobNote = FluidAccessSnapshot.CurrentJobNote(producer);
        if (!jobNote.NullOrEmpty())
        {
            Widgets.Label(new Rect(panel.x + pad, innerY, panel.width - pad * 2, 18f), jobNote);
            innerY += 18f;
        }

        if (focus == FluidAccessPartFocus.Wear)
        {
            // 敲定 UI：穿戴细项三列标题
            float wearColGap = 4f;
            float wearColW = (panel.width - pad * 2 - wearColGap * 2) / 3f;
            Rect wc1 = new(panel.x + pad, innerY, wearColW, 16f);
            Rect wc2 = new(wc1.xMax + wearColGap, innerY, wearColW, 16f);
            Rect wc3 = new(wc2.xMax + wearColGap, innerY, wearColW, 16f);
            Text.Font = GameFont.Tiny;
            GUI.color = new Color(0.9f, 0.82f, 0.55f);
            Widgets.Label(wc1, "MilkCum.FluidAccessColWear".Translate());
            Widgets.Label(wc2, "MilkCum.FluidAccessColAssim".Translate());
            Widgets.Label(wc3, "MilkCum.FluidAccessColControl".Translate());
            GUI.color = Color.white;
            innerY += 16f;
            // 左列：形态外观；中列：同化摘要；右列：头套锁/远程待机等控制
            innerY = DrawWearControlsThreeCol(panel, innerY, pad, s, wearColW, wearColGap);
            return y + panelH + 4f;
        }

        // 部位控制条（有锁/设备才显）
        innerY = DrawPartControlBar(panel, innerY, pad, s);

        float colGap = 4f;
        float colW = (panel.width - pad * 2 - colGap * 2) / 3f;
        float colH = panel.yMax - innerY - 4f;
        Rect c1 = new(panel.x + pad, innerY, colW, colH);
        Rect c2 = new(c1.xMax + colGap, innerY, colW, colH);
        Rect c3 = new(c2.xMax + colGap, innerY, colW, colH);

        string healthPerm = focus switch
        {
            FluidAccessPartFocus.Breasts => s.BreastHealthPermanent,
            FluidAccessPartFocus.Genitals => s.GenitalHealthPermanent,
            FluidAccessPartFocus.Bladder => s.BladderHealthPermanent,
            FluidAccessPartFocus.Anus => s.AnusHealthPermanent,
            _ => null
        };
        string healthTemp = focus switch
        {
            FluidAccessPartFocus.Breasts => s.BreastHealthTemp,
            FluidAccessPartFocus.Genitals => s.GenitalHealthTemp,
            FluidAccessPartFocus.Bladder => s.BladderHealthTemp,
            FluidAccessPartFocus.Anus => s.AnusHealthTemp,
            _ => null
        };
        string lockBlock = focus switch
        {
            FluidAccessPartFocus.Breasts => s.BreastLockBlock,
            FluidAccessPartFocus.Genitals => s.GenitalLockBlock,
            FluidAccessPartFocus.Bladder => s.BladderLockBlock,
            FluidAccessPartFocus.Anus => s.AnusLockBlock,
            _ => null
        };
        string deviceBlock = focus switch
        {
            FluidAccessPartFocus.Breasts => s.BreastDeviceBlock,
            FluidAccessPartFocus.Genitals => s.GenitalDeviceBlock,
            FluidAccessPartFocus.Bladder => s.BladderDeviceBlock,
            FluidAccessPartFocus.Anus => s.AnusDeviceBlock,
            _ => null
        };

        DrawDetailColumn(c1, "MilkCum.FluidAccessColHealth".Translate(), healthPerm, healthTemp, healthLabels: true);
        DrawDetailColumn(c2, "MilkCum.FluidAccessColLock".Translate(), lockBlock, null, healthLabels: false);
        DrawDetailColumn(c3, "MilkCum.FluidAccessColDevice".Translate(), deviceBlock, null, healthLabels: false);
        return y + DetailExpandedH + 4f;
    }


    float DrawWearControlsThreeCol(Rect panel, float y, float pad, FluidAccessSnapshot s, float colW, float colGap)
    {
        Comp_NanoBodysuit nano = s.Nano;
        if (nano == null)
            return DrawWearControls(panel, y, pad, s);

        float x1 = panel.x + pad;
        float x2 = x1 + colW + colGap;
        float x3 = x2 + colW + colGap;
        float y1 = y, y2 = y, y3 = y;
        Text.Font = GameFont.Tiny;

        // 左：形态 / 外观（两列按钮压缩到左栏）
        Widgets.Label(new Rect(x1, y1, colW, 14f), "MilkCum.FluidAccessBodyForm".Translate());
        y1 += 14f;
        bool bodyLocked = nano.IsHololocked;
        y1 = DrawEnumButtons(x1, y1, colW, true, new[]
        {
            (Comp_NanoBodysuit.BodyLabel(NanoBodyForm.Suit), (Action)(() => ApplyWearChange(bodyLocked, () => nano.SetBodyForm(NanoBodyForm.Suit, false, true)))),
            (Comp_NanoBodysuit.BodyLabel(NanoBodyForm.Robe), (Action)(() => ApplyWearChange(bodyLocked, () => nano.SetBodyForm(NanoBodyForm.Robe, false, true)))),
            (Comp_NanoBodysuit.BodyLabel(NanoBodyForm.Harness), (Action)(() => ApplyWearChange(bodyLocked, () => nano.SetBodyForm(NanoBodyForm.Harness, false, true)))),
            (Comp_NanoBodysuit.BodyLabel(NanoBodyForm.None), (Action)(() => ApplyWearChange(bodyLocked, () => nano.SetBodyForm(NanoBodyForm.None, false, true)))),
        }, BodyFormIndex(nano.BodyForm));
        bool bodyStyleEnabled = nano.BodyForm != NanoBodyForm.None;
        if (bodyStyleEnabled)
        {
            Widgets.Label(new Rect(x1, y1, colW, 14f), "MilkCum.FluidAccessBodyStyle".Translate());
            y1 += 14f;
            y1 = DrawEnumButtons(x1, y1, colW, true, new[]
            {
                (Comp_NanoBodysuit.StyleLabel(NanoVisualStyle.Obsidian), (Action)(() => ApplyWearChange(bodyLocked, () => nano.SetBodyStyle(NanoVisualStyle.Obsidian, true)))),
                (Comp_NanoBodysuit.StyleLabel(NanoVisualStyle.Transparent), (Action)(() => ApplyWearChange(bodyLocked, () => nano.SetBodyStyle(NanoVisualStyle.Transparent, true)))),
                (Comp_NanoBodysuit.StyleLabel(NanoVisualStyle.Invisible), (Action)(() => ApplyWearChange(bodyLocked, () => nano.SetBodyStyle(NanoVisualStyle.Invisible, true)))),
                (Comp_NanoBodysuit.StyleLabel(NanoVisualStyle.Base), (Action)(() => ApplyWearChange(bodyLocked, () => nano.SetBodyStyle(NanoVisualStyle.Base, true)))),
            }, StyleIndex(nano.BodyStyle));
        }
        GUI.color = Color.white;
        Widgets.Label(new Rect(x1, y1, colW, 14f), "MilkCum.FluidAccessHoodForm".Translate());
        y1 += 14f;
        bool hoodLocked = nano.HoodLocked;
        y1 = DrawEnumButtons(x1, y1, colW, true, new[]
        {
            (Comp_NanoBodysuit.HoodLabel(NanoHoodForm.Hood), (Action)(() => ApplyWearChange(hoodLocked, () => nano.SetHoodForm(NanoHoodForm.Hood, false, true)))),
            (Comp_NanoBodysuit.HoodLabel(NanoHoodForm.Cat), (Action)(() => ApplyWearChange(hoodLocked, () => nano.SetHoodForm(NanoHoodForm.Cat, false, true)))),
            (Comp_NanoBodysuit.HoodLabel(NanoHoodForm.Glory), (Action)(() => ApplyWearChange(hoodLocked, () => nano.SetHoodForm(NanoHoodForm.Glory, false, true)))),
            (Comp_NanoBodysuit.HoodLabel(NanoHoodForm.None), (Action)(() => ApplyWearChange(hoodLocked, () => nano.SetHoodForm(NanoHoodForm.None, false, true)))),
        }, HoodFormIndex(nano.HoodForm));
        bool hoodStyleEnabled = nano.HoodForm != NanoHoodForm.None;
        if (hoodStyleEnabled)
        {
            Widgets.Label(new Rect(x1, y1, colW, 14f), "MilkCum.FluidAccessHoodStyle".Translate());
            y1 += 14f;
            y1 = DrawEnumButtons(x1, y1, colW, true, new[]
            {
                (Comp_NanoBodysuit.StyleLabel(NanoVisualStyle.Obsidian), (Action)(() => ApplyWearChange(hoodLocked, () => nano.SetHoodStyle(NanoVisualStyle.Obsidian, true)))),
                (Comp_NanoBodysuit.StyleLabel(NanoVisualStyle.Transparent), (Action)(() => ApplyWearChange(hoodLocked, () => nano.SetHoodStyle(NanoVisualStyle.Transparent, true)))),
                (Comp_NanoBodysuit.StyleLabel(NanoVisualStyle.Invisible), (Action)(() => ApplyWearChange(hoodLocked, () => nano.SetHoodStyle(NanoVisualStyle.Invisible, true)))),
                (Comp_NanoBodysuit.StyleLabel(NanoVisualStyle.Base), (Action)(() => ApplyWearChange(hoodLocked, () => nano.SetHoodStyle(NanoVisualStyle.Base, true)))),
            }, StyleIndex(nano.HoodStyle));
        }
        GUI.color = Color.white;

        // 中：同化进度摘要
        string assim = s.FullyAssimilated
            ? "MilkCum.FluidAccessFullyLatexBadge".Translate()
            : "MilkCum.FluidAccessRemoteNeed".Translate(Mathf.RoundToInt(s.AssimProgress * 100f));
        Widgets.Label(new Rect(x2, y2, colW, 36f), assim);
        y2 += 40f;
        if (!s.WearLeft.NullOrEmpty())
        {
            Widgets.Label(new Rect(x2, y2, colW, 80f), s.WearLeft);
            y2 += 84f;
        }

        // 右：头套锁 / 远程待机 / 远程状态（与原 DrawWearControls 同一套切换）
        if (nano.IsHololocked)
        {
            string hoodLockLab = "MilkCum.NanoHoodLock".Translate() + "："
                + (nano.HoodLocked ? "MilkCum.FluidAccessCtrlLocked".Translate() : "MilkCum.FluidAccessCtrlUnlocked".Translate());
            if (Widgets.ButtonText(new Rect(x3, y3, colW, 22f), hoodLockLab))
            {
                bool next = !nano.HoodLocked;
                ApplyWearChange(nano.HoodLocked, () => nano.SetHoodLocked(next));
                InvalidateSnapshot();
                NotifyStateChanged(producer);
            }
            y3 += 26f;
        }
        if (MilkCumDefOf.MilkCum_RemoteLatexStandby != null && producer.health?.hediffSet != null && AnyRemoteController(producer))
        {
            bool standbyNow = producer.health.hediffSet.HasHediff(MilkCumDefOf.MilkCum_RemoteLatexStandby);
            string standbyState = standbyNow ? "MilkCum.NanoStateOn".Translate() : "MilkCum.NanoStateOff".Translate();
            if (Widgets.ButtonText(new Rect(x3, y3, colW, 22f), "MilkCum.NanoRemoteStandbyToggle".Translate(standbyState)))
            {
                LatexCommonUtil.SetHediff(producer, MilkCumDefOf.MilkCum_RemoteLatexStandby, !standbyNow);
                InvalidateSnapshot();
                NotifyStateChanged(producer);
            }
            y3 += 26f;
        }
        string remote = s.FullyAssimilated
            ? "MilkCum.FluidAccessRemoteReady".Translate()
            : "MilkCum.FluidAccessRemoteNeed".Translate(Mathf.RoundToInt(s.AssimProgress * 100f));
        Widgets.Label(new Rect(x3, y3, colW, 36f), remote);

        Text.Font = GameFont.Small;
        return Mathf.Max(y1, y2, y3) + 4f;
    }

    float DrawWearControls(Rect panel, float y, float pad, FluidAccessSnapshot s)
    {
        Comp_NanoBodysuit nano = s.Nano;
        if (nano == null)
        {
            Text.Font = GameFont.Tiny;
            Widgets.Label(new Rect(panel.x + pad, y, panel.width - pad * 2, 40f),
                "MilkCum.FluidAccessWearNoNano".Translate());
            return y + 44f;
        }

        Text.Font = GameFont.Tiny;
        float x = panel.x + pad;
        float w = panel.width - pad * 2;
        Widgets.Label(new Rect(x, y, w, 16f), "MilkCum.FluidAccessBodyForm".Translate());
        y += 16f;
        // 衣身形态本身始终可选（收起后也要能换回来）；衣身收起时禁用的是衣身外观。
        // 整衣上锁时衣身形态/外观只能由持钥人改：与部位按钮同一派发（远程立即、否则走近、无授权拒绝）。
        bool bodyLocked = nano.IsHololocked;
        bool hoodLocked = nano.HoodLocked;
        y = DrawEnumButtons(x, y, w, true, new[]
        {
            (Comp_NanoBodysuit.BodyLabel(NanoBodyForm.Suit), (Action)(() => ApplyWearChange(bodyLocked, () => nano.SetBodyForm(NanoBodyForm.Suit, false, true)))),
            (Comp_NanoBodysuit.BodyLabel(NanoBodyForm.Robe), (Action)(() => ApplyWearChange(bodyLocked, () => nano.SetBodyForm(NanoBodyForm.Robe, false, true)))),
            (Comp_NanoBodysuit.BodyLabel(NanoBodyForm.Harness), (Action)(() => ApplyWearChange(bodyLocked, () => nano.SetBodyForm(NanoBodyForm.Harness, false, true)))),
            (Comp_NanoBodysuit.BodyLabel(NanoBodyForm.None), (Action)(() => ApplyWearChange(bodyLocked, () => nano.SetBodyForm(NanoBodyForm.None, false, true)))),
        }, BodyFormIndex(nano.BodyForm));

        bool bodyStyleEnabled = nano.BodyForm != NanoBodyForm.None;
        if (bodyStyleEnabled)
        {
            Widgets.Label(new Rect(x, y, w, 16f), "MilkCum.FluidAccessBodyStyle".Translate());
            y += 16f;
            y = DrawEnumButtons(x, y, w, true, new[]
            {
                (Comp_NanoBodysuit.StyleLabel(NanoVisualStyle.Obsidian), (Action)(() => ApplyWearChange(bodyLocked, () => nano.SetBodyStyle(NanoVisualStyle.Obsidian, true)))),
                (Comp_NanoBodysuit.StyleLabel(NanoVisualStyle.Transparent), (Action)(() => ApplyWearChange(bodyLocked, () => nano.SetBodyStyle(NanoVisualStyle.Transparent, true)))),
                (Comp_NanoBodysuit.StyleLabel(NanoVisualStyle.Invisible), (Action)(() => ApplyWearChange(bodyLocked, () => nano.SetBodyStyle(NanoVisualStyle.Invisible, true)))),
                (Comp_NanoBodysuit.StyleLabel(NanoVisualStyle.Base), (Action)(() => ApplyWearChange(bodyLocked, () => nano.SetBodyStyle(NanoVisualStyle.Base, true)))),
            }, StyleIndex(nano.BodyStyle));
        }
        GUI.color = Color.white;

        Widgets.Label(new Rect(x, y, w, 16f), "MilkCum.FluidAccessHoodForm".Translate());
        y += 16f;
        y = DrawEnumButtons(x, y, w, true, new[]
        {
            (Comp_NanoBodysuit.HoodLabel(NanoHoodForm.Hood), (Action)(() => ApplyWearChange(hoodLocked, () => nano.SetHoodForm(NanoHoodForm.Hood, false, true)))),
            (Comp_NanoBodysuit.HoodLabel(NanoHoodForm.Cat), (Action)(() => ApplyWearChange(hoodLocked, () => nano.SetHoodForm(NanoHoodForm.Cat, false, true)))),
            (Comp_NanoBodysuit.HoodLabel(NanoHoodForm.Glory), (Action)(() => ApplyWearChange(hoodLocked, () => nano.SetHoodForm(NanoHoodForm.Glory, false, true)))),
            (Comp_NanoBodysuit.HoodLabel(NanoHoodForm.None), (Action)(() => ApplyWearChange(hoodLocked, () => nano.SetHoodForm(NanoHoodForm.None, false, true)))),
        }, HoodFormIndex(nano.HoodForm));

        bool hoodStyleEnabled = nano.HoodForm != NanoHoodForm.None;
        if (hoodStyleEnabled)
        {
            Widgets.Label(new Rect(x, y, w, 16f), "MilkCum.FluidAccessHoodStyle".Translate());
            y += 16f;
            y = DrawEnumButtons(x, y, w, true, new[]
            {
                (Comp_NanoBodysuit.StyleLabel(NanoVisualStyle.Obsidian), (Action)(() => ApplyWearChange(hoodLocked, () => nano.SetHoodStyle(NanoVisualStyle.Obsidian, true)))),
                (Comp_NanoBodysuit.StyleLabel(NanoVisualStyle.Transparent), (Action)(() => ApplyWearChange(hoodLocked, () => nano.SetHoodStyle(NanoVisualStyle.Transparent, true)))),
                (Comp_NanoBodysuit.StyleLabel(NanoVisualStyle.Invisible), (Action)(() => ApplyWearChange(hoodLocked, () => nano.SetHoodStyle(NanoVisualStyle.Invisible, true)))),
                (Comp_NanoBodysuit.StyleLabel(NanoVisualStyle.Base), (Action)(() => ApplyWearChange(hoodLocked, () => nano.SetHoodStyle(NanoVisualStyle.Base, true)))),
            }, StyleIndex(nano.HoodStyle));
        }
        GUI.color = Color.white;

        // 原持钥人右键菜单里的「头套锁」：整衣上锁后可在此锁上/解开
        if (nano.IsHololocked)
        {
            string hoodLockLab = "MilkCum.NanoHoodLock".Translate() + "："
                + (nano.HoodLocked ? "MilkCum.FluidAccessCtrlLocked".Translate() : "MilkCum.FluidAccessCtrlUnlocked".Translate());
            if (Widgets.ButtonText(new Rect(x, y, 150f, 20f), hoodLockLab))
            {
                bool next = !nano.HoodLocked;
                ApplyWearChange(nano.HoodLocked, () => nano.SetHoodLocked(next));
            }
            y += 24f;
        }

        // 原持钥人右键菜单里的「远程待机」：仅当有产主可远程操控时显示
        if (MilkCumDefOf.MilkCum_RemoteLatexStandby != null && producer.health?.hediffSet != null && AnyRemoteController(producer))
        {
            bool standbyNow = producer.health.hediffSet.HasHediff(MilkCumDefOf.MilkCum_RemoteLatexStandby);
            string standbyState = standbyNow ? "MilkCum.NanoStateOn".Translate() : "MilkCum.NanoStateOff".Translate();
            if (Widgets.ButtonText(new Rect(x, y, 150f, 20f), "MilkCum.NanoRemoteStandbyToggle".Translate(standbyState)))
            {
                LatexCommonUtil.SetHediff(producer, MilkCumDefOf.MilkCum_RemoteLatexStandby, !standbyNow);
                producer.Drawer?.renderer?.SetAllGraphicsDirty();
                InvalidateSnapshot();
            }
            y += 24f;
        }

        Text.Font = GameFont.Small;
        return y;
    }

    static bool AnyRemoteController(Pawn target)
    {
        var cols = target?.Map?.mapPawns?.FreeColonistsSpawned;
        if (cols == null) return false;
        for (int i = 0; i < cols.Count; i++)
        {
            Pawn p = cols[i];
            if (p == null || p == target) continue;
            if (LatexAssimilationSystem.CanProducerRemoteControl(p, target)) return true;
        }
        return false;
    }

    /// <summary>穿戴面板改动统一走部位按钮的派发；成功后刷新快照。</summary>
    void ApplyWearChange(bool controlLocked, Action change)
    {
        CatheterControlDispatch.TryApplyPartControl(producer, controlLocked, () =>
        {
            change();
            InvalidateSnapshot();
            NotifyStateChanged(producer);
        });
    }

    // 按钮顺序与枚举值不同，按按钮排列给出 ✓ 的下标。
    static int BodyFormIndex(NanoBodyForm f) => f switch
    {
        NanoBodyForm.Suit => 0,
        NanoBodyForm.Robe => 1,
        NanoBodyForm.Harness => 2,
        _ => 3,
    };

    static int HoodFormIndex(NanoHoodForm f) => f switch
    {
        NanoHoodForm.Hood => 0,
        NanoHoodForm.Cat => 1,
        NanoHoodForm.Glory => 2,
        _ => 3,
    };

    static int StyleIndex(NanoVisualStyle s) => s switch
    {
        NanoVisualStyle.Obsidian => 0,
        NanoVisualStyle.Transparent => 1,
        NanoVisualStyle.Invisible => 2,
        _ => 3,
    };

    float DrawEnumButtons(float x, float y, float w, bool enabled, (string label, Action action)[] items, int selected)
    {
        float gap = 3f;
        float bw = (w - gap * (items.Length - 1)) / items.Length;
        for (int i = 0; i < items.Length; i++)
        {
            Rect r = new(x + i * (bw + gap), y, bw, 20f);
            bool on = selected == i;
            if (!enabled)
            {
                GUI.color = Color.gray;
                Widgets.DrawBoxSolid(r, new Color(0.2f, 0.2f, 0.2f, 0.4f));
                Text.Anchor = TextAnchor.MiddleCenter;
                Text.Font = GameFont.Tiny;
                Widgets.Label(r, items[i].label);
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = Color.white;
            }
            else if (Widgets.ButtonText(r, (on ? "✓ " : "") + items[i].label))
                items[i].action();
        }
        return y + 22f;
    }


    /// <summary>任一相关部位上锁：胸部门禁、纳米衣整衣/头套/胸/下体/尿道/后庭锁、导尿管锁、带锁生殖器泵。</summary>
    static bool HasAnyRelevantLock(Pawn producer)
    {
        if (producer == null) return false;
        if (BreastAccess.WearerHasAccessGate(producer)) return true;
        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(producer);
        if (nano != null && (nano.IsHololocked || nano.HoodLocked || nano.BreastsLocked || nano.GenitalsLocked
            || nano.UrethraLocked || nano.AnusLocked))
            return true;
        if (CatheterControlDispatch.IsCatheterLocked(producer)) return true;
        Apparel genitalPump = Comp_PortableGenitalPumpBase.GetWornGenitalPump(producer, lockedOnly: true);
        if (genitalPump != null && !NanoBodysuitUtility.IsNanoSuit(genitalPump)) return true;
        return false;
    }

    static Apparel StandaloneGenitalPump(Pawn producer)
    {
        Apparel pump = Comp_PortableGenitalPumpBase.GetWornGenitalPump(producer);
        if (pump == null || NanoBodysuitUtility.IsNanoSuit(pump)) return null;
        return pump;
    }

    static Apparel StandaloneBreastPump(Pawn producer)
    {
        Apparel pump = Comp_PortableBreastPump.GetWornBreastPump(producer);
        if (pump == null || NanoBodysuitUtility.IsNanoSuit(pump)) return null;
        return pump;
    }

    static bool ActorHasKeyForProducer(Pawn actor, Pawn producer)
    {
        if (actor == null || producer == null) return false;
        Apparel pump = Comp_PortableBreastPump.GetWornBreastPump(producer);
        if (pump != null && RjwBondageHelper.HasMatchingHolokey(actor, pump))
            return true;
        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(producer);
        if (nano?.Suit != null && RjwBondageHelper.HasMatchingHolokey(actor, nano.Suit))
            return true;
        if (producer.apparel?.WornApparel != null)
        {
            for (int i = 0; i < producer.apparel.WornApparel.Count; i++)
            {
                Apparel ap = producer.apparel.WornApparel[i];
                if (ap != null && Comp_LockableApparel.IsLockedApparel(ap) && RjwBondageHelper.HasMatchingHolokey(actor, ap))
                    return true;
            }
        }
        return false;
    }

    void DrawCheckColumn(Rect box, List<Pawn> list, Pawn p, bool enabled, string tip = null, bool lockOverride = false, bool forceOn = false, bool forceClosed = false)
    {
        if (lockOverride)
        {
            // forceOn：持钥/产主行强制勾上（可写入名单以便持久显示）。
            // forceClosed：有锁时其他人行关闭显示，但不从名单删除，钥匙离开后原勾选仍在。
            if (forceOn && !forceClosed && list != null && !list.Contains(p))
                SetInList(list, p, true);
            bool on;
            if (forceClosed)
                on = false;
            else
                on = forceOn || (list != null && list.Contains(p));
            bool display = on;
            Widgets.Checkbox(box.position, ref display, 24f, disabled: true);
            string tipText = tip;
            if (forceClosed)
            {
                string closed = "MilkCum.RestrictKeyholderClosesOthersTip".Translate();
                tipText = tipText.NullOrEmpty() ? closed : tipText + "\n" + closed;
            }
            else if (on)
            {
                string keep = "MilkCum.RestrictLockedKeepWhitelistTip".Translate();
                tipText = tipText.NullOrEmpty() ? keep : tipText + "\n" + keep;
            }
            if (!tipText.NullOrEmpty())
                TooltipHandler.TipRegion(box, tipText);
            return;
        }
        if (enabled)
        {
            bool on = list != null && list.Contains(p);
            bool prev = on;
            Widgets.Checkbox(box.position, ref on, 24f, paintable: true);
            if (on != prev)
                SetInList(list, p, on);
            if (!tip.NullOrEmpty())
                TooltipHandler.TipRegion(box, tip);
        }
        else
        {
            bool off = false;
            Widgets.Checkbox(box.position, ref off, 24f, disabled: true);
            if (!tip.NullOrEmpty())
                TooltipHandler.TipRegion(box, tip);
        }
    }

    void DrawHeaderCheck(ref float cx, float y, string label, string tip, List<Pawn> list, Func<Pawn, bool> canToggle)
    {
        // 列头只显示列名，不再提供全选勾选框。
        Rect head = new(cx, y + 18f, CheckColW, 20f);
        Text.Font = GameFont.Tiny;
        Text.Anchor = TextAnchor.UpperCenter;
        Widgets.Label(new Rect(head.x, head.y - 18f, CheckColW, 18f), label);
        Text.Anchor = TextAnchor.UpperLeft;
        Text.Font = GameFont.Small;
        if (!tip.NullOrEmpty())
            TooltipHandler.TipRegion(new Rect(cx, y, CheckColW, 38f), tip);
        cx += CheckColW;
    }

    public override void DoWindowContents(Rect inRect)
    {
        if (comp == null || producer == null || producer.Destroyed)
        {
            Close();
            return;
        }

        if (!PawnColumnWorker_ProducerRestrictions.TryGetProducerFlags(producer, out bool showMilk, out bool hasCum))
            showMilk = hasCum = false;
        ConsumeLabelMode mode = showMilk && hasCum
            ? ConsumeLabelMode.Both
            : hasCum ? ConsumeLabelMode.Cum : ConsumeLabelMode.Milk;

        FluidAccessSnapshot s = Snap();

        float y = inRect.y;
        Text.Font = GameFont.Medium;
        Widgets.Label(new Rect(inRect.x, y, inRect.width, 32f), "MilkCum.ProducerRestrictionsTitle".Translate(producer.LabelShort));
        Text.Font = GameFont.Small;
        y += 34f;

        y = DrawWearStrip(inRect, y, s);
        y = DrawPartCards(inRect, y, s);
        y = DrawDetailPanel(inRect, y, s);
        Widgets.DrawLineHorizontal(inRect.x, y - 2f, inRect.width);
        y += 4f;

        // 部位无权限名单时显示说明，不画勾选表
        if (focus == FluidAccessPartFocus.Bladder)
        {
            Widgets.Label(new Rect(inRect.x, y, inRect.width, 48f), "MilkCum.FluidAccessBladderNoPerm".Translate());
            return;
        }
        if (focus == FluidAccessPartFocus.Anus)
        {
            Widgets.Label(new Rect(inRect.x, y, inRect.width, 48f), "MilkCum.FluidAccessAnusNoPerm".Translate());
            return;
        }
        if (focus == FluidAccessPartFocus.Wear)
        {
            Widgets.Label(new Rect(inRect.x, y, inRect.width, 36f), "MilkCum.FluidAccessWearNoPermHint".Translate());
            return;
        }
        if (focus == FluidAccessPartFocus.Genitals && s.HasVaginaOnly)
        {
            Widgets.Label(new Rect(inRect.x, y, inRect.width, 48f), "MilkCum.FluidAccessGenitalsNoPermFemale".Translate());
            return;
        }

        y = DrawSelfOpsRow(inRect, y, showMilk);

        bool milkCols = showMilk && (focus == FluidAccessPartFocus.All || focus == FluidAccessPartFocus.Breasts);
        bool cumCols = (focus == FluidAccessPartFocus.Genitals && s.HasCumProducer)
            || (focus == FluidAccessPartFocus.All && hasCum && !showMilk);
        bool milkConsume = milkCols || (focus == FluidAccessPartFocus.All && showMilk);
        bool cumConsume = (focus == FluidAccessPartFocus.Genitals && s.HasCumProducer)
            || (focus == FluidAccessPartFocus.All && hasCum && !showMilk);
        // All + both: 吃奶列用 allowedConsumers；私处卡用 allowedCumConsumers
        bool bothOverview = focus == FluidAccessPartFocus.All && showMilk && hasCum;

        // 敲定 UI：自控行下多余灰字提示已去掉（item u）

        SyncFilterChipLabels(showMilk);
        Text.Font = GameFont.Tiny;
        string scopeName = focus switch
        {
            FluidAccessPartFocus.Breasts => "MilkCum.FluidAccessScopeBreasts".Translate(),
            FluidAccessPartFocus.Genitals => "MilkCum.FluidAccessScopeGenitals".Translate(),
            FluidAccessPartFocus.Bladder => "MilkCum.FluidAccessScopeBladder".Translate(),
            FluidAccessPartFocus.Anus => "MilkCum.FluidAccessScopeAnus".Translate(),
            FluidAccessPartFocus.Wear => "MilkCum.FluidAccessScopeWear".Translate(),
            _ => "MilkCum.FluidAccessScopeAll".Translate(),
        };
        Widgets.Label(new Rect(inRect.x, y, inRect.width, 18f), "MilkCum.FluidAccessFilterScope".Translate(scopeName));
        y += 16f;
        Text.Font = GameFont.Small;
        float searchW = Mathf.Min(200f, inRect.width * 0.42f);
        Rect searchRect = new(inRect.xMax - searchW, y, searchW, QuickSearchWidget.WidgetHeight);
        float chipW = inRect.width - searchW - 8f;
        float chipH = SettingsUi.ChipsHeight(filterChipLabels, chipW);
        Rect chipRect = new(inRect.x, y, chipW, chipH);
        int prevChip = filterChipIndex;
        SettingsUi.DrawChips(chipRect, filterChipLabels, ref filterChipIndex);
        searchWidget.OnGUI(searchRect);
        if (filterChipIndex != prevChip)
            InvalidateRows();
        y += Mathf.Max(chipH, QuickSearchWidget.WidgetHeight) + 6f;

        int checkCols = 0;
        if (milkCols) checkCols += 3;
        if (milkConsume && !cumConsume) checkCols += 1;
        if (cumConsume) checkCols += 1;
        if (bothOverview) checkCols = 4; // suckle/hand/machine/eat(milk+cum shared display uses consumers; cum list separate only on genital card)
        if (checkCols <= 0) checkCols = 1;

        float checksW = checkCols * CheckColW;
        float rightFixed = RelColW + checksW;
        float contentW = inRect.width - ScrollGutter;
        Rect head = new(inRect.x, y, contentW, HeaderH);
        float nameW = head.width - rightFixed - IconH - 8f;
        Widgets.Label(new Rect(head.x + IconH + 4f, head.y, nameW, HeaderH), "Name".Translate());
        Rect relHead = new(head.xMax - rightFixed, head.y, RelColW, HeaderH);
        Widgets.Label(relHead, "MilkCum.RestrictColRelation".Translate());
        TooltipHandler.TipRegion(relHead, "MilkCum.RestrictColRelationTip".Translate());
        float cx = head.xMax - checksW;
        Text.Anchor = TextAnchor.MiddleCenter;
        Breastfeed bfHead = PolicyFor(producer, out bool overseerBfHead);
        if (milkCols || bothOverview)
        {
            bool ReachAllows(Pawn p) => BreastAccess.CanReachBreasts(p, producer, out _);
            DrawHeaderCheck(ref cx, head.y,
                "MilkCum.RestrictColSuckle".Translate(), "MilkCum.WhoCanSuckleFromMe".Translate(),
                comp.allowedSucklers,
                p => ReachAllows(p) && (IsSucklerCandidate(p, bfHead, overseerBfHead) || (comp.allowedSucklers?.Contains(p) ?? false)));
            DrawHeaderCheck(ref cx, head.y,
                "MilkCum.RestrictColHand".Translate(), "MilkCum.RestrictColHandTip".Translate(),
                comp.allowedHandMilkers,
                p => ReachAllows(p) && (IsMilkerCandidate(p)
                    || (comp.allowedHandMilkers?.Contains(p) ?? false)
                    || (comp.allowedMachineMilkers?.Contains(p) ?? false)));
            DrawHeaderCheck(ref cx, head.y,
                "MilkCum.RestrictColMachine".Translate(), "MilkCum.RestrictColMachineTip".Translate(),
                comp.allowedMachineMilkers,
                p => ReachAllows(p) && (IsMilkerCandidate(p)
                    || (comp.allowedHandMilkers?.Contains(p) ?? false)
                    || (comp.allowedMachineMilkers?.Contains(p) ?? false)));
        }
        if (focus == FluidAccessPartFocus.Genitals && s.HasCumProducer)
        {
            DrawHeaderCheck(ref cx, head.y,
                "MilkCum.RestrictColConsumeCum".Translate(), "MilkCum.WhoCanUseMyCumProducts".Translate(),
                comp.allowedCumConsumers,
                p => IsConsumerCandidate(p) || (comp.allowedCumConsumers?.Contains(p) ?? false));
        }
        else if (milkConsume || bothOverview || (focus == FluidAccessPartFocus.All && !showMilk && hasCum))
        {
            string consumeLabel = mode switch
            {
                ConsumeLabelMode.Cum => "MilkCum.RestrictColConsumeCum".Translate(),
                ConsumeLabelMode.Both => "MilkCum.RestrictColConsumeBoth".Translate(),
                _ => "MilkCum.RestrictColConsumeMilk".Translate(),
            };
            string consumeTip = mode switch
            {
                ConsumeLabelMode.Cum => "MilkCum.WhoCanUseMyCumProducts".Translate(),
                ConsumeLabelMode.Both => "MilkCum.WhoCanUseMyBothProducts".Translate(),
                _ => "MilkCum.WhoCanUseMyMilkProducts".Translate(),
            };
            List<Pawn> consumeList = mode == ConsumeLabelMode.Cum ? comp.allowedCumConsumers : comp.allowedConsumers;
            // 兼容：总览 Both 仍用 allowedConsumers；纯精用 cum 列表
            if (mode == ConsumeLabelMode.Cum)
                consumeList = comp.allowedCumConsumers;
            DrawHeaderCheck(ref cx, head.y, consumeLabel, consumeTip, consumeList,
                p => IsConsumerCandidate(p) || (consumeList?.Contains(p) ?? false));
        }
        Text.Anchor = TextAnchor.UpperLeft;
        y += 18f + 20f + 2f;

        List<Pawn> rows = GetRowsCached();
        float viewH = inRect.yMax - y;
        float viewW = inRect.width - ScrollGutter;
        Rect outRect = new(inRect.x, y, inRect.width, viewH);
        Rect viewRect = new(0f, 0f, viewW, Mathf.Max(viewH, rows.Count * RowH + 4f));
        Widgets.BeginScrollView(outRect, ref scrollPos, viewRect);
        float ry = 0f;
        if (rows.Count == 0)
        {
            GUI.color = Color.gray;
            Widgets.Label(new Rect(0f, ry, viewW, RowH), "MilkCum.RestrictEmpty".Translate());
            GUI.color = Color.white;
        }
        for (int i = 0; i < rows.Count; i++)
        {
            Pawn p = rows[i];
            Rect row = new(0f, ry, viewW, RowH);
            if (i % 2 == 0)
                Widgets.DrawHighlight(row);
            if (Mouse.IsOver(row))
                Widgets.DrawHighlight(row);

            Widgets.ThingIcon(new Rect(row.x, row.y + 1f, IconH, IconH), p);
            string role = RoleTag(p, producer);
            string name = role.NullOrEmpty() ? p.LabelCap : (p.LabelCap + " (" + role + ")");
            Widgets.Label(new Rect(row.x + IconH + 4f, row.y, nameW, RowH), name);
            Widgets.Label(new Rect(row.xMax - rightFixed, row.y, RelColW, RowH), RelationLabel(producer, p));

            float boxX = row.xMax - checksW + (CheckColW - 24f) / 2f;
            bool sealPresent = BreastAccess.WearerHasAccessGate(producer);
            bool breastLock = AccessGate.HasPartWhitelistLock(producer, AccessGatePart.Breasts);
            bool genitalLock = AccessGate.HasPartWhitelistLock(producer, AccessGatePart.Genitals);
            bool hasLock = breastLock;
            bool isProducerRow = p == producer;
            // 仅在该部位仍锁着时：持钥/产主行强制勾上锁死；其他人关闭。解锁后恢复原勾选，可再改。不删名单。
            bool forceLockOn = hasLock && (ActorHasKeyForProducer(p, producer) || isProducerRow);
            bool forceClosed = hasLock && !forceLockOn;
            bool cumForceOn = genitalLock && (ActorHasKeyForProducer(p, producer) || isProducerRow);
            bool cumForceClosed = genitalLock && !cumForceOn;
            if (milkCols || bothOverview)
            {
                bool canReach = AccessGate.CanReachBreasts(p, producer, out _);
                // 无钥匙时灰勾；持钥/产主行强制勾上并锁死；有锁时其他人关闭
                bool noKey = sealPresent && !ActorHasKeyForProducer(p, producer)
                    && !AccessGate.CanReachBreasts(p, producer, out _) && !forceLockOn && !forceClosed;
                string noKeyTip = noKey ? "MilkCum.RestrictOtherNoKeyTip".Translate() : null;
                bool lockOverride = noKey || forceLockOn || forceClosed;

                DrawCheckColumn(new Rect(boxX, row.y + 3f, 24f, 24f), comp.allowedSucklers, p,
                    canReach && (IsSucklerCandidate(p, bfHead, overseerBfHead) || (comp.allowedSucklers?.Contains(p) ?? false)),
                    noKeyTip, lockOverride: lockOverride, forceOn: forceLockOn, forceClosed: forceClosed);
                boxX += CheckColW;
                DrawCheckColumn(new Rect(boxX, row.y + 3f, 24f, 24f), comp.allowedHandMilkers, p,
                    canReach && (IsMilkerCandidate(p) || (comp.allowedHandMilkers?.Contains(p) ?? false) || (comp.allowedMachineMilkers?.Contains(p) ?? false)),
                    noKeyTip, lockOverride: lockOverride, forceOn: forceLockOn, forceClosed: forceClosed);
                boxX += CheckColW;
                DrawCheckColumn(new Rect(boxX, row.y + 3f, 24f, 24f), comp.allowedMachineMilkers, p,
                    canReach && (IsMilkerCandidate(p) || (comp.allowedHandMilkers?.Contains(p) ?? false) || (comp.allowedMachineMilkers?.Contains(p) ?? false)),
                    noKeyTip, lockOverride: lockOverride, forceOn: forceLockOn, forceClosed: forceClosed);
                boxX += CheckColW;
            }

            if (focus == FluidAccessPartFocus.Genitals && s.HasCumProducer)
            {
                DrawCheckColumn(new Rect(boxX, row.y + 3f, 24f, 24f), comp.allowedCumConsumers, p,
                    IsConsumerCandidate(p) || (comp.allowedCumConsumers?.Contains(p) ?? false),
                    lockOverride: cumForceOn || cumForceClosed, forceOn: cumForceOn, forceClosed: cumForceClosed);
            }
            else if (milkConsume || bothOverview || (focus == FluidAccessPartFocus.All && !showMilk && hasCum))
            {
                List<Pawn> consumeList = mode == ConsumeLabelMode.Cum ? comp.allowedCumConsumers : comp.allowedConsumers;
                bool cumOnly = mode == ConsumeLabelMode.Cum;
                DrawCheckColumn(new Rect(boxX, row.y + 3f, 24f, 24f), consumeList, p,
                    IsConsumerCandidate(p) || (consumeList?.Contains(p) ?? false),
                    lockOverride: cumOnly ? (cumForceOn || cumForceClosed) : (forceLockOn || forceClosed),
                    forceOn: cumOnly ? cumForceOn : forceLockOn,
                    forceClosed: cumOnly ? cumForceClosed : forceClosed);
            }
            ry += RowH;
        }
        Widgets.EndScrollView();
    }
    float DrawPartControlBar(Rect panel, float y, float pad, FluidAccessSnapshot s)
    {
        Comp_NanoBodysuit nano = s.Nano;
        // 整衣上锁时始终显示部位控制条，解锁某部位后仍能再次上锁。
        bool suitLocked = nano != null && nano.IsHololocked;
        bool hasLockOrDevice = focus switch
        {
            FluidAccessPartFocus.Breasts => nano != null && (suitLocked || nano.BreastsLocked || nano.BreastPumpMode != NanoPumpMode.Off || nano.OpenBreasts),
            FluidAccessPartFocus.Genitals => nano != null && (suitLocked || nano.GenitalsLocked || nano.GenitalPumpMode != NanoPumpMode.Off || nano.OpenGenitals),
            FluidAccessPartFocus.Anus => nano != null && (suitLocked || nano.AnusLocked || nano.OpenAnus || nano.AddedPlug),
            // 独立导尿管不依赖纳米衣
            FluidAccessPartFocus.Bladder => (nano != null && (suitLocked || nano.UrethraLocked || nano.HasBuiltInCatheter)) || MilkCum.Milk.Fluids.CatheterUtility.GetWornCatheterComp(producer) != null,
            _ => false
        };
        if (focus == FluidAccessPartFocus.Breasts && StandaloneBreastPump(producer) != null)
            hasLockOrDevice = true;
        if (focus == FluidAccessPartFocus.Genitals && StandaloneGenitalPump(producer) != null)
            hasLockOrDevice = true;
        if (!hasLockOrDevice)
            return y;

        Rect bar = new(panel.x + pad, y, panel.width - pad * 2, 22f);
        Widgets.DrawBoxSolid(bar, new Color(0.18f, 0.18f, 0.22f, 0.8f));
        Text.Font = GameFont.Tiny;
        float x = bar.x + 4f;

        if (nano != null && focus == FluidAccessPartFocus.Breasts)
        {
            bool partLocked = nano.BreastsLocked;
            string lockLab = partLocked
                ? "MilkCum.FluidAccessBreastLockUnlock".Translate()
                : "MilkCum.FluidAccessBreastLockLock".Translate();
            if (Widgets.ButtonText(new Rect(x, bar.y + 1f, 88f, 20f), lockLab))
            {
                CatheterControlDispatch.TryApplyPartControl(producer, partLocked, () =>
                {
                    nano.SetBreastsLocked(!nano.BreastsLocked);
                    InvalidateSnapshot();
                    NotifyStateChanged(producer);
                }, AccessGatePart.Breasts);
            }
            x += 92f;
            // 部位解锁后开口由小人自己 AI 开关，持钥控制条不显示开口
            if (partLocked)
            {
                string breastOpenLab = nano.OpenBreasts ? "MilkCum.NanoOpeningToClose".Translate() : "MilkCum.NanoOpeningToOpen".Translate();
                if (Widgets.ButtonText(new Rect(x, bar.y + 1f, 88f, 20f), breastOpenLab))
                {
                    bool nextOpen = !nano.OpenBreasts;
                    CatheterControlDispatch.TryApplyPartControl(producer, partLocked, () =>
                    {
                        nano.SetOpening(breasts: nextOpen, byKeyholder: true);
                        InvalidateSnapshot();
                        NotifyStateChanged(producer);
                    }, AccessGatePart.Breasts);
                }
                x += 92f;
            }
            bool open = nano.OpenBreasts;
            bool pumpOn = nano.BreastPumpMode != NanoPumpMode.Off;
            // 开口开时纳米泵已拆下，不显示泵与档位
            if (!open)
            {
                string pumpLab = pumpOn
                    ? "MilkCum.FluidAccessBreastPumpToOff".Translate()
                    : "MilkCum.FluidAccessBreastPumpToOn".Translate();
                if (Widgets.ButtonText(new Rect(x, bar.y + 1f, 72f, 20f), pumpLab))
                {
                    CatheterControlDispatch.TryApplyPartControl(producer, partLocked, () =>
                    {
                        nano.SetBreastPumpMode(pumpOn ? NanoPumpMode.Off : NanoPumpMode.Basic, byKeyholder: true);
                        InvalidateSnapshot();
                        NotifyStateChanged(producer);
                    }, AccessGatePart.Breasts);
                }
                x += 76f;
                if (pumpOn)
                {
                    bool forced = nano.BreastPumpMode == NanoPumpMode.Forced;
                    if (Widgets.ButtonText(new Rect(x, bar.y + 1f, 56f, 20f),
                            forced ? "MilkCum.FluidAccessPumpForced".Translate() : "MilkCum.FluidAccessPumpBasic".Translate(),
                            active: nano.IsHololocked))
                    {
                        CatheterControlDispatch.TryApplyPartControl(producer, partLocked, () =>
                        {
                            nano.SetBreastPumpMode(forced ? NanoPumpMode.Basic : NanoPumpMode.Forced, byKeyholder: true);
                            InvalidateSnapshot();
                            NotifyStateChanged(producer);
                        }, AccessGatePart.Breasts);
                    }
                    x += 60f;
                }
            }
            x = DrawBagHangButtons(bar, x, partLocked, AccessGatePart.Breasts);
        }
        else if (nano != null && focus == FluidAccessPartFocus.Genitals)
        {
            bool partLocked = nano.GenitalsLocked;
            string lockLab = partLocked
                ? "MilkCum.FluidAccessGenitalLockUnlock".Translate()
                : "MilkCum.FluidAccessGenitalLockLock".Translate();
            if (Widgets.ButtonText(new Rect(x, bar.y + 1f, 96f, 20f), lockLab))
            {
                CatheterControlDispatch.TryApplyPartControl(producer, partLocked, () =>
                {
                    nano.SetGenitalsLocked(!nano.GenitalsLocked);
                    InvalidateSnapshot();
                    NotifyStateChanged(producer);
                }, AccessGatePart.Genitals);
            }
            x += 100f;
            if (partLocked)
            {
                string genitalOpenLab = nano.OpenGenitals ? "MilkCum.NanoOpeningToClose".Translate() : "MilkCum.NanoOpeningToOpen".Translate();
                if (Widgets.ButtonText(new Rect(x, bar.y + 1f, 88f, 20f), genitalOpenLab))
                {
                    bool nextOpen = !nano.OpenGenitals;
                    CatheterControlDispatch.TryApplyPartControl(producer, partLocked, () =>
                    {
                        nano.SetOpening(genitals: nextOpen, byKeyholder: true);
                        InvalidateSnapshot();
                        NotifyStateChanged(producer);
                    }, AccessGatePart.Genitals);
                }
                x += 92f;
            }
            bool open = nano.OpenGenitals;
            bool pumpOn = nano.GenitalPumpMode != NanoPumpMode.Off;
            if (!open)
            {
                string pumpLab = pumpOn
                    ? "MilkCum.FluidAccessGenitalPumpToOff".Translate()
                    : "MilkCum.FluidAccessGenitalPumpToOn".Translate();
                if (Widgets.ButtonText(new Rect(x, bar.y + 1f, 72f, 20f), pumpLab))
                {
                    CatheterControlDispatch.TryApplyPartControl(producer, partLocked, () =>
                    {
                        nano.SetGenitalPumpMode(pumpOn ? NanoPumpMode.Off : NanoPumpMode.Basic, byKeyholder: true);
                        InvalidateSnapshot();
                        NotifyStateChanged(producer);
                    }, AccessGatePart.Genitals);
                }
                x += 76f;
                if (pumpOn)
                {
                    bool genitalForced = nano.GenitalPumpMode == NanoPumpMode.Forced;
                    if (Widgets.ButtonText(new Rect(x, bar.y + 1f, 56f, 20f),
                            genitalForced ? "MilkCum.FluidAccessPumpForced".Translate() : "MilkCum.FluidAccessPumpBasic".Translate(),
                            active: nano.IsHololocked))
                    {
                        CatheterControlDispatch.TryApplyPartControl(producer, partLocked, () =>
                        {
                            nano.SetGenitalPumpMode(genitalForced ? NanoPumpMode.Basic : NanoPumpMode.Forced, byKeyholder: true);
                            InvalidateSnapshot();
                            NotifyStateChanged(producer);
                        }, AccessGatePart.Genitals);
                    }
                    x += 60f;
                }
            }
            x = DrawBagHangButtons(bar, x, partLocked, AccessGatePart.Genitals);
        }
        else if (nano != null && focus == FluidAccessPartFocus.Anus)
        {
            bool partLocked = nano.AnusLocked;
            string lockLab = partLocked
                ? "MilkCum.FluidAccessAnusLockUnlock".Translate()
                : "MilkCum.FluidAccessAnusLockLock".Translate();
            if (Widgets.ButtonText(new Rect(x, bar.y + 1f, 96f, 20f), lockLab))
            {
                CatheterControlDispatch.TryApplyPartControl(producer, partLocked, () =>
                {
                    nano.SetAnusLocked(!nano.AnusLocked);
                    InvalidateSnapshot();
                    NotifyStateChanged(producer);
                }, AccessGatePart.Anus);
            }
            x += 100f;
            if (partLocked)
            {
                string anusOpenLab = nano.OpenAnus ? "MilkCum.NanoOpeningToClose".Translate() : "MilkCum.NanoOpeningToOpen".Translate();
                if (Widgets.ButtonText(new Rect(x, bar.y + 1f, 88f, 20f), anusOpenLab))
                {
                    bool nextOpen = !nano.OpenAnus;
                    CatheterControlDispatch.TryApplyPartControl(producer, partLocked, () =>
                    {
                        nano.SetOpening(anus: nextOpen, byKeyholder: true);
                        InvalidateSnapshot();
                        NotifyStateChanged(producer);
                    }, AccessGatePart.Anus);
                }
                x += 92f;
            }
            // 开口开时内置塞已收起，不显示肛塞按钮
            if (!nano.OpenAnus && NanoBodysuitUtility.PluggedDef != null && nano.BodyForm != NanoBodyForm.None)
            {
                string plugLab = nano.PlugWorn
                    ? "MilkCum.NanoPlugRemoveBtn".Translate()
                    : "MilkCum.NanoPlugWearBtn".Translate();
                if (Widgets.ButtonText(new Rect(x, bar.y + 1f, 96f, 20f), plugLab))
                {
                    bool nextWorn = !nano.PlugWorn;
                    CatheterControlDispatch.TryApplyPartControl(producer, partLocked, () =>
                    {
                        nano.SetPlugWorn(nextWorn, byKeyholder: true);
                        InvalidateSnapshot();
                        NotifyStateChanged(producer);
                    }, AccessGatePart.Anus);
                }
                x += 100f;
            }
            x = DrawBagHangButtons(bar, x, partLocked, AccessGatePart.Anus);
        }


        else if (nano == null && focus == FluidAccessPartFocus.Breasts)
        {
            // 独立便携吸奶泵：泵开关 + 基础/强力（与原右键独立泵菜单同一组设置）
            Apparel bp = StandaloneBreastPump(producer);
            var bpc = bp?.TryGetComp<Comp_PortableBreastPump>();
            if (bpc != null)
            {
                x = DrawStandalonePumpButtons(bar, x, bpc.AutoPump, bpc.ForcedMode, bpc.IsLockedPump,
                    on => bpc.SetAutoPump(on), forced => bpc.SetForcedMode(forced), AccessGatePart.Breasts);
                x = DrawBagHangButtons(bar, x, bpc.IsLockedPump, AccessGatePart.Breasts);
            }
        }
        else if (nano == null && focus == FluidAccessPartFocus.Genitals)
        {
            // 独立吸精泵 / 吸阴泵
            Apparel gp = StandaloneGenitalPump(producer);
            var gpc = gp?.TryGetComp<Comp_PortableGenitalPumpBase>();
            if (gpc != null)
            {
                x = DrawStandalonePumpButtons(bar, x, gpc.AutoPump, gpc.ForcedMode, gpc.IsLockedPump,
                    on => gpc.SetAutoPump(on), forced => gpc.SetForcedMode(forced), AccessGatePart.Genitals);
                x = DrawBagHangButtons(bar, x, gpc.IsLockedPump, AccessGatePart.Genitals);
            }
        }

        else if (focus == FluidAccessPartFocus.Bladder)
        {
            bool hasCath = MilkCum.Milk.Fluids.CatheterUtility.TryGetActiveCatheter(
                producer, out bool valveOpen, out _, out _, out var hang);
            bool urethraOpen = nano != null && nano.OpenUrethra;
            bool partLocked = nano != null && nano.UrethraLocked;
            if (nano != null)
            {
                string lockLab = partLocked
                    ? "MilkCum.FluidAccessUrethraLockUnlock".Translate()
                    : "MilkCum.FluidAccessUrethraLockLock".Translate();
                if (Widgets.ButtonText(new Rect(x, bar.y + 1f, 96f, 20f), lockLab))
                {
                    CatheterControlDispatch.TryApplyPartControl(producer, partLocked, () =>
                    {
                        nano.SetUrethraLocked(!nano.UrethraLocked);
                        InvalidateSnapshot();
                        NotifyStateChanged(producer);
                    }, AccessGatePart.Urethra);
                }
                x += 100f;
                if (partLocked)
                {
                    string urethraOpenLab = nano.OpenUrethra ? "MilkCum.NanoOpeningToClose".Translate() : "MilkCum.NanoOpeningToOpen".Translate();
                    if (Widgets.ButtonText(new Rect(x, bar.y + 1f, 88f, 20f), urethraOpenLab))
                    {
                        bool nextOpen = !nano.OpenUrethra;
                        CatheterControlDispatch.TryApplyPartControl(producer, partLocked, () =>
                        {
                            nano.SetOpening(byKeyholder: true, urethra: nextOpen);
                            InvalidateSnapshot();
                            NotifyStateChanged(producer);
                        }, AccessGatePart.Urethra);
                    }
                    x += 92f;
                }
            }
            // 开口开时纳米活体不进入，阀门/挂袋等内置控制不显示（不在开口时拆除导尿管）
            if (hasCath && !urethraOpen)
            {
                if (Widgets.ButtonText(new Rect(x, bar.y + 1f, 70f, 20f),
                        valveOpen ? "MilkCum.CatheterValveOpenLabel".Translate() : "MilkCum.CatheterValveClosedLabel".Translate()))
                {
                    bool __nextValve = !valveOpen;
                    CatheterControlDispatch.TryApplyPartControl(producer, MilkCum.Milk.Fluids.CatheterControlDispatch.IsCatheterLocked(producer), () =>
                    {
                        CatheterUtility.TrySetValve(producer, __nextValve, byKeyholder: true);
                        InvalidateSnapshot();
                        NotifyStateChanged(producer);
                    }, AccessGatePart.Urethra);
                }
                x += 74f;
                x = DrawBagHangButtons(bar, x, MilkCum.Milk.Fluids.CatheterControlDispatch.IsCatheterLocked(producer), AccessGatePart.Urethra);
                if (MilkCum.Milk.Helpers.LatexDualResonanceHelper.TryGetMutualPartner(producer, out var linkPartner, out _, out _)
                    && linkPartner != null)
                {
                    bool paused = MilkCum.Milk.Fluids.CatheterLinkUtility.IsAutoLinkPaused(producer);
                    string linkBtn = paused
                        ? "MilkCum.CatheterLinkPaused".Translate()
                        : "MilkCum.CatheterLinkToggle".Translate();
                    if (Widgets.ButtonText(new Rect(x, bar.y + 1f, 100f, 20f), linkBtn))
                    {
                        MilkCum.Milk.Fluids.CatheterLinkUtility.SetAutoLinkPaused(producer, !paused);
                        InvalidateSnapshot();
                    }
                    TooltipHandler.TipRegion(new Rect(x, bar.y + 1f, 100f, 20f), "MilkCum.CatheterLinkToggleTip".Translate());
                    x += 104f;
                }
            }
            else if (!urethraOpen)
            {
                // 无导尿管时仍可在各接口挂无菌袋（纳米衣/泵）
                bool bagLocked = nano != null && nano.UrethraLocked;
                x = DrawBagHangButtons(bar, x, bagLocked, AccessGatePart.Urethra);
            }
        }

        // 右侧：本部位同化远程状态（非全身）
        AccessGatePart assimPart = focus switch
        {
            FluidAccessPartFocus.Breasts => AccessGatePart.Breasts,
            FluidAccessPartFocus.Genitals => AccessGatePart.Genitals,
            FluidAccessPartFocus.Anus => AccessGatePart.Anus,
            FluidAccessPartFocus.Bladder => AccessGatePart.Urethra,
            _ => AccessGatePart.None,
        };
        float partProg = FluidInfusionUtility.GetPartAssimilation(producer, assimPart);
        bool partFull = partProg >= 0.999f;
        string remote = partFull
            ? "MilkCum.FluidAccessRemoteReady".Translate()
            : "MilkCum.FluidAccessRemoteNeed".Translate(Mathf.RoundToInt(partProg * 100f));
        Text.Anchor = TextAnchor.MiddleRight;
        Widgets.Label(new Rect(bar.x, bar.y, bar.width - 4f, bar.height), remote);
        Text.Anchor = TextAnchor.UpperLeft;
        Text.Font = GameFont.Small;
        return y + 26f;
    }


    /// <summary>无菌袋：挂袋/取下；仅已挂袋时显示高挂/低挂。取下会真正卸袋，不再把挂法设成 None。</summary>
    float DrawBagHangButtons(Rect bar, float x, bool locked, AccessGatePart part)
    {
        bool hung = HasSterileBagHung(out _);
        string bagLab = hung
            ? "MilkCum.FluidAccessBagDetach".Translate()
            : "MilkCum.FluidAccessBagAttach".Translate();
        if (Widgets.ButtonText(new Rect(x, bar.y + 1f, 100f, 20f), bagLab))
        {
            CatheterControlDispatch.TryApplyPartControl(producer, locked, () =>
            {
                if (hung)
                {
                    Thing bag = CatheterUtility.TryDetachBag(producer, byKeyholder: true);
                    if (bag == null)
                    {
                        // 纳米衣挂袋但无导尿管路径时走纳米卸袋
                        Comp_NanoBodysuit n = NanoBodysuitUtility.GetWornComp(producer);
                        if (n?.AttachedSterileBag != null)
                            bag = n.DetachSterileBag();
                    }
                    if (bag != null && producer.Map != null)
                        GenPlace.TryPlaceThing(bag, producer.Position, producer.Map, ThingPlaceMode.Near);
                }
                else if (!TryHangSterileBagFromUi(out string fail))
                    Messages.Message(fail ?? "MilkCum.SterileBagNeedCatheter".Translate(), producer, MessageTypeDefOf.RejectInput, false);
                InvalidateSnapshot();
                NotifyStateChanged(producer);
            }, part);
        }
        x += 104f;
        if (hung)
        {
            if (Widgets.ButtonText(new Rect(x, bar.y + 1f, 56f, 20f), "MilkCum.CatheterHangHigh".Translate()))
            {
                CatheterControlDispatch.TryApplyPartControl(producer, locked, () =>
                {
                    CatheterUtility.TrySetHang(producer, BagHangPosition.HighInfuse, byKeyholder: true);
                    InvalidateSnapshot();
                    NotifyStateChanged(producer);
                }, part);
            }
            x += 60f;
            if (Widgets.ButtonText(new Rect(x, bar.y + 1f, 56f, 20f), "MilkCum.CatheterHangLow".Translate()))
            {
                CatheterControlDispatch.TryApplyPartControl(producer, locked, () =>
                {
                    CatheterUtility.TrySetHang(producer, BagHangPosition.LowDrain, byKeyholder: true);
                    InvalidateSnapshot();
                    NotifyStateChanged(producer);
                }, part);
            }
            x += 60f;
        }
        return x;
    }

    bool HasSterileBagHung(out Thing bag)
    {
        bag = null;
        if (CatheterUtility.TryGetActiveCatheter(producer, out _, out _, out Thing cathBag, out _) && cathBag != null)
        {
            bag = cathBag;
            return true;
        }
        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(producer);
        if (nano?.AttachedSterileBag != null)
        {
            bag = nano.AttachedSterileBag;
            return true;
        }
        return false;
    }

    bool TryHangSterileBagFromUi(out string fail)
    {
        fail = null;
        // 已有袋则提示
        if (CatheterUtility.TryGetActiveCatheter(producer, out _, out _, out Thing existingBag, out _) && existingBag != null)
        {
            fail = "MilkCum.SterileBagAlreadyAttached".Translate();
            return false;
        }
        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(producer);
        if (nano?.AttachedSterileBag != null)
        {
            fail = "MilkCum.SterileBagAlreadyAttached".Translate();
            return false;
        }

        Thing bag = FindSterileBagForHang(producer);
        if (bag == null)
        {
            fail = "MilkCum.SterileBagNoneAvailable".Translate();
            return false;
        }
        return CatheterUtility.TryAttachBag(producer, bag, byKeyholder: true, out fail);
    }

    static Thing FindSterileBagForHang(Pawn pawn)
    {
        if (pawn == null) return null;
        ThingDef bagDef = MilkCumDefOf.MilkCum_SterileBag;
        if (bagDef == null) return null;
        // 背包优先
        if (pawn.inventory?.innerContainer != null)
        {
            for (int i = 0; i < pawn.inventory.innerContainer.Count; i++)
            {
                Thing t = pawn.inventory.innerContainer[i];
                if (t != null && t.def == bagDef) return t;
            }
        }
        // 选中殖民者携带
        if (Find.Selector?.SingleSelectedThing is Pawn sel && sel.inventory?.innerContainer != null)
        {
            for (int i = 0; i < sel.inventory.innerContainer.Count; i++)
            {
                Thing t = sel.inventory.innerContainer[i];
                if (t != null && t.def == bagDef) return t;
            }
        }
        // 身边地图
        Map map = pawn.MapHeld;
        if (map == null) return null;
        Thing best = null;
        float bestDist = 9999f;
        IntVec3 pos = pawn.PositionHeld;
        foreach (Thing t in map.listerThings.ThingsOfDef(bagDef))
        {
            if (t == null || t.Destroyed || !t.Spawned) continue;
            float d = t.Position.DistanceTo(pos);
            if (d < bestDist && d <= 12f)
            {
                bestDist = d;
                best = t;
            }
        }
        return best;
    }


    float DrawStandalonePumpButtons(Rect bar, float x, bool pumpOn, bool forced, bool locked,
        Action<bool> setOn, Action<bool> setForced, AccessGatePart part)
    {
        string pumpLab = pumpOn
            ? "MilkCum.FluidAccessBreastPumpToOff".Translate()
            : "MilkCum.FluidAccessBreastPumpToOn".Translate();
        if (Widgets.ButtonText(new Rect(x, bar.y + 1f, 72f, 20f), pumpLab))
        {
            bool next = !pumpOn;
            CatheterControlDispatch.TryApplyPartControl(producer, locked, () =>
            {
                setOn(next);
                InvalidateSnapshot();
                NotifyStateChanged(producer);
            }, part);
        }
        x += 76f;
        if (pumpOn)
        {
            if (Widgets.ButtonText(new Rect(x, bar.y + 1f, 56f, 20f),
                    forced ? "MilkCum.FluidAccessPumpForced".Translate() : "MilkCum.FluidAccessPumpBasic".Translate(),
                    active: locked))
            {
                bool nextForced = !forced;
                CatheterControlDispatch.TryApplyPartControl(producer, locked, () =>
                {
                    if (nextForced) setOn(true);
                    setForced(nextForced);
                    InvalidateSnapshot();
                    NotifyStateChanged(producer);
                }, part);
            }
            x += 60f;
        }
        return x;
    }

    static void DrawDetailColumn(Rect r, string title, string permanent, string temporary, bool healthLabels)
    {
        Widgets.DrawBoxSolid(r, new Color(0.08f, 0.08f, 0.1f, 0.5f));
        Text.Font = GameFont.Tiny;
        Widgets.Label(new Rect(r.x + 3f, r.y + 2f, r.width - 6f, 16f), title);
        float y = r.y + 18f;
        if (healthLabels)
        {
            // 「▸ 常驻状态 / 临时状态」只属于健康状态栏
            GUI.color = new Color(0.85f, 0.85f, 0.55f);
            Widgets.Label(new Rect(r.x + 3f, y, r.width - 6f, 14f), "MilkCum.FluidAccessHealthPermanent".Translate());
            GUI.color = Color.white;
            y += 14f;
        }
        string perm = permanent.NullOrEmpty() ? "-" : permanent;
        Widgets.Label(new Rect(r.x + 3f, y, r.width - 6f, r.height * 0.45f), perm);
        if (!temporary.NullOrEmpty())
        {
            y = r.y + r.height * 0.55f;
            GUI.color = new Color(0.85f, 0.65f, 0.45f);
            Widgets.Label(new Rect(r.x + 3f, y, r.width - 6f, 14f), "MilkCum.FluidAccessHealthTemp".Translate());
            GUI.color = Color.white;
            y += 14f;
            Widgets.Label(new Rect(r.x + 3f, y, r.width - 6f, r.yMax - y - 2f), temporary);
        }
        Text.Font = GameFont.Small;
    }

    float DrawSelfOpsRow(Rect inRect, float y, bool showMilk)
    {
        // 穿戴焦点不显示乳房自控
        if (focus == FluidAccessPartFocus.Wear)
            return y;
        // 膀胱 / 后庭无自控行
        if (focus is FluidAccessPartFocus.Bladder or FluidAccessPartFocus.Anus)
            return y;
        // 私处焦点：无奶自控（吃精在表里）
        bool milkSelf = showMilk && (focus == FluidAccessPartFocus.All || focus == FluidAccessPartFocus.Breasts);
        if (!milkSelf && focus == FluidAccessPartFocus.Genitals)
            return y;

        if (comp == null) return y;
        comp.EnsureMilkSettings();
        MilkSettings ms = comp.MilkSettings;
        bool showFed = milkSelf && CanShowCanBeFedCheckbox();
        int visible = (milkSelf ? 2 : 0) + (showFed ? 1 : 0);
        if (visible == 0) return y;

        float gap = 4f;
        float cellW = (inRect.width - gap * (visible - 1)) / visible;
        float x = inRect.x;
        Rect row = new(inRect.x, y, inRect.width, SelfBarH);
        if (milkSelf)
        {
            DrawSelfHandCheck(new Rect(x, row.y, cellW, row.height), ms);
            x += cellW + gap;
            DrawSelfMachineCheck(new Rect(x, row.y, cellW, row.height), ms);
            x += cellW + gap;
        }
        if (showFed)
            DrawSelfCanBeFedCheck(new Rect(x, row.y, cellW, row.height));
        return y + SelfBarH + 6f;
    }

    void DrawSelfHandCheck(Rect r, MilkSettings ms)
    {
        bool armBound = RjwBondageHelper.WearingArmbinder(producer);
        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(producer);
        bool partLocked = nano != null && nano.BreastsLocked;
        // 可选性跟胸部位锁（+缚手）；写入仍是 allowSelfHand，不改锁/泵按钮
        bool locked = armBound || partLocked;
        bool hand = locked ? false : ms.allowSelfHand;
        string handLab = "MilkCum.RestrictSelfHand".Translate();
        if (locked && partLocked)
            handLab = "🔒 " + handLab + "MilkCum.RestrictSelfNoKeySuffix".Translate();
        else if (locked)
            handLab = "🔒 " + handLab;
        Widgets.CheckboxLabeled(r, handLab, ref hand, disabled: locked);
        if (!locked && hand != ms.allowSelfHand) ms.allowSelfHand = hand;
        string tip = "MilkCum.RestrictSelfHandTip".Translate();
        if (armBound) tip += "\n" + "MilkCum.RestrictSelfHandArmbinderTip".Translate();
        else if (partLocked) tip += "\n" + "MilkCum.RestrictSelfHandLockedTip".Translate();
        TooltipHandler.TipRegion(r, tip);
    }

    void DrawSelfMachineCheck(Rect r, MilkSettings ms)
    {
        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(producer);
        bool partLocked = nano != null && nano.BreastsLocked;
        bool locked = partLocked;
        bool mach = locked ? false : ms.allowSelfMachine;
        string machLab = "MilkCum.RestrictSelfMachine".Translate();
        if (locked)
            machLab = "🔒 " + machLab + "MilkCum.RestrictSelfNoKeySuffix".Translate();
        Widgets.CheckboxLabeled(r, machLab, ref mach, disabled: locked);
        if (!locked && mach != ms.allowSelfMachine) ms.allowSelfMachine = mach;
        string tip = "MilkCum.RestrictSelfMachineTip".Translate();
        if (locked) tip += "\n" + "MilkCum.RestrictSelfMachineLockedTip".Translate();
        else if (BreastAccess.WearerHasAccessGate(producer))
            tip += "\n" + "MilkCum.RestrictSelfMachineKeyTip".Translate();
        TooltipHandler.TipRegion(r, tip);
    }


    bool CanShowCanBeFedCheckbox()
    {
        if (producer?.CompMilkCumMilkable()?.MilkSettings == null) return false;
        DevelopmentalStage stage = producer.ageTracker?.CurLifeStage?.developmentalStage
            ?? DevelopmentalStage.Adult;
        if (stage != DevelopmentalStage.Adult) return true;
        if (producer.RaceProps.Humanlike)
            return MilkCumSettings.humanlikeBreastfeed?.AllowBreastfeeding == true;
        if (producer.RaceProps.Animal)
            return MilkCumSettings.animalBreastfeed?.AllowBreastfeeding == true;
        if (producer.RaceProps.IsMechanoid)
            return MilkCumSettings.mechanoidBreastfeed?.AllowBreastfeeding == true;
        return false;
    }

    void DrawSelfCanBeFedCheck(Rect r)
    {
        if (!CanShowCanBeFedCheckbox()) return;
        bool val = producer.AllowToBeFed();
        bool mouthSealed = MilkCum.Milk.Buildings.Building_FluidFeedMachine.IsMouthBlockedByApparel(producer);
        Widgets.CheckboxLabeled(r, "MilkCum.FluidAccessSelfCanBeFed".Translate(), ref val, disabled: mouthSealed);
        if (!mouthSealed && val != producer.AllowToBeFed()) producer.SetAllowToBeFed(val);
        // 嘴封轻灰小注
        TooltipHandler.TipRegion(r, "MilkCum.Milk_CanBeFedTip".Translate());
    }
}
