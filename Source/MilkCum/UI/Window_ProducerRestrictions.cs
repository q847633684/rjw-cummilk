using System;
using System.Collections.Generic;
using System.Linq;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Data;
using MilkCum.Milk.Fluids;
using MilkCum.Milk.Helpers;
using MilkCum.Milk.Permissions;
using MilkCum.RJW;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace MilkCum.UI;

/// <summary>
/// 体液权限与部位控制台（全新模块化骨架）：
/// 左竖向部位导航栏 + 右两页签工作区（控制与状态 / 意愿与白名单）。
/// 所有滚动条与折叠状态均为实例字段，彻底杜绝切换小人/部位串台。
/// </summary>
public partial class Window_ProducerRestrictions : Window
{
    enum WindowMainTab : byte
    {
        Control = 0,
        Whitelist = 1,
    }

    const float HeaderH = 54f;
    const float NavRailW = 198f;
    const float TabStripH = 26f;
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
    readonly List<Apparel> wearNanoScratch = new();

    // 实例级状态（不再使用 global static，避免多角色/部位互相串台）
    Vector2 scrollPos;
    Vector2 navScroll;
    Vector2 leftDetailScroll;
    Vector2 rightDetailScroll;
    Vector2 wearScroll;
    bool anatomyDrawerExpanded;
    float wearContentHeight = 440f;

    int filterChipIndex;
    List<Pawn> cachedRows;
    string cachedRowsKey;
    HashSet<Pawn> cachedCandidateSet;
    bool chipLabelsDirty = true;

    WindowMainTab activeTab = WindowMainTab.Control;
    FluidAccessPartFocus focus = FluidAccessPartFocus.Wear;
    int wearFocusThingId = -1;
    FluidAccessSnapshot snap;
    int snapBuiltTick = -99999;
    bool snapDirty = true;

