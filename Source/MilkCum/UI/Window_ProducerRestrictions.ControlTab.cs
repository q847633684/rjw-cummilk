using System;
using System.Collections.Generic;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Data;
using MilkCum.Milk.Fluids;
using MilkCum.Milk.Helpers;
using MilkCum.Milk.Permissions;
using MilkCum.RJW;
using RimWorld;
using rjwex;
using UnityEngine;
using Verse;

namespace MilkCum.UI;

/// <summary>右侧「控制与状态」页签：迷你液位条 + 12.1 能力裁剪流式操作栏 + 双栏独立滚动详情 + 解剖树抽屉。</summary>
public partial class Window_ProducerRestrictions
{
    void DrawControlWorkspace(Rect r, FluidAccessSnapshot s)
    {
        if (focus == FluidAccessPartFocus.Wear || focus == FluidAccessPartFocus.All)
        {
            DrawWearWorkspace(r, s);
            return;
        }

        UiFlowLayout.DrawBox(r, UiFlowLayout.ColPanelBg, UiFlowLayout.ColCardBorder);
        Rect inner = r.ContractedBy(10f);
        float y = inner.y;

        // 1. 部位标题 + 同化徽章 + 异常/系统增益胶囊
        y = DrawControlBanner(inner, y, s);

        // 2. 部位专属迷你可视化仪表（Batch 5 左右双乳 & 深层储备 / Batch 4A 三腔室分段 mL 条）
        y = DrawLiveMeters(inner, y, s);

        // 3. 流式控制操作栏（按 12.1 XML 能力裁剪，自动换行，全量修复 SetOpening(..., actor: actor)）
        y = DrawFlowActionBar(inner, y, s);

        // 4. 双栏独立滚动详情 + 可折叠解剖节点抽屉
        Rect detailArea = new(inner.x, y, inner.width, Mathf.Max(60f, inner.yMax - y));
        DrawTwoColumnDetails(detailArea, s);
    }

    float DrawControlBanner(Rect inner, float y, FluidAccessSnapshot s)
    {
        var (title, accent, assimBadge) = focus switch
        {
            FluidAccessPartFocus.Breasts => (s.BreastTitle, UiFlowLayout.ColBreastTitle, s.BreastAssimBadge),
            FluidAccessPartFocus.GenitalsSemen => (s.GenitalSemenTitle, UiFlowLayout.ColGenitalTitle, s.GenitalSemenAssimBadge),
            FluidAccessPartFocus.GenitalsVagina => (s.GenitalVaginaTitle, UiFlowLayout.ColGenitalTitle, s.GenitalVaginaAssimBadge),
            FluidAccessPartFocus.Bladder => (s.BladderTitle, UiFlowLayout.ColUrinaryTitle, s.BladderAssimBadge),
            FluidAccessPartFocus.Anus => (s.AnusTitle, UiFlowLayout.ColAnusTitle, s.AnusAssimBadge),
            FluidAccessPartFocus.Head => (s.HeadTitle, UiFlowLayout.ColHeadTitle, s.HeadAssimBadge),
            _ => ("", UiFlowLayout.DetailGold, ""),
        };

        Text.Font = GameFont.Small;
        Text.Anchor = TextAnchor.MiddleLeft;
        GUI.color = accent;
        Widgets.Label(new Rect(inner.x, y, inner.width * 0.45f, 22f), title ?? "");
        GUI.color = Color.white;
        Text.Anchor = TextAnchor.UpperLeft;

        var flow = UiFlowLayout.FlowCursor.Init(new Rect(inner.x + inner.width * 0.40f, y + 2f, inner.width * 0.60f, 18f), itemH: 18f, gapX: 5f, gapY: 2f);
        if (!assimBadge.NullOrEmpty()) flow.Pill(assimBadge, UiFlowLayout.DetailPurple);
        if (focus == FluidAccessPartFocus.Breasts && s.IsPowerPumping)
            flow.Pill("MilkCum.UiPowerPumpingBadge".Translate(), UiFlowLayout.DetailOrange);
        if (focus == FluidAccessPartFocus.Breasts && s.HasUnhealedBreastPiercing)
            flow.Pill("MilkCum.UiAlertPiercingPause".Translate(), UiFlowLayout.DetailGold);
        if (focus == FluidAccessPartFocus.Breasts && s.HasNanoBreastSupport)
            flow.Pill("MilkCum.UiNanoBreastSupportBadge".Translate(), UiFlowLayout.DetailGreen, tooltip: "MilkCum.UiNanoBreastSupportTip".Translate());
        if ((focus == FluidAccessPartFocus.Breasts || focus == FluidAccessPartFocus.GenitalsSemen || focus == FluidAccessPartFocus.GenitalsVagina)
            && !s.RjwDesignationBadge.NullOrEmpty())
            flow.Pill(s.RjwDesignationBadge, UiFlowLayout.DetailGold);
        if (s.HasCatalystBuff)
            flow.Pill("⚡ +15%", UiFlowLayout.DetailGold, tooltip: "MilkCum.UiCatalystTip".Translate());

        y += 24f;
        Widgets.DrawBoxSolid(new Rect(inner.x, y, inner.width, 1f), UiFlowLayout.ColDivider);
        return y + 6f;
    }

