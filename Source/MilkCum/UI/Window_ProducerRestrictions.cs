using System;
using System.Collections.Generic;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Data;
using MilkCum.Milk.Helpers;
using MilkCum.Milk.Permissions;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace MilkCum.UI;

/// <summary>
/// 精简版「体液白名单」窗口（Plan A 瘦身后）：
/// 身体状态、部位操控、生物太极与同胞双生契约已全部迁入 Nice Health Tab / 原版健康页；
/// 本窗仅负责健康页无法替代的「全殖民地挤奶 / 喝奶 / 精液白名单勾选矩阵」。
/// </summary>
public partial class Window_ProducerRestrictions : Window
{
    const float HeaderH = 50f;
    const float ScopeBarH = 24f;
    const float RowH = 30f;
    const float IconH = 28f;
    const float CheckColW = 48f;
    const float RelColW = 72f;
    const float SelfBarH = 28f;
    const float ScrollGutter = 16f;
    const int SnapshotIntervalTicks = 30;
    const int KindCheckedOnly = 4;

    Pawn producer;
    Pawn actor;
    CompMilkCumMilkable comp;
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
    FluidAccessSnapshot snap;
    int snapBuiltTick = -99999;
    bool snapDirty = true;

    public override Vector2 InitialSize => new(
        Mathf.Min(580f, Verse.UI.screenWidth - 40f),
        Mathf.Min(520f, Verse.UI.screenHeight - 40f));

    public Window_ProducerRestrictions(Pawn pawn, Pawn actor = null)
    {
        producer = pawn;
        this.actor = actor ?? (Find.Selector?.SingleSelectedThing as Pawn) ?? pawn;
        comp = pawn?.CompMilkCumMilkable();
        closeOnClickedOutside = true;
        draggable = true;
        doCloseX = true;
        comp?.EnsureAllowedLists();
        RebuildFilterChips();
        if (MilkCumDefOf.MilkCum_Concept_FluidAccess != null)
            LessonAutoActivator.TeachOpportunity(MilkCumDefOf.MilkCum_Concept_FluidAccess, OpportunityType.GoodToKnow);
        focus = FluidAccessPartFocus.All;
    }

    public static void ClearTransientCaches() { }

    /// <summary>打开或复用指定角色的白名单窗口（保留公开签名兼容全部调用方）。</summary>
    public static void OpenFocused(Pawn target, FluidAccessPartFocus targetFocus, Pawn operatorPawn = null)
    {
        if (target == null || target.Destroyed || Find.WindowStack == null) return;
        FluidAccessPartFocus mapped = targetFocus switch
        {
            FluidAccessPartFocus.Breasts => FluidAccessPartFocus.Breasts,
            FluidAccessPartFocus.Genitals or FluidAccessPartFocus.GenitalsSemen or FluidAccessPartFocus.GenitalsVagina => FluidAccessPartFocus.GenitalsSemen,
            _ => FluidAccessPartFocus.All,
        };

        IList<Window> windows = Find.WindowStack.Windows;
        if (windows != null)
        {
            for (int i = 0; i < windows.Count; i++)
            {
                if (windows[i] is Window_ProducerRestrictions w && w.producer == target)
                {
                    w.focus = mapped;
                    if (operatorPawn != null) w.actor = operatorPawn;
                    w.snapDirty = true;
                    w.InvalidateRows();
                    return;
                }
            }
        }
        var created = new Window_ProducerRestrictions(target, operatorPawn)
        {
            focus = mapped,
            snapDirty = true
        };
        Find.WindowStack.Add(created);
    }