    public override Vector2 InitialSize => new(
        Mathf.Min(920f, Verse.UI.screenWidth - 40f),
        Mathf.Min(680f, Verse.UI.screenHeight - 40f));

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
        // 默认落在信息最丰富的卡片
        focus = pawn != null && pawn.IsLactating() ? FluidAccessPartFocus.Breasts : FluidAccessPartFocus.Wear;
    }

    public static void ClearTransientCaches() { }

    /// <summary>打开或复用指定角色的乳井控制台并直接聚焦到目标部位页签。</summary>
    public static void OpenFocused(Pawn target, FluidAccessPartFocus targetFocus, Pawn operatorPawn = null)
    {
        if (target == null || target.Destroyed || Find.WindowStack == null) return;
        IList<Window> windows = Find.WindowStack.Windows;
        if (windows != null)
        {
            for (int i = 0; i < windows.Count; i++)
            {
                if (windows[i] is Window_ProducerRestrictions w && w.producer == target)
                {
                    w.focus = targetFocus;
                    w.activeTab = WindowMainTab.Control;
                    if (operatorPawn != null) w.actor = operatorPawn;
                    w.snapDirty = true;
                    return;
                }
            }
        }
        var created = new Window_ProducerRestrictions(target, operatorPawn)
        {
            focus = targetFocus,
            activeTab = WindowMainTab.Control,
            snapDirty = true
        };
        Find.WindowStack.Add(created);
    }

    void InvalidateRows()
    {
        cachedRows = null;
        cachedRowsKey = null;
        cachedCandidateSet = null;
        chipLabelsDirty = true;
    }

    void InvalidateSnapshot() => snapDirty = true;

    internal static bool IsGenitalsFocus(FluidAccessPartFocus f)
        => f is FluidAccessPartFocus.Genitals or FluidAccessPartFocus.GenitalsSemen or FluidAccessPartFocus.GenitalsVagina;

    Comp_NanoBodysuit WearFocusNano(FluidAccessSnapshot s)
    {
        if (wearFocusThingId >= 0)
        {
            var worn = producer?.apparel?.WornApparel;
            if (worn != null)
            {
                for (int i = 0; i < worn.Count; i++)
                {
                    Apparel a = worn[i];
                    if (a != null && a.thingIDNumber == wearFocusThingId)
                        return a.TryGetComp<Comp_NanoBodysuit>();
                }
            }
        }
        return s?.Nano;
    }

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

        // 1. 顶部身份栏 + 快捷切换操作者 + 一键全开/安全关口
        DrawHeaderBar(new Rect(inRect.x, inRect.y, inRect.width, HeaderH), s);

        float bodyY = inRect.y + HeaderH + 6f;
        float bodyH = inRect.height - HeaderH - 6f;

        // 2. 左侧竖向部位导航栏
        Rect navRect = new(inRect.x, bodyY, NavRailW, bodyH);
        DrawNavRail(navRect, s);

        // 3. 右侧两页签工作区
        float mainX = navRect.xMax + 8f;
        float mainW = inRect.xMax - mainX;
        Rect tabRect = new(mainX, bodyY, mainW, TabStripH);
        DrawMainTabs(tabRect);

        Rect contentRect = new(mainX, tabRect.yMax + 6f, mainW, bodyH - TabStripH - 6f);
        if (activeTab == WindowMainTab.Control)
            DrawControlWorkspace(contentRect, s);
        else
            DrawWhitelistWorkspace(contentRect, s);
    }

    void DrawHeaderBar(Rect r, FluidAccessSnapshot s)
    {
        UiFlowLayout.DrawBox(r, UiFlowLayout.ColPanelBg, UiFlowLayout.ColCardBorder);

        // 头像
        Rect portrait = new(r.x + 6f, r.y + 5f, 44f, 44f);
        Widgets.ThingIcon(portrait, producer);

        // 右侧按钮区：切换操作者 + 一键全开/安全关口
        float rx = r.xMax - 8f;
        Comp_NanoBodysuit suitNano = WearFocusNano(s) ?? s.Nano;
        if (suitNano != null && suitNano.BodyForm != NanoBodyForm.None)
        {
            string closeAllLab = "MilkCum.UiQuickCloseAll".Translate();
            string openAllLab = "MilkCum.UiQuickOpenAll".Translate();
            GameFont oldF = Text.Font;
            Text.Font = GameFont.Tiny;
            float cw = Mathf.Max(66f, Text.CalcSize(closeAllLab).x + 16f);
            float ow = Mathf.Max(66f, Text.CalcSize(openAllLab).x + 16f);
            Text.Font = oldF;

            rx -= cw;
            if (UiFlowLayout.DrawButton(new Rect(rx, r.y + 15f, cw, 24f), closeAllLab, UiBtnTone.Base,
                    tooltip: "MilkCum.UiQuickCloseAllTip".Translate()))
            {
                ExecuteQuickAllOpenings(suitNano, open: false);
            }
            rx -= ow + 5f;
            if (UiFlowLayout.DrawButton(new Rect(rx, r.y + 15f, ow, 24f), openAllLab, UiBtnTone.Active,
                    tooltip: "MilkCum.UiQuickOpenAllTip".Translate()))
            {
                ExecuteQuickAllOpenings(suitNano, open: true);
            }
            rx -= 6f;
        }

        string opBtnLab = "MilkCum.UiSwitchOperator".Translate();
        GameFont oldFont = Text.Font;
        Text.Font = GameFont.Tiny;
        float sw = Mathf.Max(82f, Text.CalcSize(opBtnLab).x + 16f);
        Text.Font = oldFont;
        rx -= sw;
        if (UiFlowLayout.DrawButton(new Rect(rx, r.y + 15f, sw, 24f), opBtnLab, UiBtnTone.Purple,
                tooltip: "MilkCum.UiSwitchOperatorTip".Translate()))
        {
            OpenOperatorSwitcherMenu();
        }
        rx -= 6f;

        string xrayBtnLab = "MilkCum.UiOpenXRayBtn".Translate();
        GameFont xf = Text.Font;
        Text.Font = GameFont.Tiny;
        float xw = Mathf.Max(46f, Text.CalcSize(xrayBtnLab).x + 14f);
        Text.Font = xf;
        rx -= xw;
        if (UiFlowLayout.DrawButton(new Rect(rx, r.y + 15f, xw, 24f), xrayBtnLab, UiBtnTone.Active,
                tooltip: "MilkCum.UiOpenXRayTip".Translate()))
        {
            AnatomyXRayTab tab = focus == FluidAccessPartFocus.Breasts
                ? AnatomyXRayTab.Mammary
                : AnatomyXRayTab.Pelvic;
            Window_AnatomyXRay.Open(producer, tab, actor);
        }
        rx -= 6f;

        if (s.MutualPartner != null && !s.MutualPartner.Dead)
        {
            string pBtnLab = "⇄ " + s.MutualPartner.LabelShort;
            GameFont pf = Text.Font;
            Text.Font = GameFont.Tiny;
            float pw = Mathf.Max(70f, Text.CalcSize(pBtnLab).x + 16f);
            Text.Font = pf;
            rx -= pw;
            if (UiFlowLayout.DrawButton(new Rect(rx, r.y + 15f, pw, 24f), pBtnLab, UiBtnTone.Purple,
                    tooltip: "MilkCum.UiSwitchPartnerTip".Translate(s.MutualPartner.LabelShort, producer.LabelShort)))
            {
                SwitchToMutualPartner(s.MutualPartner);
            }
        }
        rx -= 8f;

        // 左侧标题 + 徽章行
        float leftX = portrait.xMax + 8f;
        float leftW = Mathf.Max(120f, rx - leftX);
        Text.Font = GameFont.Medium;
        Text.Anchor = TextAnchor.MiddleLeft;
        Widgets.Label(new Rect(leftX, r.y + 4f, leftW, 24f), producer.LabelCap);
        Text.Font = GameFont.Tiny;
        Text.Anchor = TextAnchor.UpperLeft;

        var flow = UiFlowLayout.FlowCursor.Init(new Rect(leftX, r.y + 30f, leftW, 20f), itemH: 18f, gapX: 5f, gapY: 2f);
        if (!s.ProducerLabel.NullOrEmpty())
            flow.Pill("MilkCum.FluidAccessProducer".Translate(s.ProducerLabel), UiFlowLayout.DetailGold);
        if (!s.KeyholderLabel.NullOrEmpty())
            flow.Pill("MilkCum.FluidAccessKeyholder".Translate(s.KeyholderLabel), UiFlowLayout.DetailBlue);
        if (!s.MutualPartnerLabel.NullOrEmpty())
            flow.Pill("⇄ " + s.MutualPartnerLabel, UiFlowLayout.DetailPurple);
        if (s.HasCatalystBuff)
            flow.Pill("⚡ +15% " + s.CatalystRemainingHours.ToString("0.0") + "h", UiFlowLayout.DetailGold,
                tooltip: "MilkCum.UiCatalystTip".Translate());
        if (MilkCum.Milk.Cultivation.BioTaijiResonanceSystem.IsEnabled && s.BioContract != DualContractKind.None)
        {
            Color zCol = s.BioZone switch
            {
                YinYangZone.Equilibrium => UiFlowLayout.DetailGold,
                YinYangZone.YangOverload => UiFlowLayout.DetailOrange,
                YinYangZone.YinStasis => UiFlowLayout.DetailBlue,
                _ => UiFlowLayout.DetailPurple,
            };
            string yySign = s.BioYinYang >= 0f ? "+" : "";
            string yyTxt = "☯ " + MilkCum.Milk.Cultivation.BioTaijiResonanceSystem.ZoneLabel(s.BioZone) + " " + yySign + Mathf.RoundToInt(s.BioYinYang);
            flow.Pill(yyTxt, zCol);
        }
        if (!s.SiblingCatchupLabel.NullOrEmpty())
            flow.Pill(s.SiblingCatchupLabel, UiFlowLayout.DetailPurple);
        if (actor != null)
        {
            string opText = actor == producer
                ? "MilkCum.FluidAccessOpSelf".Translate()
                : "MilkCum.FluidAccessOpActor".Translate(actor.LabelShort);
            flow.Label(opText, UiFlowLayout.DetailKey);
        }
        Text.Font = GameFont.Small;
    }

    void SwitchToMutualPartner(Pawn partner)
    {
        if (partner == null || partner.Dead || partner.Destroyed) return;
        actor = producer;
        producer = partner;
        comp = producer.CompMilkCumMilkable();
        comp?.EnsureAllowedLists();
        wearFocusThingId = -1;
        scrollPos = Vector2.zero;
        leftDetailScroll = Vector2.zero;
        rightDetailScroll = Vector2.zero;
        wearScroll = Vector2.zero;
        RebuildFilterChips();
        InvalidateSnapshot();
        InvalidateRows();
        SoundDefOf.Click.PlayOneShotOnCamera();
    }

    void ExecuteQuickAllOpenings(Comp_NanoBodysuit nano, bool open)
    {
        if (nano == null) return;
        bool anyLocked = nano.BreastsLocked || nano.GenitalsLocked || nano.AnusLocked || nano.UrethraLocked;
        AccessExecutor.TryDispatchPartControl(actor, producer, anyLocked, () =>
        {
            bool? b = nano.HasOpeningCapability(NanoOpeningFlags.Breasts) ? open : null;
            bool? g = nano.HasOpeningCapability(NanoOpeningFlags.Genitals) ? open : null;
            bool? a = nano.HasOpeningCapability(NanoOpeningFlags.Anus) ? open : null;
            bool? u = nano.HasOpeningCapability(NanoOpeningFlags.Urethra) ? open : null;
            nano.SetOpening(breasts: b, genitals: g, anus: a, urethra: u, byKeyholder: true, actor: actor);
            if (nano.HasOpeningCapability(NanoOpeningFlags.Head))
                nano.SetOpenMouth(open, byKeyholder: true);
            InvalidateSnapshot();
            NotifyStateChanged(producer);
        }, UnifiedBodyPort.All);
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
        // 把持钥人排在最前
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
                InvalidateSnapshot();
                SoundDefOf.Click.PlayOneShotOnCamera();
            }));
        }
        if (list.Count > 0)
            Find.WindowStack.Add(new FloatMenu(list));
    }

    void DrawMainTabs(Rect r)
    {
        float tabW = Mathf.Min(190f, (r.width - 6f) * 0.5f);
        if (UiFlowLayout.DrawButton(new Rect(r.x, r.y, tabW, r.height),
                "MilkCum.UiTabControl".Translate(),
                activeTab == WindowMainTab.Control ? UiBtnTone.Active : UiBtnTone.Base))
        {
            activeTab = WindowMainTab.Control;
            SoundDefOf.Click.PlayOneShotOnCamera();
        }
        if (UiFlowLayout.DrawButton(new Rect(r.x + tabW + 6f, r.y, tabW, r.height),
                "MilkCum.UiTabWhitelist".Translate(),
                activeTab == WindowMainTab.Whitelist ? UiBtnTone.Active : UiBtnTone.Base))
        {
            activeTab = WindowMainTab.Whitelist;
            InvalidateRows();
            SoundDefOf.Click.PlayOneShotOnCamera();
        }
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

        Text.Font = GameFont.Tiny;
        string scopeName = focus switch
        {
            FluidAccessPartFocus.Breasts => "MilkCum.FluidAccessScopeBreasts".Translate(),
            FluidAccessPartFocus.Genitals => "MilkCum.FluidAccessScopeGenitals".Translate(),
            FluidAccessPartFocus.GenitalsSemen => "MilkCum.FluidAccessScopeGenitalsSemen".Translate(),
            FluidAccessPartFocus.GenitalsVagina => "MilkCum.FluidAccessScopeGenitalsVagina".Translate(),
            FluidAccessPartFocus.Bladder => "MilkCum.FluidAccessScopeBladder".Translate(),
            FluidAccessPartFocus.Anus => "MilkCum.FluidAccessScopeAnus".Translate(),
            FluidAccessPartFocus.Wear => "MilkCum.FluidAccessScopeWear".Translate(),
            _ => "MilkCum.FluidAccessScopeAll".Translate(),
        };
        Widgets.Label(new Rect(inner.x, y, inner.width, 16f), "MilkCum.FluidAccessFilterScope".Translate(scopeName));
        y += 18f;
        Text.Font = GameFont.Small;

        float searchW = Mathf.Min(200f, inner.width * 0.42f);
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
            bool breastLock = AccessGate.HasPartWhitelistLock(producer, MilkCum.Milk.Data.UnifiedBodyPort.Breasts);
            bool genitalLock = AccessGate.HasPartWhitelistLock(producer, MilkCum.Milk.Data.UnifiedBodyPort.Genitals);
            bool isProducerRow = p == producer;
            bool breastKey = AccessGate.IsKeyholderForPart(p, producer, MilkCum.Milk.Data.UnifiedBodyPort.Breasts);
            bool genitalKey = AccessGate.IsKeyholderForPart(p, producer, MilkCum.Milk.Data.UnifiedBodyPort.Genitals);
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
                List<Pawn> consumeList = mode == ConsumeLabelMode.Cum ? comp.allowedCumConsumers : comp.allowedConsumers;
                bool cumOnly = mode == ConsumeLabelMode.Cum;
                bool cForceOn = cumOnly ? cumForceOn : forceLockOn;
                bool cForceClosed = cumOnly ? cumForceClosed : forceClosed;
                DrawCheckColumn(new Rect(boxX, row.y + 3f, 24f, 24f), consumeList, p,
                    IsConsumerCandidate(p) || (consumeList?.Contains(p) ?? false),
                    lockOverride: cForceOn || cForceClosed, forceOn: cForceOn, forceClosed: cForceClosed);
            }
            ry += RowH;
        }
        Widgets.EndScrollView();
    }
}