    float DrawLiveMeters(Rect inner, float y, FluidAccessSnapshot s)
    {
        if (focus == FluidAccessPartFocus.Breasts)
        {
            if (s.BreastSides.Count > 0)
            {
                float gap = 8f;
                float bw = (inner.width - gap) * 0.5f;
                float bx = inner.x;
                float rowY = y;
                for (int i = 0; i < s.BreastSides.Count; i++)
                {
                    var bs = s.BreastSides[i];
                    if (i > 0 && i % 2 == 0) { bx = inner.x; rowY += 24f; }
                    float cap = Mathf.Max(0.01f, bs.BaseCap);
                    float f01 = bs.Fullness / cap;
                    Color col = bs.HasMastitis ? UiFlowLayout.DetailRed
                        : (bs.Fullness > bs.BaseCap ? UiFlowLayout.DetailGold : UiFlowLayout.FluidMilkColor);
                    string left = bs.Label + (bs.HasMastitis ? " ⚠" : "") + (bs.MilkLabel.NullOrEmpty() ? "" : " · " + bs.MilkLabel);
                    string right = $"{bs.FullnessMl:0}/{bs.BaseCapMl:0} mL ({f01:P0})";
                    UiFlowLayout.DrawMiniBar(new Rect(bx, rowY, bw, 20f), f01, col, left, right);
                    bx += bw + gap;
                }
                y = rowY + 24f;
            }
            if (!s.BreastPhysicalSummary.NullOrEmpty())
            {
                Text.Font = GameFont.Tiny;
                GUI.color = UiFlowLayout.DetailKey;
                float sumH = Mathf.Max(16f, Text.CalcHeight(s.BreastPhysicalSummary, inner.width));
                Widgets.Label(new Rect(inner.x, y, inner.width, sumH), s.BreastPhysicalSummary);
                GUI.color = Color.white;
                Text.Font = GameFont.Small;
                y += sumH + 4f;
            }
        }
        else if (focus == FluidAccessPartFocus.Bladder)
        {
            string lab = $"{s.BladderChamber.OccupiedMl:0} / {s.BladderChamber.CapacityMl:0} mL · {s.ActiveUrethraFlowCoeff:0.0}×";
            UiFlowLayout.DrawSegmentedBar(new Rect(inner.x, y, inner.width, 22f), s.BladderChamber.Segments, lab);
            y += 26f;
            // 对连中 → 点击直达对方体液权限弹窗
            if (CatheterLinkUtility.TryGetActiveLink(producer, out Pawn linkPartner) && linkPartner != null)
            {
                if (UiFlowLayout.DrawButton(new Rect(inner.x, y, Mathf.Min(260f, inner.width), 20f),
                        "⇄ " + "MilkCum.FluidAccessDestLink".Translate(linkPartner.LabelShort), UiBtnTone.Purple))
                {
                    Find.WindowStack.Add(new Window_ProducerRestrictions(linkPartner, actor));
                }
                y += 24f;
            }
        }
        else if (focus == FluidAccessPartFocus.GenitalsVagina)
        {
            string preg = s.WombChamber.IsPregnant ? " (" + "MilkCum.UiPregnantCap".Translate() + ")" : "";
            string lab = $"{s.WombChamber.OccupiedMl:0} / {s.WombChamber.CapacityMl:0} mL{preg}";
            UiFlowLayout.DrawSegmentedBar(new Rect(inner.x, y, inner.width, 22f), s.WombChamber.Segments, lab);
            y += 26f;
            y = DrawPhysicalSummaryLine(inner, y, s.GenitalVaginaPhysicalSummary);
        }
        else if (focus == FluidAccessPartFocus.Anus)
        {
            string lab = $"{s.RectumChamber.OccupiedMl:0} / {s.RectumChamber.CapacityMl:0} mL";
            UiFlowLayout.DrawSegmentedBar(new Rect(inner.x, y, inner.width, 22f), s.RectumChamber.Segments, lab);
            y += 26f;
            y = DrawPhysicalSummaryLine(inner, y, s.AnusPhysicalSummary);
        }
        else if (focus == FluidAccessPartFocus.GenitalsSemen)
        {
            string lab = "MilkCum.UiTestisVitality".Translate(s.TestisVitalityScale.ToStringPercent());
            UiFlowLayout.DrawMiniBar(new Rect(inner.x, y, inner.width, 18f), s.TestisVitalityScale,
                s.TestisVitalityScale > 0.1f ? UiFlowLayout.FluidCumColor : UiFlowLayout.DetailRed, lab, "");
            y += 22f;
            y = DrawPhysicalSummaryLine(inner, y, s.GenitalSemenPhysicalSummary);
        }
        return y + 2f;
    }

    static float DrawPhysicalSummaryLine(Rect inner, float y, string summary)
    {
        if (summary.NullOrEmpty()) return y;
        Text.Font = GameFont.Tiny;
        GUI.color = UiFlowLayout.DetailKey;
        float sumH = Mathf.Max(16f, Text.CalcHeight(summary, inner.width));
        Widgets.Label(new Rect(inner.x, y, inner.width, sumH), summary);
        GUI.color = Color.white;
        Text.Font = GameFont.Small;
        return y + sumH + 4f;
    }

    float DrawFlowActionBar(Rect inner, float y, FluidAccessSnapshot s)
    {
        Rect boxArea = new(inner.x, y, inner.width, 58f);
        var flow = UiFlowLayout.FlowCursor.Init(new Rect(inner.x + 8f, y + 6f, inner.width - 16f, 52f), itemH: 24f, gapX: 6f, gapY: 5f);
        Comp_NanoBodysuit nano = s.Nano;

        if (focus == FluidAccessPartFocus.Breasts)
        {
            DrawBreastActions(ref flow, nano);
        }
        else if (focus == FluidAccessPartFocus.GenitalsSemen)
        {
            DrawGenitalActions(ref flow, nano, s, isPenisSide: true);
        }
        else if (focus == FluidAccessPartFocus.GenitalsVagina)
        {
            DrawGenitalActions(ref flow, nano, s, isPenisSide: false);
        }
        else if (focus == FluidAccessPartFocus.Bladder)
        {
            DrawBladderActions(ref flow, nano);
        }
        else if (focus == FluidAccessPartFocus.Anus)
        {
            DrawAnusActions(ref flow, nano);
        }
        else if (focus == FluidAccessPartFocus.Head)
        {
            DrawHeadActions(ref flow, nano);
        }

        float barH = Mathf.Max(36f, flow.FinalY - y + 6f);
        boxArea.height = barH;
        // 仅画底部边框（背景不遮盖流式按钮）
        Color old = GUI.color;
        GUI.color = UiFlowLayout.ColCardBorder;
        Widgets.DrawBox(boxArea);
        GUI.color = old;
        return y + barH + 8f;
    }