    internal static bool IsGenitalsFocus(FluidAccessPartFocus f)
        => f is FluidAccessPartFocus.Genitals or FluidAccessPartFocus.GenitalsSemen or FluidAccessPartFocus.GenitalsVagina;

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
        Window_AnatomyXRay.NotifyStateChanged(pawn);
    }

    void InvalidateRows()
    {
        cachedRows = null;
        cachedRowsKey = null;
        cachedCandidateSet = null;
        chipLabelsDirty = true;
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

    public override void DoWindowContents(Rect inRect)
    {
        if (producer == null || producer.Destroyed)
        {
            Close();
            return;
        }
        FluidAccessSnapshot s = Snap();

        DrawHeaderBar(new Rect(inRect.x, inRect.y, inRect.width, HeaderH), s);

        float y = inRect.y + HeaderH + 6f;
        bool showMilk = PawnColumnWorker_ProducerRestrictions.TryGetProducerFlags(producer, out bool m, out bool hasCum) && m;
        if (showMilk && hasCum)
        {
            DrawScopeBar(new Rect(inRect.x, y, inRect.width, ScopeBarH));
            y += ScopeBarH + 6f;
        }

        Rect tableRect = new(inRect.x, y, inRect.width, Mathf.Max(80f, inRect.yMax - y));
        DrawWhitelistWorkspace(tableRect, s);
    }

    void DrawHeaderBar(Rect r, FluidAccessSnapshot s)
    {
        UiFlowLayout.DrawBox(r, UiFlowLayout.ColPanelBg, UiFlowLayout.ColCardBorder);

        Rect portrait = new(r.x + 6f, r.y + 5f, 40f, 40f);
        Widgets.ThingIcon(portrait, producer);

        float rx = r.xMax - 8f;
        GameFont oldFont = Text.Font;
        Text.Font = GameFont.Tiny;

        string opBtnLab = "MilkCum.UiSwitchOperator".Translate();
        float sw = Mathf.Max(78f, Text.CalcSize(opBtnLab).x + 14f);
        rx -= sw;
        if (UiFlowLayout.DrawButton(new Rect(rx, r.y + 13f, sw, 24f), opBtnLab, UiBtnTone.Purple,
                tooltip: "MilkCum.UiSwitchOperatorTip".Translate()))
        {
            OpenOperatorSwitcherMenu();
        }
        rx -= 6f;

        string xrayBtnLab = "MilkCum.UiOpenXRayBtn".Translate();
        float xw = Mathf.Max(46f, Text.CalcSize(xrayBtnLab).x + 14f);
        rx -= xw;
        if (UiFlowLayout.DrawButton(new Rect(rx, r.y + 13f, xw, 24f), xrayBtnLab, UiBtnTone.Active,
                tooltip: "MilkCum.UiOpenXRayTip".Translate()))
        {
            Window_AnatomyXRay.Open(producer,
                focus == FluidAccessPartFocus.Breasts ? AnatomyXRayTab.Mammary : AnatomyXRayTab.Pelvic,
                actor);
        }
        rx -= 6f;

        if (s.MutualPartner != null && !s.MutualPartner.Dead)
        {
            string pBtnLab = "⇄ " + s.MutualPartner.LabelShort;
            float pw = Mathf.Max(66f, Text.CalcSize(pBtnLab).x + 14f);
            rx -= pw;
            if (UiFlowLayout.DrawButton(new Rect(rx, r.y + 13f, pw, 24f), pBtnLab, UiBtnTone.Purple))
                SwitchToMutualPartner(s.MutualPartner);
            rx -= 6f;
        }
        Text.Font = oldFont;

        float leftX = portrait.xMax + 8f;
        float leftW = Mathf.Max(100f, rx - leftX);
        Text.Font = GameFont.Medium;
        Text.Anchor = TextAnchor.MiddleLeft;
        Widgets.Label(new Rect(leftX, r.y + 3f, leftW, 24f), producer.LabelCap);
        Text.Font = GameFont.Tiny;
        Text.Anchor = TextAnchor.UpperLeft;

        var flow = UiFlowLayout.FlowCursor.Init(new Rect(leftX, r.y + 27f, leftW, 18f), itemH: 17f, gapX: 5f, gapY: 2f);
        if (!s.ProducerLabel.NullOrEmpty())
            flow.Pill("MilkCum.FluidAccessProducer".Translate(s.ProducerLabel), UiFlowLayout.DetailGold);
        if (!s.KeyholderLabel.NullOrEmpty())
            flow.Pill("MilkCum.FluidAccessKeyholder".Translate(s.KeyholderLabel), UiFlowLayout.DetailBlue);
        if (!s.MutualPartnerLabel.NullOrEmpty())
            flow.Pill("⇄ " + s.MutualPartnerLabel, UiFlowLayout.DetailPurple);
        Text.Font = GameFont.Small;
    }

    void DrawScopeBar(Rect r)
    {
        float gap = 6f;
        float bw = (r.width - gap * 2f) / 3f;
        DrawScopeBtn(new Rect(r.x, r.y, bw, r.height), "MilkCum.WhitelistScopeAll".Translate(), FluidAccessPartFocus.All);
        DrawScopeBtn(new Rect(r.x + bw + gap, r.y, bw, r.height), "MilkCum.WhitelistScopeMilk".Translate(), FluidAccessPartFocus.Breasts);
        DrawScopeBtn(new Rect(r.x + (bw + gap) * 2f, r.y, bw, r.height), "MilkCum.WhitelistScopeCum".Translate(), FluidAccessPartFocus.GenitalsSemen);
    }

    void DrawScopeBtn(Rect r, string label, FluidAccessPartFocus target)
    {
        if (UiFlowLayout.DrawButton(r, label, focus == target ? UiBtnTone.Active : UiBtnTone.Base))
        {
            focus = target;
            InvalidateRows();
            SoundDefOf.Click.PlayOneShotOnCamera();
        }
    }

    void SwitchToMutualPartner(Pawn partner)
    {
        if (partner == null || partner.Dead || partner.Destroyed) return;
        actor = producer;
        producer = partner;
        comp = producer.CompMilkCumMilkable();
        comp?.EnsureAllowedLists();
        scrollPos = Vector2.zero;
        RebuildFilterChips();
        snapDirty = true;
        InvalidateRows();
        SoundDefOf.Click.PlayOneShotOnCamera();
    }

    void OpenOperatorSwitcherMenu()
    {
        var list = new List<FloatMenuOption>();
        Map map = producer?.MapHeld ?? Find.CurrentMap;
        var candidates = new List<Pawn>();
        if (producer != null) candidates.Add(producer);
        if (map?.mapPawns?.FreeColonists != null)
        {
            foreach (Pawn p in map.mapPawns.FreeColonists)
            {
                if (p != null && !p.Dead && p != producer && !candidates.Contains(p))
                    candidates.Add(p);
            }
        }
        candidates.Sort((a, b) =>
        {
            bool ka = BodyPortResolver.IsAuthorizedKeyholder(a, producer, UnifiedBodyPort.All);
            bool kb = BodyPortResolver.IsAuthorizedKeyholder(b, producer, UnifiedBodyPort.All);
            if (ka != kb) return ka ? -1 : 1;
            return string.Compare(a.LabelShort, b.LabelShort, StringComparison.Ordinal);
        });
        for (int i = 0; i < candidates.Count; i++)
        {
            Pawn cand = candidates[i];
            bool hasKey = BodyPortResolver.IsAuthorizedKeyholder(cand, producer, UnifiedBodyPort.All);
            string lab = (hasKey ? "🔑 " : "") + cand.LabelShort + (cand == producer ? " (" + "MilkCum.UiSelfTag".Translate() + ")" : "");
            if (cand == actor) lab = "✓ " + lab;
            list.Add(new FloatMenuOption(lab, () =>
            {
                actor = cand;
                snapDirty = true;
                SoundDefOf.Click.PlayOneShotOnCamera();
            }));
        }
        if (list.Count > 0)
            Find.WindowStack.Add(new FloatMenu(list));
    }

    void DrawWhitelistWorkspace(Rect inRect, FluidAccessSnapshot s)
    {
        UiFlowLayout.DrawBox(inRect, UiFlowLayout.ColPanelBg, UiFlowLayout.ColCardBorder);
        Rect inner = inRect.ContractedBy(8f);
        float y = inner.y;

        bool showMilk = PawnColumnWorker_ProducerRestrictions.TryGetProducerFlags(producer, out bool m, out bool hasCum) && m;
        ConsumeLabelMode mode = focus switch
        {
            FluidAccessPartFocus.Breasts => ConsumeLabelMode.Milk,
            FluidAccessPartFocus.Genitals or FluidAccessPartFocus.GenitalsSemen or FluidAccessPartFocus.GenitalsVagina => ConsumeLabelMode.Cum,
            _ => showMilk && hasCum ? ConsumeLabelMode.Both : (hasCum ? ConsumeLabelMode.Cum : ConsumeLabelMode.Milk),
        };
        bool bothOverview = focus == FluidAccessPartFocus.All && showMilk && hasCum;
        bool milkCols = showMilk && (focus == FluidAccessPartFocus.All || focus == FluidAccessPartFocus.Breasts);
        bool milkConsume = mode == ConsumeLabelMode.Milk && (focus == FluidAccessPartFocus.All || focus == FluidAccessPartFocus.Breasts);
        bool cumConsume = mode == ConsumeLabelMode.Cum && (focus == FluidAccessPartFocus.All || IsGenitalsFocus(focus));

        y = DrawSelfOpsRow(inner, y, showMilk);
        SyncFilterChipLabels(showMilk);

        float searchW = Mathf.Min(190f, inner.width * 0.42f);
        Rect searchRect = new(inner.xMax - searchW, y, searchW, QuickSearchWidget.WidgetHeight);
        float chipW = inner.width - searchW - 8f;
        float chipH = SettingsUi.ChipsHeight(filterChipLabels, chipW);
        int prevChip = filterChipIndex;
        SettingsUi.DrawChips(new Rect(inner.x, y, chipW, chipH), filterChipLabels, ref filterChipIndex);
        searchWidget.OnGUI(searchRect);
        if (filterChipIndex != prevChip) InvalidateRows();
        y += Mathf.Max(chipH, QuickSearchWidget.WidgetHeight) + 6f;

        if (comp == null) return;
        int checkCols = 0;
        if (milkCols) checkCols += 3;
        if (milkConsume && !cumConsume) checkCols += 1;
        if (cumConsume) checkCols += 1;
        if (bothOverview) checkCols = 4;
        if (checkCols <= 0) checkCols = 1;

        float checksW = checkCols * CheckColW;
        float rightFixed = RelColW + checksW;
        float contentW = inner.width - ScrollGutter;
        Rect head = new(inner.x, y, contentW, 22f);
        float nameW = head.width - rightFixed - IconH - 8f;
        Widgets.Label(new Rect(head.x + IconH + 4f, head.y, nameW, 22f), "Name".Translate());
        Rect relHead = new(head.xMax - rightFixed, head.y, RelColW, 22f);
        Widgets.Label(relHead, "MilkCum.RestrictColRelation".Translate());
        TooltipHandler.TipRegion(relHead, "MilkCum.RestrictColRelationTip".Translate());
        float cx = head.xMax - checksW;
        Text.Anchor = TextAnchor.MiddleCenter;
        Breastfeed bfHead = PolicyFor(producer, out bool overseerBfHead);
        if (milkCols || bothOverview)
        {
            bool ReachAllows(Pawn p) => AccessPolicy.CanUsePort(p, producer, UnifiedBodyPort.Breasts, out _);
            DrawHeaderCheck(ref cx, head.y, "MilkCum.RestrictColSuckle".Translate(), "MilkCum.WhoCanSuckleFromMe".Translate(),
                comp.allowedSucklers, p => ReachAllows(p) && (IsSucklerCandidate(p, bfHead, overseerBfHead) || (comp.allowedSucklers?.Contains(p) ?? false)));
            DrawHeaderCheck(ref cx, head.y, "MilkCum.RestrictColHand".Translate(), "MilkCum.RestrictColHandTip".Translate(),
                comp.allowedHandMilkers, p => ReachAllows(p) && (IsMilkerCandidate(p) || (comp.allowedHandMilkers?.Contains(p) ?? false) || (comp.allowedMachineMilkers?.Contains(p) ?? false)));
            DrawHeaderCheck(ref cx, head.y, "MilkCum.RestrictColMachine".Translate(), "MilkCum.RestrictColMachineTip".Translate(),
                comp.allowedMachineMilkers, p => ReachAllows(p) && (IsMilkerCandidate(p) || (comp.allowedHandMilkers?.Contains(p) ?? false) || (comp.allowedMachineMilkers?.Contains(p) ?? false)));
        }
        if ((focus == FluidAccessPartFocus.GenitalsSemen || focus == FluidAccessPartFocus.Genitals) && s.HasCumProducer)
        {
            DrawHeaderCheck(ref cx, head.y, "MilkCum.RestrictColConsumeCum".Translate(), "MilkCum.WhoCanUseMyCumProducts".Translate(),
                comp.allowedCumConsumers, p => IsConsumerCandidate(p) || (comp.allowedCumConsumers?.Contains(p) ?? false));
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
            DrawHeaderCheck(ref cx, head.y, consumeLabel, consumeTip, consumeList, p => IsConsumerCandidate(p) || (consumeList?.Contains(p) ?? false));
        }
        Text.Anchor = TextAnchor.UpperLeft;
        y += 40f;

        List<Pawn> rows = GetRowsCached();
        float viewH = inner.yMax - y;
        float viewW = inner.width - ScrollGutter;
        Rect outRect = new(inner.x, y, inner.width, viewH);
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
            if (i % 2 == 0) Widgets.DrawHighlight(row);
            if (Mouse.IsOver(row)) Widgets.DrawHighlight(row);

            Widgets.ThingIcon(new Rect(row.x, row.y + 1f, IconH, IconH), p);
            string role = RoleTag(p, producer);
            string name = role.NullOrEmpty() ? p.LabelCap : (p.LabelCap + " (" + role + ")");
            Widgets.Label(new Rect(row.x + IconH + 4f, row.y, nameW, RowH), name);
            Widgets.Label(new Rect(row.xMax - rightFixed, row.y, RelColW, RowH), RelationLabel(producer, p));

            float boxX = row.xMax - checksW + (CheckColW - 24f) / 2f;
            bool sealPresent = BodyPortResolver.HasBreastAccessGate(producer);
            bool breastLock = AccessGate.HasPartWhitelistLock(producer, UnifiedBodyPort.Breasts);
            bool genitalLock = AccessGate.HasPartWhitelistLock(producer, UnifiedBodyPort.Genitals);
            bool isProducerRow = p == producer;
            bool breastKey = AccessGate.IsKeyholderForPart(p, producer, UnifiedBodyPort.Breasts);
            bool genitalKey = AccessGate.IsKeyholderForPart(p, producer, UnifiedBodyPort.Genitals);
            bool forceLockOn = breastLock && (breastKey || isProducerRow);
            bool forceClosed = breastLock && !forceLockOn;
            bool cumForceOn = genitalLock && (genitalKey || isProducerRow);
            bool cumForceClosed = genitalLock && !cumForceOn;
            if (milkCols || bothOverview)
            {
                bool canReach = AccessGate.CanReachBreasts(p, producer, out _);
                bool noKey = sealPresent && !breastKey && !canReach && !forceLockOn && !forceClosed;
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
            if ((focus == FluidAccessPartFocus.GenitalsSemen || focus == FluidAccessPartFocus.Genitals) && s.HasCumProducer)
            {
                DrawCheckColumn(new Rect(boxX, row.y + 3f, 24f, 24f), comp.allowedCumConsumers, p,
                    IsConsumerCandidate(p) || (comp.allowedCumConsumers?.Contains(p) ?? false),
                    lockOverride: cumForceOn || cumForceClosed, forceOn: cumForceOn, forceClosed: cumForceClosed);
            }
            else if (milkConsume || bothOverview || (focus == FluidAccessPartFocus.All && !showMilk && hasCum))
            {
                List<Pawn> list = mode == ConsumeLabelMode.Cum ? comp.allowedCumConsumers : comp.allowedConsumers;
                bool lockOn = mode == ConsumeLabelMode.Cum ? cumForceOn : forceLockOn;
                bool lockClosed = mode == ConsumeLabelMode.Cum ? cumForceClosed : forceClosed;
                DrawCheckColumn(new Rect(boxX, row.y + 3f, 24f, 24f), list, p,
                    IsConsumerCandidate(p) || (list?.Contains(p) ?? false),
                    lockOverride: lockOn || lockClosed, forceOn: lockOn, forceClosed: lockClosed);
            }
            ry += RowH;
        }
        Widgets.EndScrollView();
    }
}
