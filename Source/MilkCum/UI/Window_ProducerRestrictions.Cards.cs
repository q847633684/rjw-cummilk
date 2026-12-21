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

/// <summary>体液权限窗：穿戴条、四部位卡片、三栏折叠细项与底部紧凑部位控制条。</summary>
public partial class Window_ProducerRestrictions
{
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
            DrawTinyPill(right, "MilkCum.FluidAccessFullyLatexBadge".Translate(), DetailPurple);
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
            string cardTitle = c.title ?? "";
            string capText = (c.cap ?? "").Trim();
            string badgeText = (c.badge ?? "").Trim();
            float capW = capText.NullOrEmpty() ? 0f : Text.CalcSize(capText).x + 8f;
            float badgeW = badgeText.NullOrEmpty() ? 0f : Text.CalcSize(badgeText).x + 8f;
            float minTitleW = Mathf.Min(r.width * 0.48f, Text.CalcSize(cardTitle).x + 4f);
            float availRight = r.width - 8f - minTitleW - 4f;
            float bx = r.xMax - 4f;
            if (!badgeText.NullOrEmpty() && badgeW <= availRight - (capW > 0f ? capW + 3f : 0f))
            {
                bx -= badgeW;
                DrawTinyPill(new Rect(bx, r.y + 2f, badgeW, 15f), badgeText, DetailPurple);
                bx -= 3f;
            }
            if (!capText.NullOrEmpty() && capW <= (bx - (r.x + 4f + minTitleW + 2f)))
            {
                bx -= capW;
                Color capColor = (capText.Contains("锁") || capText.Contains("Lock")) ? DetailOrange : DetailGreen;
                DrawTinyPill(new Rect(bx, r.y + 2f, capW, 15f), capText, capColor);
                bx -= 3f;
            }
            Widgets.Label(new Rect(r.x + 4f, r.y + 2f, Mathf.Max(24f, bx - (r.x + 4f)), 16f), cardTitle);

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
        float dynColH = 0f;
        float dynBarH = 0f;
        float dynColW = (inRect.width - 6f * 2 - 4f * 2) / 3f;
        if (focus != FluidAccessPartFocus.Wear)
        {
            // 三栏按内容实际高度撑开；超过上限时栏内滚动
            dynColH = Mathf.Max(
                MeasureDetailColumn(dynColW, DetailHealthPerm(s), DetailHealthTemp(s), true),
                Mathf.Max(
                    MeasureDetailColumn(dynColW, DetailLockBlock(s), null, false),
                    MeasureDetailColumn(dynColW, DetailDeviceBlock(s), null, false)));
            if (dynColH > DetailColumnsMaxH)
            {
                // 超过上限改为栏内滚动：滚动条占宽，按更窄的宽度重新测量
                dynColH = Mathf.Max(
                    MeasureDetailColumn(dynColW - 16f, DetailHealthPerm(s), DetailHealthTemp(s), true),
                    Mathf.Max(
                        MeasureDetailColumn(dynColW - 16f, DetailLockBlock(s), null, false),
                        MeasureDetailColumn(dynColW - 16f, DetailDeviceBlock(s), null, false)));
                dynColH = Mathf.Clamp(dynColH, DetailColumnsMaxH, DetailColumnsMaxH + 60f);
                detailScrollNeeded = true;
            }
            else detailScrollNeeded = false;
            dynBarH = PartControlBarVisible(s) ? 26f : 0f;
            panelH = Mathf.Max(panelH, 4f + 22f + dynColH + (dynBarH > 0f ? dynBarH + 4f : 0f) + 4f);
        }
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

        // 三栏在上，部位控制条放在三栏下方，不挤占三栏高度
        float colGap = 4f;
        float colW = (panel.width - pad * 2 - colGap * 2) / 3f;
        float colH = dynColH;
        Rect c1 = new(panel.x + pad, innerY, colW, colH);
        Rect c2 = new(c1.xMax + colGap, innerY, colW, colH);
        Rect c3 = new(c2.xMax + colGap, innerY, colW, colH);

        DrawDetailColumn(c1, "MilkCum.FluidAccessColHealth".Translate(), DetailHealthPerm(s), DetailHealthTemp(s), healthLabels: true, scrollSlot: 0);
        DrawDetailColumn(c2, "MilkCum.FluidAccessColLock".Translate(), DetailLockBlock(s), null, healthLabels: false, scrollSlot: 1);
        DrawDetailColumn(c3, "MilkCum.FluidAccessColDevice".Translate(), DetailDeviceBlock(s), null, healthLabels: false, scrollSlot: 2);