    void DrawBreastActions(ref UiFlowLayout.FlowCursor flow, Comp_NanoBodysuit nano)
    {
        if (nano != null)
        {
            bool partLocked = nano.BreastsLocked;
            bool open = nano.OpenBreasts;
            bool canCtrl = !partLocked || BodyPortResolver.IsAuthorizedKeyholder(actor, producer, UnifiedBodyPort.Breasts);
            bool pumpOn = nano.BreastPumpMode != NanoPumpMode.Off;
            bool forced = nano.BreastPumpMode == NanoPumpMode.Forced;

            string lockLab = (partLocked ? "🔒 " : "🔓 ") + "MilkCum.FluidAccessLockNameBreast".Translate();
            if (flow.Button(lockLab, partLocked ? UiBtnTone.LockOn : UiBtnTone.Base, nano.IsHololocked,
                    nano.IsHololocked ? null : "MilkCum.FluidAccessMasterLockNeeded".Translate()))
            {
                AccessExecutor.TryDispatchPartControl(actor, producer, partLocked, () =>
                {
                    nano.SetBreastsLocked(!nano.BreastsLocked);
                    InvalidateSnapshot();
                    NotifyStateChanged(producer);
                }, UnifiedBodyPort.Breasts);
            }

            if (nano.HasOpeningCapability(NanoOpeningFlags.Breasts))
            {
                string openLab = open ? "MilkCum.FluidAccessOpenShortOn".Translate() : "MilkCum.FluidAccessOpenShortOff".Translate();
                if (flow.Button(openLab, open ? UiBtnTone.Active : UiBtnTone.Base, canCtrl,
                        canCtrl ? null : (AccessPolicy.ExplainDenial3Part(actor, producer, UnifiedBodyPort.Genitals) ?? "MilkCum.FluidAccessLockedNeedKeyholder".Translate())))
                {
                    bool next = !open;
                    AccessExecutor.TryDispatchPartControl(actor, producer, partLocked, () =>
                    {
                        nano.SetOpening(breasts: next, byKeyholder: true, actor: actor);
                        InvalidateSnapshot();
                        NotifyStateChanged(producer);
                    }, UnifiedBodyPort.Breasts);
                }
            }

            if (nano.HasPumpCapability(NanoPumpFlags.Breast))
            {
                string pLab = pumpOn ? "MilkCum.FluidAccessBreastPumpOnShort".Translate() : "MilkCum.FluidAccessBreastPumpOffShort".Translate();
                string pTip = open ? "MilkCum.FluidAccessPumpBlockedByOpenTip".Translate()
                    : (!canCtrl ? (AccessPolicy.ExplainDenial3Part(actor, producer, UnifiedBodyPort.Genitals) ?? "MilkCum.FluidAccessLockedNeedKeyholder".Translate()) : null);
                if (flow.Button(pLab, pumpOn ? UiBtnTone.Active : UiBtnTone.Base, !open && canCtrl, pTip))
                {
                    AccessExecutor.TryDispatchPartControl(actor, producer, partLocked, () =>
                    {
                        nano.SetBreastPumpMode(pumpOn ? NanoPumpMode.Off : NanoPumpMode.Basic, byKeyholder: true);
                        InvalidateSnapshot();
                        NotifyStateChanged(producer);
                    }, UnifiedBodyPort.Breasts);
                }

                string mLab = forced ? "MilkCum.FluidAccessPumpForced".Translate() : "MilkCum.FluidAccessPumpBasic".Translate();
                bool mEn = pumpOn && !open && nano.IsHololocked && canCtrl;
                string mTip = open ? "MilkCum.FluidAccessPumpBlockedByOpenTip".Translate()
                    : (!canCtrl ? "MilkCum.FluidAccessLockedNeedKeyholder".Translate()
                        : (!nano.IsHololocked ? "MilkCum.FluidAccessForcedNeedMasterLock".Translate()
                            : (!pumpOn ? "MilkCum.FluidAccessForcedNeedPumpOn".Translate() : null)));
                if (flow.Button(mLab, forced ? UiBtnTone.Purple : UiBtnTone.Active, mEn, mTip))
                {
                    AccessExecutor.TryDispatchPartControl(actor, producer, partLocked, () =>
                    {
                        nano.SetBreastPumpMode(forced ? NanoPumpMode.Basic : NanoPumpMode.Forced, byKeyholder: true);
                        InvalidateSnapshot();
                        NotifyStateChanged(producer);
                    }, UnifiedBodyPort.Breasts);
                }
            }
        }
        else
        {
            Apparel bp = StandaloneBreastPump(producer);
            var bpc = bp?.TryGetComp<Comp_PortableBreastPump>();
            if (bpc != null)
                DrawStandalonePumpFlowButtons(ref flow, bp, bpc.AutoPump, bpc.ForcedMode, bpc.IsLockedPump, bpc.SetAutoPump, bpc.SetForcedMode);
        }
        DrawAbsorbSwapFlowButton(ref flow, genital: false);

        // 提案 B：前奶 / 后奶挤奶班次策略 + 提案 A：多对乳优先乳对
        if (comp?.MilkSettings != null)
        {
            var ms = comp.MilkSettings;
            string shiftLab = ms.milkShiftMode switch
            {
                MilkShiftMode.ForemilkHigh => "MilkCum.MilkShift.Foremilk".Translate(),
                MilkShiftMode.HindmilkLow => "MilkCum.MilkShift.Hindmilk".Translate(),
                _ => "MilkCum.MilkShift.Any".Translate(),
            };
            if (flow.Button(shiftLab, ms.milkShiftMode == MilkShiftMode.Any ? UiBtnTone.Base : UiBtnTone.Purple,
                    tooltip: "MilkCum.MilkShift.Tip".Translate()))
            {
                ms.milkShiftMode = ms.milkShiftMode switch
                {
                    MilkShiftMode.Any => MilkShiftMode.ForemilkHigh,
                    MilkShiftMode.ForemilkHigh => MilkShiftMode.HindmilkLow,
                    _ => MilkShiftMode.Any,
                };
                InvalidateSnapshot();
                NotifyStateChanged(producer);
            }

            var entries = comp.OpBreastPoolEntries();
            int maxPair = -1;
            if (entries != null)
            {
                for (int i = 0; i < entries.Count; i++)
                    if (entries[i].PairIndex > maxPair) maxPair = entries[i].PairIndex;
            }
            int pairCount = maxPair + 1;
            if (pairCount > 1)
            {
                string pairLab = ms.preferPairIndex < 0
                    ? "MilkCum.MilkPairPrefAuto".Translate()
                    : "MilkCum.MilkPairPrefN".Translate(ms.preferPairIndex + 1);
                if (flow.Button(pairLab, ms.preferPairIndex < 0 ? UiBtnTone.Base : UiBtnTone.Active,
                        tooltip: "MilkCum.MilkPairPrefTip".Translate()))
                {
                    ms.preferPairIndex++;
                    if (ms.preferPairIndex >= pairCount) ms.preferPairIndex = -1;
                    ms.preferPairLoadId = -1;
                    InvalidateSnapshot();
                    NotifyStateChanged(producer);
                }
            }
        }
    }

