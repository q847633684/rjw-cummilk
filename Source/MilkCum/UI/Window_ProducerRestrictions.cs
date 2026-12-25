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
public partial class Window_ProducerRestrictions : Window
{
    const float RowH = 30f;
    const float IconH = 28f;
    const float CheckColW = 48f;
    const float RelColW = 72f;
    const float HeaderH = 22f;
    const float HintH = 36f;
    const float SelfBarH = 28f;
    const float CardH = 78f;
    const float WearStripH = 28f;
    const float DetailCollapsedH = 22f;
    const float DetailExpandedH = 160f;
    /// <summary>穿戴面板：形态/外观 + 总锁/头套锁/无菌袋控制（动态算高）。</summary>
    const float WearDetailExpandedH = 236f;
    int bagCardHighlightUntilTick;
    const float ScrollGutter = 16f;
    const int SnapshotIntervalTicks = 30;
    const int KindCheckedOnly = 4;

    readonly Pawn producer;
    readonly Pawn actor;
    readonly CompMilkCumMilkable comp;
    readonly QuickSearchWidget searchWidget = new();
    readonly List<string> filterChipLabels = new();
    readonly List<int> filterChipKinds = new();
    readonly List<Apparel> wearNanoScratch = new();

    Vector2 scrollPos;
    int filterChipIndex;
    List<Pawn> cachedRows;
    string cachedRowsKey;
    HashSet<Pawn> cachedCandidateSet;
    bool chipLabelsDirty = true;

    FluidAccessPartFocus focus = FluidAccessPartFocus.All;
    int wearFocusThingId = -1;
    bool detailExpanded;
    FluidAccessSnapshot snap;
    int snapBuiltTick = -99999;
    bool snapDirty = true;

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

    public override Vector2 InitialSize => new(Mathf.Min(920f, Verse.UI.screenWidth - 40f), Mathf.Min(760f, Verse.UI.screenHeight - 60f));

    public override void PreClose()
    {
        PawnColumnWorker_ProducerRestrictions.InvalidateCellCache(producer);
        base.PreClose();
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
        string titleStr = "MilkCum.ProducerRestrictionsTitle".Translate(producer.LabelShort);
        float titleW = Mathf.Min(inRect.width * 0.55f, Text.CalcSize(titleStr).x + 8f);
        Widgets.Label(new Rect(inRect.x, y, titleW, 32f), titleStr);
        DrawTopRoleTags(new Rect(inRect.x + titleW + 6f, y + 6f, inRect.width - titleW - 32f, 20f), s);
        if (MilkCum.Milk.Jobs.JobDriver_KeyholderAdjustGear.TryGetPendingAdjuster(producer, out Pawn adjuster) && adjuster != null)
        {
            Text.Font = GameFont.Tiny;
            string going = "MilkCum.FluidAccessAdjustGoing".Translate(adjuster.LabelShort);
            float gw = Mathf.Min(220f, Text.CalcSize(going).x + 12f);
            DrawTinyPill(new Rect(inRect.xMax - gw - 28f, y + 6f, gw, 18f), going, DetailGold);
        }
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
        if (IsGenitalsFocus(focus) && s.HasVaginaOnly)
        {
            Widgets.Label(new Rect(inRect.x, y, inRect.width, 48f), "MilkCum.FluidAccessGenitalsNoPermFemale".Translate());
            return;
        }

        y = DrawSelfOpsRow(inRect, y, showMilk);
        DrawPermissionTable(inRect, y, s, showMilk, hasCum, mode);
    }

    void DrawPermissionTable(Rect inRect, float y, FluidAccessSnapshot s, bool showMilk, bool hasCum, ConsumeLabelMode mode)
    {
        bool milkCols = showMilk && (focus == FluidAccessPartFocus.All || focus == FluidAccessPartFocus.Breasts);
        bool cumCols = ((focus == FluidAccessPartFocus.GenitalsSemen || focus == FluidAccessPartFocus.Genitals) && s.HasCumProducer)
            || (focus == FluidAccessPartFocus.All && hasCum && !showMilk);
        bool milkConsume = milkCols || (focus == FluidAccessPartFocus.All && showMilk);
        bool cumConsume = ((focus == FluidAccessPartFocus.GenitalsSemen || focus == FluidAccessPartFocus.Genitals) && s.HasCumProducer)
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
            FluidAccessPartFocus.GenitalsSemen => "MilkCum.FluidAccessScopeGenitalsSemen".Translate(),
            FluidAccessPartFocus.GenitalsVagina => "MilkCum.FluidAccessScopeGenitalsVagina".Translate(),
            FluidAccessPartFocus.Bladder => "MilkCum.FluidAccessScopeBladder".Translate(),
            FluidAccessPartFocus.Anus => "MilkCum.FluidAccessScopeAnus".Translate(),
            FluidAccessPartFocus.Wear => "MilkCum.FluidAccessScopeWear".Translate(),
            _ => "MilkCum.FluidAccessScopeAll".Translate(),
        };
        Widgets.Label(new Rect(inRect.x, y, inRect.width, 18f), "MilkCum.FluidAccessFilterScope".Translate(scopeName));
        y += 18f;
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
            bool ReachAllows(Pawn p) => MilkCum.Milk.Permissions.AccessPolicy.CanUsePort(p, producer, MilkCum.Milk.Data.UnifiedBodyPort.Breasts, out _);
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
        if ((focus == FluidAccessPartFocus.GenitalsSemen || focus == FluidAccessPartFocus.Genitals) && s.HasCumProducer)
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
            bool sealPresent = MilkCum.Milk.Permissions.BodyPortResolver.HasBreastAccessGate(producer);
            bool breastLock = AccessGate.HasPartWhitelistLock(producer, AccessGatePart.Breasts);
            bool genitalLock = AccessGate.HasPartWhitelistLock(producer, AccessGatePart.Genitals);
            bool hasLock = breastLock;
            bool isProducerRow = p == producer;
            // 仅在该部位仍锁着时：该部位持钥/产主行强制勾上锁死；其他人关闭。解锁后恢复原勾选，可再改。不删名单。
            bool breastKey = AccessGate.IsKeyholderForPart(p, producer, AccessGatePart.Breasts);
            bool genitalKey = AccessGate.IsKeyholderForPart(p, producer, AccessGatePart.Genitals);
            bool forceLockOn = hasLock && (breastKey || isProducerRow);
            bool forceClosed = hasLock && !forceLockOn;
            bool cumForceOn = genitalLock && (genitalKey || isProducerRow);
            bool cumForceClosed = genitalLock && !cumForceOn;
            if (milkCols || bothOverview)
            {
                bool canReach = AccessGate.CanReachBreasts(p, producer, out _);
                // 无钥匙时灰勾；持钥/产主行强制勾上并锁死；有锁时其他人关闭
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
                // 奶消费列表（含总览 Both）仅按胸锁判定，与实际奶白名单分离规则对齐
                bool cForceOn = cumOnly ? cumForceOn : forceLockOn;
                bool cForceClosed = cumOnly ? cumForceClosed : forceClosed;
                DrawCheckColumn(new Rect(boxX, row.y + 3f, 24f, 24f), consumeList, p,
                    IsConsumerCandidate(p) || (consumeList?.Contains(p) ?? false),
                    lockOverride: cForceOn || cForceClosed,
                    forceOn: cForceOn,
                    forceClosed: cForceClosed);
            }
            ry += RowH;
        }
        Widgets.EndScrollView();
    }
}