        // 部位控制条（有锁/设备才显）：位于三栏下方，上方加细分隔线
        if (dynBarH > 0f)
        {
            Widgets.DrawBoxSolid(new Rect(panel.x + pad, innerY + colH + 2f, panel.width - pad * 2, 1f), new Color(0.32f, 0.36f, 0.44f, 0.65f));
            DrawPartControlBar(panel, innerY + colH + 6f, pad, s);
        }
        return y + panelH + 4f;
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
        if (!s.WearAssimDetail.NullOrEmpty())
        {
            float dh = Mathf.Min(110f, Text.CalcHeight(s.WearAssimDetail, colW) + 2f);
            Widgets.Label(new Rect(x2, y2, colW, dh), s.WearAssimDetail);
            y2 += dh + 4f;
        }
        else if (!s.WearLeft.NullOrEmpty())
        {
            Widgets.Label(new Rect(x2, y2, colW, 80f), s.WearLeft);
            y2 += 84f;
        }

        // 右：头套锁 / 远程待机 / 远程状态（与原 DrawWearControls 同一套切换）
        {
            bool masterOn = nano.IsHololocked;
            string hoodLockLab = "MilkCum.NanoHoodLock".Translate() + "："
                + (nano.HoodLocked ? "MilkCum.FluidAccessCtrlLocked".Translate() : "MilkCum.FluidAccessCtrlUnlocked".Translate());
            Rect hoodLockRect = new Rect(x3, y3, colW, 22f);
            if (!masterOn)
                DrawDisabledMasterLockButton(hoodLockRect, hoodLockLab);
            else if (Widgets.ButtonText(hoodLockRect, hoodLockLab))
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
        {
            bool masterOn = nano.IsHololocked;
            string hoodLockLab = "MilkCum.NanoHoodLock".Translate() + "："
                + (nano.HoodLocked ? "MilkCum.FluidAccessCtrlLocked".Translate() : "MilkCum.FluidAccessCtrlUnlocked".Translate());
            Rect hoodLockRect = new Rect(x, y, 150f, 20f);
            if (!masterOn)
                DrawDisabledMasterLockButton(hoodLockRect, hoodLockLab);
            else if (Widgets.ButtonText(hoodLockRect, hoodLockLab))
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
    /// <summary>总锁未开时的部位锁/头套锁按钮：显示但置灰禁用，提示需先开启活体衣总锁，不写入任何锁标记。</summary>
    static void DrawDisabledMasterLockButton(Rect r, string label)
    {
        Widgets.ButtonText(r, label, active: false);
        TooltipHandler.TipRegion(r, "MilkCum.PartLockNeedsMasterLock".Translate());
    }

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

    float DrawPartControlBar(Rect panel, float y, float pad, FluidAccessSnapshot s)
    {
        Comp_NanoBodysuit nano = s.Nano;
        // 整衣上锁时始终显示部位控制条，解锁某部位后仍能再次上锁。
        bool suitLocked = nano != null && nano.IsHololocked;
        bool hasLockOrDevice = focus switch
        {
            // 穿纳米活体衣时总锁未开也显示部位锁按钮（置灰禁用）
            FluidAccessPartFocus.Breasts => nano != null,
            FluidAccessPartFocus.Genitals => nano != null,
            FluidAccessPartFocus.Anus => nano != null,
            // 独立导尿管不依赖纳米衣
            FluidAccessPartFocus.Bladder => nano != null || MilkCum.Milk.Fluids.CatheterUtility.GetWornCatheterComp(producer) != null,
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
            Rect breastLockRect = new Rect(x, bar.y + 1f, 88f, 20f);
            if (!nano.IsHololocked)
                DrawDisabledMasterLockButton(breastLockRect, lockLab);
            else if (Widgets.ButtonText(breastLockRect, lockLab))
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
            Rect genitalLockRect = new Rect(x, bar.y + 1f, 96f, 20f);
            if (!nano.IsHololocked)
                DrawDisabledMasterLockButton(genitalLockRect, lockLab);
            else if (Widgets.ButtonText(genitalLockRect, lockLab))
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
            Rect anusLockRect = new Rect(x, bar.y + 1f, 96f, 20f);
            if (!nano.IsHololocked)
                DrawDisabledMasterLockButton(anusLockRect, lockLab);
            else if (Widgets.ButtonText(anusLockRect, lockLab))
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
                Rect urethraLockRect = new Rect(x, bar.y + 1f, 96f, 20f);
                if (!nano.IsHololocked)
                    DrawDisabledMasterLockButton(urethraLockRect, lockLab);
                else if (Widgets.ButtonText(urethraLockRect, lockLab))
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

    const float DetailColumnsMaxH = 300f;
    static Vector2 detailHealthScroll;
    static Vector2 detailLockScroll;
    static Vector2 detailDeviceScroll;
    static bool detailScrollNeeded;

    string DetailHealthPerm(FluidAccessSnapshot s) => focus switch
    {
        FluidAccessPartFocus.Breasts => s.BreastHealthPermanent,
        FluidAccessPartFocus.Genitals => s.GenitalHealthPermanent,
        FluidAccessPartFocus.Bladder => s.BladderHealthPermanent,
        FluidAccessPartFocus.Anus => s.AnusHealthPermanent,
        _ => null
    };

    string DetailHealthTemp(FluidAccessSnapshot s) => focus switch
    {
        FluidAccessPartFocus.Breasts => s.BreastHealthTemp,
        FluidAccessPartFocus.Genitals => s.GenitalHealthTemp,
        FluidAccessPartFocus.Bladder => s.BladderHealthTemp,
        FluidAccessPartFocus.Anus => s.AnusHealthTemp,
        _ => null
    };

    string DetailLockBlock(FluidAccessSnapshot s) => focus switch
    {
        FluidAccessPartFocus.Breasts => s.BreastLockBlock,
        FluidAccessPartFocus.Genitals => s.GenitalLockBlock,
        FluidAccessPartFocus.Bladder => s.BladderLockBlock,
        FluidAccessPartFocus.Anus => s.AnusLockBlock,
        _ => null
    };

    string DetailDeviceBlock(FluidAccessSnapshot s) => focus switch
    {
        FluidAccessPartFocus.Breasts => s.BreastDeviceBlock,
        FluidAccessPartFocus.Genitals => s.GenitalDeviceBlock,
        FluidAccessPartFocus.Bladder => s.BladderDeviceBlock,
        FluidAccessPartFocus.Anus => s.AnusDeviceBlock,
        _ => null
    };

    bool PartControlBarVisible(FluidAccessSnapshot s)
    {
        Comp_NanoBodysuit nano = s.Nano;
        bool visible = focus switch
        {
            FluidAccessPartFocus.Breasts => nano != null,
            FluidAccessPartFocus.Genitals => nano != null,
            FluidAccessPartFocus.Anus => nano != null,
            FluidAccessPartFocus.Bladder => nano != null || MilkCum.Milk.Fluids.CatheterUtility.GetWornCatheterComp(producer) != null,
            _ => false
        };
        if (focus == FluidAccessPartFocus.Breasts && StandaloneBreastPump(producer) != null) visible = true;
        if (focus == FluidAccessPartFocus.Genitals && StandaloneGenitalPump(producer) != null) visible = true;
        return visible;
    }

    struct DetailRow
    {
        public string Key;     // null = 整行文本
        public string Sep;     // 原文使用的冒号（"：" 或 ":"）
        public string Value;
        public bool Header;    // ▸ 常驻状态 / 临时状态
        public Color HeaderColor;
    }

    static readonly Color DetailKeyColor = new(0.65f, 0.68f, 0.72f);
    static readonly Color DetailNeutralColor = new(0.92f, 0.92f, 0.92f);
    static readonly Color DetailGreen = new(0.45f, 0.85f, 0.5f);
    static readonly Color DetailOrange = new(1f, 0.62f, 0.25f);
    static readonly Color DetailPurple = new(0.75f, 0.55f, 0.95f);
    static readonly Color DetailGold = new(0.95f, 0.8f, 0.35f);

    /// <summary>把一栏文本拆成逐行的键/值；「▸」开头为小节标题，没有冒号的行整行显示。</summary>
    static List<DetailRow> BuildDetailRows(string permanent, string temporary, bool healthLabels)
    {
        var rows = new List<DetailRow>();
        if (healthLabels)
            rows.Add(new DetailRow { Header = true, Value = "MilkCum.FluidAccessHealthPermanent".Translate(), HeaderColor = new Color(0.85f, 0.85f, 0.55f) });
        AddDetailLines(rows, permanent.NullOrEmpty() ? "-" : permanent);
        if (!temporary.NullOrEmpty())
        {
            if (healthLabels)
                rows.Add(new DetailRow { Header = true, Value = "MilkCum.FluidAccessHealthTemp".Translate(), HeaderColor = new Color(0.85f, 0.65f, 0.45f) });
            AddDetailLines(rows, temporary);
        }
        return rows;
    }

    static void AddDetailLines(List<DetailRow> rows, string text)
    {
        if (text.NullOrEmpty()) return;
        foreach (string rawLine in text.Split('\n'))
        {
            string line = rawLine.Trim('\r', ' ');
            if (line.Length == 0) continue;
            if (line.StartsWith("▸"))
            {
                rows.Add(new DetailRow { Header = true, Value = line, HeaderColor = new Color(0.85f, 0.85f, 0.55f) });
                continue;
            }
            int idx = line.IndexOf('：');
            int idxEn = line.IndexOf(": ", System.StringComparison.Ordinal);
            if (idx < 0 || (idxEn >= 0 && idxEn < idx)) idx = idxEn;
            if (idx > 0 && idx < line.Length - 1)
            {
                string key = line.Substring(0, idx).Trim();
                string val = line.Substring(idx + 1).Trim();
                if (key.Length > 0 && val.Length > 0)
                {
                    rows.Add(new DetailRow { Key = key, Value = val, Sep = line[idx] == ':' ? ":" : "：" });
                    continue;
                }
            }
            rows.Add(new DetailRow { Value = line });
        }
    }

    static bool HasAny(string text, params string[] words)
    {
        if (text.NullOrEmpty()) return false;
        for (int i = 0; i < words.Length; i++)
            if (text.IndexOf(words[i], System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
        return false;
    }

    /// <summary>值的语义着色：紫=互联/对连，金=档位/电动挤奶泵，橙=关闭/锁定/拦截，绿=正常/打开/接入，其余浅白。</summary>
    static Color DetailValueColor(string key, string value)
    {
        if (HasAny(key, "对连对象", "Linked partner") || HasAny(value, "互联", "对连", "Interconnect", "Linked"))
            return DetailPurple;
        if (HasAny(key, "档位", "当前作业", "Mode", "Current job") || HasAny(value, "电动挤奶泵", "electric milking", "涨奶", "Engorged"))
            return DetailGold;
        if (HasAny(value, "未锁住", "Unlocked"))
            return DetailGreen;
        if (HasAny(value, "已锁住", "锁定", "未开启", "未激活", "已拦截", "未开口", "未接入", "已取下", "关闭", "封住", "封堵", "已暂停",
                "Locked", "Closed", "Inactive", "Blocked", "Not connected", "Paused", "Plugged"))
            return DetailOrange;
        if (HasAny(key, "部位锁定", "Part locked") && value.Trim() == "是")
            return DetailOrange;
        if (HasAny(value, "已开口", "可接触", "正常", "运行中", "已激活", "开启", "集液袋", "床边站", "通电", "已挂",
                "Open", "Allowed", "Active", "Normal", "Sterile bag", "Bedside", "powered", "On"))
            return DetailGreen;
        return DetailNeutralColor;
    }

    static float DetailKeyWidth(DetailRow row, float innerW)
    {
        if (row.Key == null) return 0f;
        float kw = Text.CalcSize(row.Key + row.Sep).x;
        return Mathf.Min(kw, Mathf.Max(40f, innerW * 0.45f));
    }

    /// <summary>流式计算一栏内容总高（含标题行）。</summary>
    static float MeasureDetailColumn(float colW, string permanent, string temporary, bool healthLabels)
    {
        GameFont old = Text.Font;
        Text.Font = GameFont.Tiny;
        float innerW = colW - 12f;
        float h = 21f;
        foreach (DetailRow row in BuildDetailRows(permanent, temporary, healthLabels))
        {
            if (row.Header || row.Key == null)
            {
                h += Mathf.Max(14f, Text.CalcHeight(row.Value ?? "", innerW)) + 2f;
                continue;
            }
            float kw = DetailKeyWidth(row, innerW);
            float kh = Text.CalcHeight(row.Key + row.Sep, kw);
            float vh = Text.CalcHeight(row.Value, Mathf.Max(20f, innerW - kw - 4f));
            h += Mathf.Max(14f, Mathf.Max(kh, vh)) + 2f;
        }
        Text.Font = old;
        return h + 4f;
    }

    static void DrawTinyPill(Rect r, string text, Color accent)
    {
        Widgets.DrawBoxSolid(r, new Color(accent.r * 0.25f, accent.g * 0.25f, accent.b * 0.25f, 0.65f));
        Color oldCol = GUI.color;
        GUI.color = new Color(accent.r, accent.g, accent.b, 0.72f);
        Widgets.DrawBox(r);
        GUI.color = new Color(Mathf.Min(1f, accent.r + 0.12f), Mathf.Min(1f, accent.g + 0.12f), Mathf.Min(1f, accent.b + 0.12f), 1f);
        TextAnchor oldA = Text.Anchor;
        GameFont oldF = Text.Font;
        Text.Font = GameFont.Tiny;
        Text.Anchor = TextAnchor.MiddleCenter;
        Widgets.Label(r, text ?? "");
        Text.Anchor = oldA;
        Text.Font = oldF;
        GUI.color = oldCol;
    }

    static void DrawTopRoleTags(Rect area, FluidAccessSnapshot s)
    {
        if (s == null || area.width < 20f) return;
        GameFont oldF = Text.Font;
        Text.Font = GameFont.Tiny;
        float x = area.x;
        void Add(string text, Color c)
        {
            if (text.NullOrEmpty()) return;
            float w = Text.CalcSize(text).x + 12f;
            if (x + w > area.xMax) return;
            DrawTinyPill(new Rect(x, area.y, w, 18f), text, c);
            x += w + 5f;
        }
        if (!s.ProducerLabel.NullOrEmpty())
            Add("MilkCum.FluidAccessProducer".Translate(s.ProducerLabel), DetailGold);
        if (!s.MutualPartnerLabel.NullOrEmpty())
            Add("MilkCum.FluidAccessTagMutualShort".Translate(s.MutualPartnerLabel), DetailPurple);
        if (!s.KeyholderLabel.NullOrEmpty())
            Add("MilkCum.FluidAccessKeyholder".Translate(s.KeyholderLabel), DetailOrange);
        Text.Font = oldF;
    }

    void DrawDetailColumn(Rect r, string title, string permanent, string temporary, bool healthLabels, int scrollSlot)
    {
        Color accent = scrollSlot switch
        {
            0 => DetailGreen,
            1 => DetailGold,
            _ => new Color(0.56f, 0.78f, 0.96f),
        };
        Widgets.DrawBoxSolid(r, new Color(0.06f, 0.07f, 0.09f, 0.72f));
        Widgets.DrawBoxSolid(new Rect(r.x, r.y, r.width, 18f), new Color(accent.r * 0.22f, accent.g * 0.22f, accent.b * 0.22f, 0.72f));
        Widgets.DrawBoxSolid(new Rect(r.x, r.y + 18f, r.width, 1f), new Color(accent.r, accent.g, accent.b, 0.35f));
        Color borderOld = GUI.color;
        GUI.color = new Color(0.28f, 0.31f, 0.38f, 0.7f);
        Widgets.DrawBox(r);
        GUI.color = borderOld;

        GameFont old = Text.Font;
        Text.Font = GameFont.Tiny;
        GUI.color = accent;
        Widgets.Label(new Rect(r.x + 6f, r.y + 2f, r.width - 12f, 16f), title);
        GUI.color = Color.white;

        List<DetailRow> rows = BuildDetailRows(permanent, temporary, healthLabels);
        bool scroll = detailScrollNeeded;
        float contentH = MeasureDetailColumn(scroll ? r.width - 16f : r.width, permanent, temporary, healthLabels);
        Rect view = new(r.x, r.y + 20f, r.width, r.height - 20f);
        scroll = scroll && contentH - 18f > view.height + 0.5f;
        float innerW = r.width - 12f - (scroll ? 16f : 0f);
        if (scroll)
        {
            ref Vector2 pos = ref detailHealthScroll;
            if (scrollSlot == 1) pos = ref detailLockScroll;
            else if (scrollSlot == 2) pos = ref detailDeviceScroll;
            Widgets.BeginScrollView(view, ref pos, new Rect(0f, 0f, r.width - 16f, contentH - 18f));
        }

        float x = scroll ? 6f : r.x + 6f;
        float y = scroll ? 2f : r.y + 21f;
        foreach (DetailRow row in rows)
        {
            if (row.Header || row.Key == null)
            {
                float lh = Mathf.Max(14f, Text.CalcHeight(row.Value ?? "", innerW));
                GUI.color = row.Header ? row.HeaderColor : DetailNeutralColor;
                Widgets.Label(new Rect(x, y, innerW, lh), row.Value ?? "");
                GUI.color = Color.white;
                y += lh + 2f;
                continue;
            }
            float kw = DetailKeyWidth(row, innerW);
            float kh = Text.CalcHeight(row.Key + row.Sep, kw);
            float vw = Mathf.Max(20f, innerW - kw - 4f);
            float vh = Text.CalcHeight(row.Value, vw);
            float rh = Mathf.Max(14f, Mathf.Max(kh, vh));
            GUI.color = DetailKeyColor;
            Widgets.Label(new Rect(x, y, kw, rh), row.Key + row.Sep);
            GUI.color = DetailValueColor(row.Key, row.Value);
            Widgets.Label(new Rect(x + kw + 4f, y, vw, rh), row.Value);
            GUI.color = Color.white;
            y += rh + 2f;
        }
        if (scroll) Widgets.EndScrollView();
        Text.Font = old;
    }

}