    void DrawGenitalActions(ref UiFlowLayout.FlowCursor flow, Comp_NanoBodysuit nano, FluidAccessSnapshot s, bool isPenisSide)
    {
        UnifiedBodyPort subPort = isPenisSide ? UnifiedBodyPort.Penis : UnifiedBodyPort.Vagina;
        if (nano != null)
        {
            bool partLocked = nano.GenitalsLocked;
            bool open = nano.OpenGenitals;
            bool canCtrl = !partLocked || BodyPortResolver.IsAuthorizedKeyholder(actor, producer, UnifiedBodyPort.Genitals);

            string lockLab = (partLocked ? "🔒 " : "🔓 ") + "MilkCum.FluidAccessLockNameGenital".Translate();
            if (flow.Button(lockLab, partLocked ? UiBtnTone.LockOn : UiBtnTone.Base, nano.IsHololocked))
            {
                AccessExecutor.TryDispatchPartControl(actor, producer, partLocked, () =>
                {
                    nano.SetGenitalsLocked(!nano.GenitalsLocked);
                    InvalidateSnapshot();
                    NotifyStateChanged(producer);
                }, UnifiedBodyPort.Genitals);
            }

            if (nano.HasOpeningCapability(NanoOpeningFlags.Genitals))
            {
                string openLab = open ? "MilkCum.FluidAccessOpenShortOn".Translate() : "MilkCum.FluidAccessOpenShortOff".Translate();
                if (flow.Button(openLab, open ? UiBtnTone.Active : UiBtnTone.Base, canCtrl,
                        canCtrl ? null : (AccessPolicy.ExplainDenial3Part(actor, producer, UnifiedBodyPort.Genitals) ?? "MilkCum.FluidAccessLockedNeedKeyholder".Translate())))
                {
                    bool next = !open;
                    AccessExecutor.TryDispatchPartControl(actor, producer, partLocked, () =>
                    {
                        nano.SetOpening(genitals: next, byKeyholder: true, actor: actor);
                        InvalidateSnapshot();
                        NotifyStateChanged(producer);
                    }, UnifiedBodyPort.Genitals);
                }
            }

            bool hasPumpCap = isPenisSide ? nano.HasPumpCapability(NanoPumpFlags.Cum) : nano.HasPumpCapability(NanoPumpFlags.Vagina);
            if (hasPumpCap)
            {
                bool pumpOn = nano.GenitalPumpMode != NanoPumpMode.Off;
                bool forced = nano.GenitalPumpMode == NanoPumpMode.Forced;
                string pLab = pumpOn ? "MilkCum.FluidAccessGenitalPumpOnShort".Translate() : "MilkCum.FluidAccessGenitalPumpOffShort".Translate();
                string pTip = open ? "MilkCum.FluidAccessPumpBlockedByOpenTip".Translate()
                    : (!canCtrl ? (AccessPolicy.ExplainDenial3Part(actor, producer, UnifiedBodyPort.Genitals) ?? "MilkCum.FluidAccessLockedNeedKeyholder".Translate()) : null);
                if (flow.Button(pLab, pumpOn ? UiBtnTone.Active : UiBtnTone.Base, !open && canCtrl, pTip))
                {
                    AccessExecutor.TryDispatchPartControl(actor, producer, partLocked, () =>
                    {
                        nano.SetGenitalPumpMode(pumpOn ? NanoPumpMode.Off : NanoPumpMode.Basic, byKeyholder: true);
                        InvalidateSnapshot();
                        NotifyStateChanged(producer);
                    }, UnifiedBodyPort.Genitals);
                }

                string mLab = forced ? "MilkCum.FluidAccessPumpForced".Translate() : "MilkCum.FluidAccessPumpBasic".Translate();
                bool mEn = pumpOn && !open && nano.IsHololocked && canCtrl;
                string mTip = open ? "MilkCum.FluidAccessPumpBlockedByOpenTip".Translate()
                    : (!canCtrl ? "MilkCum.FluidAccessLockedNeedKeyholder".Translate()
                        : (!nano.IsHololocked ? "MilkCum.FluidAccessForcedNeedMasterLock".Translate()
                            : (!pumpOn ? "MilkCum.FluidAccessForcedNeedPumpOn".Translate() : null)));
                if (flow.Button(mLab, forced ? UiBtnTone.Purple : UiBtnTone.Active, mEn, mTip))
                {
                    AccessExecutor.TryDispatchPartControl(actor, producer, partLocked, () =>
                    {
                        nano.SetGenitalPumpMode(forced ? NanoPumpMode.Basic : NanoPumpMode.Forced, byKeyholder: true);
                        InvalidateSnapshot();
                        NotifyStateChanged(producer);
                    }, UnifiedBodyPort.Genitals);
                }
            }

            // Batch 2 新增：内置阴道塞独立开关（仅阴道卡且关口时显示）
            if (!isPenisSide && !open && nano.HasPlugCapability(NanoPlugFlags.Vagina))
            {
                string vpLab = nano.VaginalPlugWorn ? "MilkCum.UiVaginalPlugRemove".Translate() : "MilkCum.UiVaginalPlugWear".Translate();
                if (flow.Button(vpLab, nano.VaginalPlugWorn ? UiBtnTone.Active : UiBtnTone.Base, canCtrl))
                {
                    bool next = !nano.VaginalPlugWorn;
                    AccessExecutor.TryDispatchPartControl(actor, producer, partLocked, () =>
                    {
                        nano.SetVaginalPlugWorn(next, byKeyholder: true);
                        InvalidateSnapshot();
                        NotifyStateChanged(producer);
                    }, UnifiedBodyPort.Vagina);
                }
            }
        }
        else
        {
            Apparel gp = FindStandaloneGenitalPumpForPort(subPort);
            var gpc = gp != null ? Comp_PortableGenitalPumpBase.GetCompOnForPort(gp, producer, subPort) : null;
            if (gpc != null)
                DrawStandalonePumpFlowButtons(ref flow, gp, gpc.AutoPump, gpc.ForcedMode, gpc.IsLockedPump, gpc.SetAutoPump, gpc.SetForcedMode);
        }

        DrawAbsorbSwapFlowButton(ref flow, genital: true);
        if (s.HasFertilityToggle)
        {
            string fLab = s.FertilityToggleState switch
            {
                -1 => "MilkCum.UiFertilityToggleBlocked".Translate(),
                1 => "MilkCum.UiFertilityToggleEnhanced".Translate(),
                _ => "MilkCum.UiFertilityToggleNormal".Translate(),
            };
            UiBtnTone fTone = s.FertilityToggleState switch
            {
                -1 => UiBtnTone.LockOn,
                1 => UiBtnTone.Active,
                _ => UiBtnTone.Base,
            };
            if (flow.Button(fLab, fTone, tooltip: "MilkCum.UiFertilityToggleTip".Translate()))
            {
                RJWSexPartExtensions.CycleFertilityToggle(producer);
                InvalidateSnapshot();
                NotifyStateChanged(producer);
            }
        }
        if (isPenisSide && s.HasPenis)
            DrawCageSizeFlowButton(ref flow);
    }

    void DrawBladderActions(ref UiFlowLayout.FlowCursor flow, Comp_NanoBodysuit nano)
    {
        bool hasCath = CatheterUtility.TryGetActiveCatheter(producer, out bool valveOpen, out _, out _, out _);
        bool urethraOpen = nano != null && nano.OpenUrethra;
        bool partLocked = nano != null && nano.UrethraLocked;
        bool canCtrl = !partLocked || BodyPortResolver.IsAuthorizedKeyholder(actor, producer, UnifiedBodyPort.Urethra);

        if (nano != null)
        {
            string lockLab = (partLocked ? "🔒 " : "🔓 ") + "MilkCum.FluidAccessLockNameUrethra".Translate();
            if (flow.Button(lockLab, partLocked ? UiBtnTone.LockOn : UiBtnTone.Base, nano.IsHololocked))
            {
                AccessExecutor.TryDispatchPartControl(actor, producer, partLocked, () =>
                {
                    nano.SetUrethraLocked(!nano.UrethraLocked);
                    InvalidateSnapshot();
                    NotifyStateChanged(producer);
                }, UnifiedBodyPort.Urethra);
            }
            if (nano.HasOpeningCapability(NanoOpeningFlags.Urethra))
            {
                string openLab = urethraOpen ? "MilkCum.FluidAccessOpenShortOn".Translate() : "MilkCum.FluidAccessOpenShortOff".Translate();
                if (flow.Button(openLab, urethraOpen ? UiBtnTone.Active : UiBtnTone.Base, canCtrl,
                        canCtrl ? null : (AccessPolicy.ExplainDenial3Part(actor, producer, UnifiedBodyPort.Urethra) ?? "MilkCum.FluidAccessLockedNeedKeyholder".Translate())))
                {
                    bool next = !urethraOpen;
                    AccessExecutor.TryDispatchPartControl(actor, producer, partLocked, () =>
                    {
                        nano.SetOpening(byKeyholder: true, urethra: next, actor: actor);
                        InvalidateSnapshot();
                        NotifyStateChanged(producer);
                    }, UnifiedBodyPort.Urethra);
                }
            }
        }
        if (hasCath && urethraOpen)
        {
            flow.Label("MilkCum.FluidAccessCathHiddenUrethraOpen".Translate(), UiFlowLayout.DetailKey);
        }
        else if (hasCath)
        {
            bool cathLocked = BodyPortResolver.IsCatheterLocked(producer);
            string vLab = valveOpen ? "MilkCum.CatheterValveOpenLabel".Translate() : "MilkCum.CatheterValveClosedLabel".Translate();
            if (flow.Button(vLab, valveOpen ? UiBtnTone.Active : UiBtnTone.Base))
            {
                bool next = !valveOpen;
                AccessExecutor.TryDispatchPartControl(actor, producer, cathLocked, () =>
                {
                    CatheterUtility.TrySetValve(producer, next, byKeyholder: true);
                    InvalidateSnapshot();
                    NotifyStateChanged(producer);
                }, UnifiedBodyPort.Urethra);
            }
            if (CatheterLinkUtility.TryGetActiveLink(producer, out Pawn activeLp) && activeLp != null)
            {
                string fLab = CatheterLinkUtility.FlowModeLabel(producer, activeLp);
                if (flow.Button(fLab, UiBtnTone.Purple, tooltip: "MilkCum.CatheterFlowModeTip".Translate()))
                {
                    AccessExecutor.TryDispatchPartControl(actor, producer, cathLocked, () =>
                    {
                        CatheterLinkUtility.CycleFlowMode(producer, activeLp);
                        InvalidateSnapshot();
                        NotifyStateChanged(producer);
                    }, UnifiedBodyPort.Urethra);
                }
            }
            if (LatexDualResonanceHelper.GetMutualTier(producer, out var lp, out _) != LatexMutualTier.None && lp != null)
            {
                bool paused = CatheterLinkUtility.IsAutoLinkPaused(producer);
                string lLab = paused ? "MilkCum.CatheterLinkPaused".Translate() : "MilkCum.CatheterLinkToggle".Translate();
                if (flow.Button(lLab, paused ? UiBtnTone.Base : UiBtnTone.Purple))
                {
                    AccessExecutor.TryDispatchPartControl(actor, producer, cathLocked, () =>
                    {
                        CatheterLinkUtility.SetAutoLinkPaused(producer, !paused);
                        InvalidateSnapshot();
                        NotifyStateChanged(producer);
                    }, UnifiedBodyPort.Urethra);
                }
            }
        }
    }

    void DrawAnusActions(ref UiFlowLayout.FlowCursor flow, Comp_NanoBodysuit nano)
    {
        if (nano == null) return;
        bool partLocked = nano.AnusLocked;
        bool open = nano.OpenAnus;
        bool canCtrl = !partLocked || BodyPortResolver.IsAuthorizedKeyholder(actor, producer, UnifiedBodyPort.Anus);

        string lockLab = (partLocked ? "🔒 " : "🔓 ") + "MilkCum.FluidAccessLockNameAnus".Translate();
        if (flow.Button(lockLab, partLocked ? UiBtnTone.LockOn : UiBtnTone.Base, nano.IsHololocked))
        {
            AccessExecutor.TryDispatchPartControl(actor, producer, partLocked, () =>
            {
                nano.SetAnusLocked(!nano.AnusLocked);
                InvalidateSnapshot();
                NotifyStateChanged(producer);
            }, UnifiedBodyPort.Anus);
        }
        if (nano.HasOpeningCapability(NanoOpeningFlags.Anus))
        {
            string openLab = open ? "MilkCum.FluidAccessOpenShortOn".Translate() : "MilkCum.FluidAccessOpenShortOff".Translate();
            if (flow.Button(openLab, open ? UiBtnTone.Active : UiBtnTone.Base, canCtrl))
            {
                bool next = !open;
                AccessExecutor.TryDispatchPartControl(actor, producer, partLocked, () =>
                {
                    nano.SetOpening(anus: next, byKeyholder: true, actor: actor);
                    InvalidateSnapshot();
                    NotifyStateChanged(producer);
                }, UnifiedBodyPort.Anus);
            }
        }
        if (!open && nano.HasPlugCapability(NanoPlugFlags.Anus) && NanoBodysuitUtility.PluggedDef != null && nano.BodyForm != NanoBodyForm.None)
        {
            string plugLab = nano.PlugWorn ? "MilkCum.NanoPlugRemoveBtn".Translate() : "MilkCum.NanoPlugWearBtn".Translate();
            if (flow.Button(plugLab, nano.PlugWorn ? UiBtnTone.Active : UiBtnTone.Base, canCtrl))
            {
                bool next = !nano.PlugWorn;
                AccessExecutor.TryDispatchPartControl(actor, producer, partLocked, () =>
                {
                    nano.SetPlugWorn(next, byKeyholder: true);
                    InvalidateSnapshot();
                    NotifyStateChanged(producer);
                }, UnifiedBodyPort.Anus);
            }
        }
    }

    void DrawHeadActions(ref UiFlowLayout.FlowCursor flow, Comp_NanoBodysuit nano)
    {
        if (nano == null) return;
        bool hoodLocked = nano.HoodLocked;
        bool canCtrl = !hoodLocked || BodyPortResolver.IsAuthorizedKeyholder(actor, producer, UnifiedBodyPort.Head);

        string lockLab = (hoodLocked ? "🔒 " : "🔓 ") + "MilkCum.FluidAccessLockNameHood".Translate();
        if (flow.Button(lockLab, hoodLocked ? UiBtnTone.LockOn : UiBtnTone.Base, nano.IsHololocked))
        {
            AccessExecutor.TryDispatchPartControl(actor, producer, hoodLocked, () =>
            {
                nano.SetHoodLocked(!nano.HoodLocked);
                InvalidateSnapshot();
                NotifyStateChanged(producer);
            }, UnifiedBodyPort.Head);
        }
        if (nano.HasOpeningCapability(NanoOpeningFlags.Head))
        {
            string mLab = nano.OpenMouth ? "MilkCum.UiMouthOpenOn".Translate() : "MilkCum.UiMouthOpenOff".Translate();
            if (flow.Button(mLab, nano.OpenMouth ? UiBtnTone.Active : UiBtnTone.Base, canCtrl))
            {
                bool next = !nano.OpenMouth;
                AccessExecutor.TryDispatchPartControl(actor, producer, hoodLocked, () =>
                {
                    nano.SetOpenMouth(next, byKeyholder: true);
                    InvalidateSnapshot();
                    NotifyStateChanged(producer);
                }, UnifiedBodyPort.Head);
            }
        }
        // 快捷头套形态切换
        NanoHoodForm[] forms = { NanoHoodForm.Hood, NanoHoodForm.Cat, NanoHoodForm.Glory, NanoHoodForm.None };
        for (int i = 0; i < forms.Length; i++)
        {
            NanoHoodForm f = forms[i];
            if (flow.Button(Comp_NanoBodysuit.HoodLabel(f), nano.HoodForm == f ? UiBtnTone.Purple : UiBtnTone.Base, canCtrl))
            {
                AccessExecutor.TryDispatchPartControl(actor, producer, hoodLocked, () =>
                {
                    nano.SetHoodForm(f, false, byKeyholder: true);
                    InvalidateSnapshot();
                    NotifyStateChanged(producer);
                }, UnifiedBodyPort.Head);
            }
        }
    }

    void DrawStandalonePumpFlowButtons(ref UiFlowLayout.FlowCursor flow, Apparel pumpApp, bool pumpOn, bool forced, bool locked,
        Action<bool> setOn, Action<bool> setForced)
    {
        bool canOp = !locked || (actor != null && RjwBondageHelper.HasMatchingPhysicalHolokey(actor, pumpApp));
        string tip = "MilkCum.PortablePumpNeedKeyOperator".Translate();
        string pLab = pumpOn ? "MilkCum.FluidAccessBreastPumpToOff".Translate() : "MilkCum.FluidAccessBreastPumpToOn".Translate();
        if (flow.Button(pLab, pumpOn ? UiBtnTone.Active : UiBtnTone.Base, canOp, canOp ? null : tip))
        {
            setOn(!pumpOn);
            InvalidateSnapshot();
            NotifyStateChanged(producer);
        }
        string mLab = forced ? "MilkCum.FluidAccessPumpForced".Translate() : "MilkCum.FluidAccessPumpBasic".Translate();
        bool mEn = pumpOn && locked && canOp;
        string mTip = !canOp && locked ? tip : (!pumpOn ? "MilkCum.FluidAccessPumpModeOffTip".Translate() : (!locked ? "MilkCum.FluidAccessPumpModeUnlockedTip".Translate() : null));
        if (flow.Button(mLab, forced ? UiBtnTone.Purple : UiBtnTone.Active, mEn, mTip))
        {
            if (!forced) setOn(true);
            setForced(!forced);
            InvalidateSnapshot();
            NotifyStateChanged(producer);
        }
    }

    void DrawAbsorbSwapFlowButton(ref UiFlowLayout.FlowCursor flow, bool genital)
    {
        Apparel ap = FindAbsorbApparel(genital);
        Comp_ApparelFluidAbsorb absorb = ap?.TryGetComp<Comp_ApparelFluidAbsorb>();
        if (absorb == null) return;
        bool ready = absorb.FillRatio >= 0.75f;
        string lab = genital ? "MilkCum.AbsorbSwapUnderwear".Translate() : "MilkCum.AbsorbSwapPad".Translate();
        string tip = ready ? null : (genital ? "MilkCum.AbsorbSwapUnderwearDesc" : "MilkCum.AbsorbSwapPadDesc").Translate(absorb.FillRatio.ToStringPercent());
        if (flow.Button(lab, ready ? UiBtnTone.Active : UiBtnTone.Base, ready, tip))
        {
            absorb.ClearStored();
            RealisticOverflowWetHelper.OnPadSwap(ap.Wearer);
            InvalidateSnapshot();
            NotifyStateChanged(producer);
        }
    }

    void DrawCageSizeFlowButton(ref UiFlowLayout.FlowCursor flow)
    {
        Apparel cage = FindWornCage();
        Comp_ChastityCageSize sizeComp = cage?.TryGetComp<Comp_ChastityCageSize>();
        if (sizeComp == null) return;
        bool locked = Comp_LockableApparel.IsLockedApparel(cage);
        bool canKey = !locked || Comp_ChastityCageSize.AnyAccessibleKey(cage, actor);
        string lab = "MilkCum.ChastityCage.SizeGizmo".Translate(Comp_ChastityCageSize.SizeLabel(sizeComp.Size));
        string tip = canKey ? "MilkCum.ChastityCage.SizeGizmoDesc".Translate() : "MilkCum.ChastityCage.NeedKey".Translate();
        if (flow.Button(lab, UiBtnTone.Base, canKey, tip))
        {
            ChastityCageSize next = sizeComp.Size switch
            {
                ChastityCageSize.Standard => ChastityCageSize.Small,
                ChastityCageSize.Small => ChastityCageSize.Micro,
                _ => ChastityCageSize.Standard
            };
            sizeComp.SetSize(next);
            InvalidateSnapshot();
            NotifyStateChanged(producer);
        }
    }

    void DrawTwoColumnDetails(Rect area, FluidAccessSnapshot s)
    {
        float gap = 8f;
        float colW = (area.width - gap) * 0.5f;
        Rect leftCard = new(area.x, area.y, colW, area.height);
        Rect rightCard = new(leftCard.xMax + gap, area.y, colW, area.height);

        // 左栏：生理状态 + 可折叠解剖节点树
        UiFlowLayout.DrawBox(leftCard, UiFlowLayout.ColCardBg, UiFlowLayout.ColCardBorder);
        Rect li = leftCard.ContractedBy(7f);
        string leftText = focus switch
        {
            FluidAccessPartFocus.Breasts => JoinNonEmpty(s.BreastHealthPermanent, s.BreastHealthTemp),
            FluidAccessPartFocus.GenitalsSemen => JoinNonEmpty(s.GenitalHealthPermanent, s.GenitalHealthTemp),
            FluidAccessPartFocus.GenitalsVagina => JoinNonEmpty(s.GenitalHealthPermanent, s.GenitalHealthTemp),
            FluidAccessPartFocus.Bladder => JoinNonEmpty(s.BladderHealthPermanent, s.BladderHealthTemp),
            FluidAccessPartFocus.Anus => JoinNonEmpty(s.AnusHealthPermanent, s.AnusHealthTemp),
            FluidAccessPartFocus.Head => s.HeadHealthPermanent,
            _ => "-",
        };
        List<AnatomyNodeVm> nodes = focus switch
        {
            FluidAccessPartFocus.GenitalsSemen => s.GenitalSemenNodes,
            FluidAccessPartFocus.GenitalsVagina => s.GenitalVaginaNodes,
            FluidAccessPartFocus.Bladder => s.UrinaryNodes,
            FluidAccessPartFocus.Anus => s.AnalNodes,
            _ => null,
        };
        DrawScrollableDetailText(li, "MilkCum.FluidAccessColHealth".Translate(), leftText, ref leftDetailScroll, nodes);

        // 右栏：锁与设备
        UiFlowLayout.DrawBox(rightCard, UiFlowLayout.ColCardBg, UiFlowLayout.ColCardBorder);
        Rect ri = rightCard.ContractedBy(7f);
        string rightText = focus switch
        {
            FluidAccessPartFocus.Breasts => JoinNonEmpty(s.BreastLockBlock, s.BreastDeviceBlock),
            FluidAccessPartFocus.GenitalsSemen => JoinNonEmpty(s.GenitalLockBlock, s.GenitalDeviceBlock),
            FluidAccessPartFocus.GenitalsVagina => JoinNonEmpty(s.GenitalLockBlock, s.GenitalDeviceBlock),
            FluidAccessPartFocus.Bladder => JoinNonEmpty(s.BladderLockBlock, s.BladderDeviceBlock),
            FluidAccessPartFocus.Anus => JoinNonEmpty(s.AnusLockBlock, s.AnusDeviceBlock),
            FluidAccessPartFocus.Head => JoinNonEmpty(s.HeadLockBlock, s.HeadDeviceBlock),
            _ => "-",
        };
        DrawScrollableDetailText(ri, "MilkCum.FluidAccessColLock".Translate() + " / " + "MilkCum.FluidAccessColDevice".Translate(), rightText, ref rightDetailScroll, null);
    }

    void DrawScrollableDetailText(Rect r, string header, string text, ref Vector2 scroll, List<AnatomyNodeVm> nodes)
    {
        Text.Font = GameFont.Tiny;
        GUI.color = UiFlowLayout.DetailBlue;
        Widgets.Label(new Rect(r.x, r.y, r.width, 18f), header);
        GUI.color = Color.white;
        Widgets.DrawBoxSolid(new Rect(r.x, r.y + 18f, r.width, 1f), UiFlowLayout.ColDivider);

        Rect outRect = new(r.x, r.y + 22f, r.width, Mathf.Max(20f, r.height - 22f));
        float innerW = outRect.width - 16f;
        float textH = text.NullOrEmpty() ? 18f : Text.CalcHeight(text, innerW) + 6f;
        float nodeH = 0f;
        if (nodes != null && nodes.Count > 0)
            nodeH = 26f + (anatomyDrawerExpanded ? nodes.Count * 20f + 6f : 0f);
        Rect viewRect = new(0f, 0f, innerW, Mathf.Max(outRect.height, textH + nodeH + 4f));

        Widgets.BeginScrollView(outRect, ref scroll, viewRect);
        float y = 0f;
        if (!text.NullOrEmpty())
        {
            string[] lines = text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim('\r');
                if (line.Length == 0) continue;
                int sep = line.IndexOf('：');
                int sepEn = line.IndexOf(": ", StringComparison.Ordinal);
                if (sep < 0 || (sepEn >= 0 && sepEn < sep)) sep = sepEn;
                if (sep > 0 && sep < line.Length - 1)
                {
                    string k = line.Substring(0, sep).Trim();
                    string v = line.Substring(sep + 1).Trim();
                    float lh = Mathf.Max(16f, Text.CalcHeight(line, innerW));
                    float kw = Mathf.Min(innerW * 0.44f, Text.CalcSize(k + "：").x + 4f);
                    GUI.color = UiFlowLayout.DetailKey;
                    Widgets.Label(new Rect(0f, y, kw, lh), k + (line[sep] == ':' ? ":" : "："));
                    GUI.color = UiFlowLayout.DetailValueColor(k, v);
                    Widgets.Label(new Rect(kw, y, innerW - kw, lh), v);
                    GUI.color = Color.white;
                    y += lh + 1f;
                }
                else
                {
                    float lh = Mathf.Max(16f, Text.CalcHeight(line, innerW));
                    GUI.color = UiFlowLayout.DetailText;
                    Widgets.Label(new Rect(0f, y, innerW, lh), line);
                    GUI.color = Color.white;
                    y += lh + 1f;
                }
            }
        }
        if (nodes != null && nodes.Count > 0)
        {
            y += 6f;
            int intactCount = 0;
            int abnormalCount = 0;
            for (int i = 0; i < nodes.Count; i++)
            {
                var st = nodes[i];
                if (!st.Intact || st.Vasectomized) abnormalCount++;
                else intactCount++;
            }
            string drawerHdr = abnormalCount > 0
                ? "MilkCum.UiAnatomyDrawerSummary".Translate(nodes.Count, intactCount, abnormalCount)
                : "MilkCum.UiAnatomyDrawerSummaryOk".Translate(nodes.Count);
            if (UiFlowLayout.DrawCollapsibleHeader(new Rect(0f, y, innerW, 22f), drawerHdr, anatomyDrawerExpanded))
                anatomyDrawerExpanded = !anatomyDrawerExpanded;
            y += 24f;
            if (anatomyDrawerExpanded)
            {
                for (int i = 0; i < nodes.Count; i++)
                {
                    var n = nodes[i];
                    string state = !n.Intact ? "MilkCum.UiNodeMissing".Translate()
                        : (n.Vasectomized ? "MilkCum.UiNodeVasectomized".Translate()
                            : (!n.CanRegrow ? "MilkCum.UiNodeNoRegrow".Translate() : "MilkCum.UiNodeIntact".Translate()));
                    Color c = !n.Intact || n.Vasectomized ? UiFlowLayout.DetailOrange : UiFlowLayout.DetailGreen;
                    GUI.color = UiFlowLayout.DetailText;
                    Widgets.Label(new Rect(6f, y, innerW * 0.44f, 18f), n.Label);
                    UiFlowLayout.DrawPill(new Rect(innerW * 0.45f, y + 1f, innerW * 0.27f, 16f), state, c);
                    GUI.color = UiFlowLayout.DetailKey;
                    Widgets.Label(new Rect(innerW * 0.74f, y, innerW * 0.26f, 18f), $"{n.Sensitivity:0.0}× · {n.AssimProgress01:P0}");
                    GUI.color = Color.white;
                    y += 20f;
                }
            }
        }
        Widgets.EndScrollView();
        Text.Font = GameFont.Small;
    }

    static string JoinNonEmpty(string a, string b)
    {
        if (a.NullOrEmpty()) return b ?? "";
        if (b.NullOrEmpty()) return a;
        return a + "\n" + b;
    }
}
