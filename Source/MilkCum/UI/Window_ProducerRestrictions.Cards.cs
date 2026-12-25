using System;
using System.Collections.Generic;
using System.Linq;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Data;
using MilkCum.Milk.Helpers;
using MilkCum.Milk.Fluids;
using MilkCum.RJW;
using rjw;
using rjwex;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace MilkCum.UI;

/// <summary>
/// 体液权限窗（1:1 对齐最终版体液权限预览.html）：
/// 穿戴条 + 四部位染色卡片 + 折叠提示栏（含组合胶囊） + 展开详情面板（标题与组合胶囊 + 上方独立「部位锁与设备控制」横栏 + 三栏健康常驻/临时・锁与开口・设备与影响）。
/// </summary>
public partial class Window_ProducerRestrictions
{
    // === 1:1 配色表（直接对应 最终版体液权限预览.html CSS） ===
    static readonly Color ColModalBg = new(0.071f, 0.082f, 0.094f, 0.96f);       // #121518
    static readonly Color ColModalBorder = new(0.541f, 0.580f, 0.627f, 0.9f);    // #8a94a0
    static readonly Color ColWearBg = new(0.133f, 0.149f, 0.176f, 0.95f);        // #22262d
    static readonly Color ColWearBorder = new(0.314f, 0.353f, 0.408f, 0.95f);    // #505a68
    static readonly Color ColActiveBorder = new(0.906f, 0.816f, 0.553f, 1f);     // #e7d08d
    static readonly Color ColDetailBarBg = new(0.090f, 0.102f, 0.118f, 0.95f);   // #171a1e
    static readonly Color ColDetailBarBorder = new(0.290f, 0.333f, 0.384f, 0.9f);// #4a5562
    static readonly Color ColCtrlBoxBg = new(0.118f, 0.141f, 0.180f, 0.95f);     // #1e242e
    static readonly Color ColCtrlBoxBorder = new(0.196f, 0.231f, 0.286f, 0.95f); // #323b49
    static readonly Color ColCatBoxBg = new(0.098f, 0.114f, 0.133f, 0.95f);      // #191d22
    static readonly Color ColCatBoxBorder = new(0.188f, 0.220f, 0.259f, 0.95f);  // #303842
    static readonly Color ColTitleDivider = new(0.173f, 0.200f, 0.235f, 0.95f);  // #2c333c

    static readonly Color ColBreastBg = new(0.169f, 0.153f, 0.118f, 0.95f);      // #2b271e
    static readonly Color ColBreastBorder = new(0.761f, 0.620f, 0.322f, 0.95f);  // #c29e52
    static readonly Color ColBreastTitle = new(0.922f, 0.816f, 0.549f, 1f);      // #ebd08c

    static readonly Color ColGenitalBg = new(0.149f, 0.125f, 0.165f, 0.95f);     // #26202a
    static readonly Color ColGenitalBorder = new(0.620f, 0.420f, 0.557f, 0.95f); // #9e6b8e
    static readonly Color ColGenitalTitle = new(0.949f, 0.722f, 0.863f, 1f);     // #f2b8dc

    static readonly Color ColUrinaryBg = new(0.110f, 0.149f, 0.173f, 0.95f);     // #1c262c
    static readonly Color ColUrinaryBorder = new(0.310f, 0.533f, 0.639f, 0.95f); // #4f88a3
    static readonly Color ColUrinaryTitle = new(0.600f, 0.855f, 0.969f, 1f);     // #99daf7

    static readonly Color ColAnusBg = new(0.129f, 0.125f, 0.173f, 0.95f);        // #21202c
    static readonly Color ColAnusBorder = new(0.467f, 0.427f, 0.639f, 0.95f);    // #776da3
    static readonly Color ColAnusTitle = new(0.780f, 0.745f, 0.941f, 1f);        // #c7bef0

    static readonly Color DetailKeyColor = new(0.584f, 0.635f, 0.686f);          // #95a2af
    static readonly Color DetailNeutralColor = new(0.910f, 0.929f, 0.949f);      // #e8edf2
    static readonly Color DetailGreen = new(0.612f, 0.902f, 0.624f);             // #9ce69f
    static readonly Color DetailOrange = new(1f, 0.678f, 0.678f);                // #ffadad
    static readonly Color DetailPurple = new(0.886f, 0.722f, 0.961f);            // #e2b8f5
    static readonly Color DetailGold = new(1f, 0.894f, 0.541f);                  // #ffe48a
    static readonly Color DetailBlue = new(0.655f, 0.784f, 1f);                  // #a7c8ff
    static readonly Color DetailRed = new(1f, 0.420f, 0.420f);                   // #ff6b6b

    static readonly Color BtnBaseBg = new(0.149f, 0.180f, 0.227f, 1f);           // #262e3a
    static readonly Color BtnBaseBorder = new(0.239f, 0.282f, 0.345f, 1f);       // #3d4858
    static readonly Color BtnBaseText = new(0.737f, 0.776f, 0.839f, 1f);         // #bcc6d6
    static readonly Color BtnOnBg = new(0.212f, 0.314f, 0.439f, 1f);             // #365070
    static readonly Color BtnOnBorder = new(0.427f, 0.627f, 0.878f, 1f);         // #6da0e0
    static readonly Color BtnLockOnBg = new(0.290f, 0.180f, 0.180f, 1f);         // #4a2e2e
    static readonly Color BtnLockOnBorder = new(0.710f, 0.396f, 0.396f, 1f);     // #b56565
    static readonly Color BtnLockOnText = new(1f, 0.812f, 0.812f, 1f);           // #ffcfcf
    static readonly Color BtnPurpleOnBg = new(0.231f, 0.176f, 0.322f, 1f);       // #3b2d52
    static readonly Color BtnPurpleOnBorder = new(0.620f, 0.471f, 0.839f, 1f);   // #9e78d6
    static readonly Color BtnPurpleOnText = new(0.918f, 0.859f, 1f, 1f);         // #eadbff

    const float DetailColumnsMaxH = 300f;
    static Vector2 detailHealthScroll;
    static Vector2 detailLockScroll;
    static Vector2 detailDeviceScroll;
    static bool detailScrollNeeded;

    public static void ClearTransientCaches()
    {
        detailHealthScroll = Vector2.zero;
        detailLockScroll = Vector2.zero;
        detailDeviceScroll = Vector2.zero;
        detailScrollNeeded = false;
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

    static void DrawColoredBox(Rect r, Color bg, Color border)
    {
        Widgets.DrawBoxSolid(r, bg);
        Color old = GUI.color;
        GUI.color = border;
        Widgets.DrawBox(r);
        GUI.color = old;
    }

    // === 顶部角色胶囊 ===
    void DrawTopRoleTags(Rect area, FluidAccessSnapshot s)
    {
        if (s == null || area.width < 20f) return;
        GameFont oldF = Text.Font;
        Text.Font = GameFont.Tiny;
        float x = area.x;
        void Add(string text, Color accent)
        {
            if (text.NullOrEmpty()) return;
            float avail = area.xMax - x;
            if (avail < 36f) return;
            string draw = text;
            float w = Text.CalcSize(draw).x + 12f;
            if (w > avail)
            {
                while (draw.Length > 2 && Text.CalcSize(draw + "…").x + 12f > avail)
                    draw = draw.Substring(0, draw.Length - 1);
                draw += "…";
                w = Mathf.Min(avail, Text.CalcSize(draw).x + 12f);
            }
            Rect r = new(x, area.y, w, 18f);
            DrawTinyPill(r, draw, accent);
            if (draw != text) TooltipHandler.TipRegion(r, text);
            x += w + 5f;
        }
        if (!s.ProducerLabel.NullOrEmpty())
            Add("MilkCum.FluidAccessProducer".Translate(s.ProducerLabel), DetailGold);
        if (!s.MutualPartnerLabel.NullOrEmpty())
            Add("MilkCum.FluidAccessTagMutualShort".Translate(s.MutualPartnerLabel), DetailPurple);
        if (!s.KeyholderLabel.NullOrEmpty())
            Add("MilkCum.FluidAccessKeyholder".Translate(s.KeyholderLabel), DetailBlue);
        // UI-INFO-1：当前操作者（actor）身份胶囊
        if (actor != null && producer != null)
        {
            Apparel suit = s.Nano?.Suit;
            bool hasLock = AccessGate.HasRelevantLock(producer);
            string opTag;
            Color opColor;
            if (!hasLock)
            {
                opTag = actor == producer
                    ? "MilkCum.FluidAccessOpSelf".Translate()
                    : "MilkCum.FluidAccessOpActor".Translate(actor.LabelShort);
                opColor = DetailGreen;
            }
            else if (suit != null && RjwBondageHelper.HasMatchingPhysicalHolokey(actor, suit))
            {
                opTag = "MilkCum.FluidAccessOpPhysKey".Translate(actor.LabelShort);
                opColor = DetailGreen;
            }
            else if (suit != null && AccessGate.HoldsLockedGearKey(actor, suit))
            {
                opTag = "MilkCum.FluidAccessOpBrainKey".Translate(actor.LabelShort);
                opColor = DetailOrange;
            }
            else if (AccessGate.IsKeyholderFor(actor, producer))
            {
                opTag = "MilkCum.FluidAccessOpKeyholder".Translate(actor.LabelShort);
                opColor = DetailGreen;
            }
            else if (MilkCum.Milk.Permissions.BodyPortResolver.IsRemoteControlAllowed(actor, producer))
            {
                opTag = "MilkCum.FluidAccessOpRemote".Translate(actor.LabelShort);
                opColor = DetailBlue;
            }
            else if (actor == producer)
            {
                opTag = "MilkCum.FluidAccessOpSelfNoKey".Translate();
                opColor = DetailKeyColor;
            }
            else
            {
                opTag = "MilkCum.FluidAccessOpNoKey".Translate(actor.LabelShort);
                opColor = DetailRed;
            }
            Add(opTag, opColor);
        }
        Text.Font = oldF;
    }

    static readonly Color ColReadOnlyBadge = new(0.42f, 0.45f, 0.50f, 0.95f);

    // === 1. 穿戴条 (.wear-strip) ===
    float DrawWearStrip(Rect inRect, float y, FluidAccessSnapshot s)
    {
        wearNanoScratch.Clear();
        NanoBodysuitUtility.CollectWornNanoApparels(producer, wearNanoScratch);
        bool hung = HasSterileBagHung(out _);
        bool assimRem = wearNanoScratch.Count == 0 && (s.FullyAssimilated || s.AssimProgress > 0.001f);
        bool hasReadOnly = Comp_PortableBreastPump.GetWornBreastPump(producer) != null
            || Comp_PortableGenitalPumpBase.GetWornGenitalPump(producer, lockedOnly: false) != null
            || CatheterUtility.GetWornCatheterComp(producer) != null
            || FindWornCage() != null
            || FindWornChastityBelt() != null
            || FindWornExternalAnalPlug() != null
            || FindWornApparelDef("S16_ChainHarnessA") != null
            || FindWornApparelDef("S16_NippleWristCuffs") != null;
        if (!hung && wearNanoScratch.Count == 0 && !assimRem && !hasReadOnly)
            return y;

        // 动态计算穿戴胶囊换行高度，防止英文长串或挂袋行被裁切
        GameFont old = Text.Font;
        Text.Font = GameFont.Tiny;
        float pillH = 22f;
        float lineW = inRect.width - 12f;
        float rightReserve = hung ? 0f : 80f;
        float measureX = 6f;
        int wrapRows = 1;
        void MeasurePill(string lab)
        {
            float pw = Mathf.Min(lineW * 0.45f, Text.CalcSize(lab).x + 14f);
            if (measureX + pw > inRect.width - 6f - rightReserve && measureX > 6.5f)
            {
                wrapRows++;
                measureX = 6f;
            }
            measureX += pw + 6f;
        }
        for (int i = 0; i < wearNanoScratch.Count; i++)
            MeasurePill(wearNanoScratch[i].LabelCap);
        if (wearNanoScratch.Count == 0 && assimRem)
        {
            string lab = s.FullyAssimilated
                ? "MilkCum.FluidAccessFullyLatexBadge".Translate()
                : "MilkCum.FluidAccessAssimDoing.WithProgress".Translate(s.AssimProgress.ToStringPercent());
            MeasurePill(lab);
        }
        if (Comp_PortableBreastPump.GetWornBreastPump(producer) != null)
            MeasurePill("MilkCum.FluidAccessWearBadgeBreastPump".Translate());
        if (Comp_PortableGenitalPumpBase.GetWornGenitalPump(producer, lockedOnly: false) != null)
            MeasurePill("MilkCum.FluidAccessWearBadgeGenitalPump".Translate());
        if (CatheterUtility.GetWornCatheterComp(producer) != null)
            MeasurePill("MilkCum.FluidAccessWearBadgeCatheter".Translate());
        Apparel belt = FindWornChastityBelt();
        if (belt != null)
        {
            string beltLab = "MilkCum.FluidAccessWearBadgeChastity".Translate();
            if (Comp_LockableApparel.IsLockedApparel(belt)) beltLab = "🔒 " + beltLab;
            MeasurePill(beltLab);
        }
        Apparel cage = FindWornCage();
        if (cage != null && belt == null)
        {
            string cageLab = "MilkCum.FluidAccessWearBadgeCage".Translate();
            if (Comp_LockableApparel.IsLockedApparel(cage)) cageLab = "🔒 " + cageLab;
            MeasurePill(cageLab);
        }
        if (FindWornExternalAnalPlug() != null)
            MeasurePill("MilkCum.FluidAccessWearBadgeAnalPlug".Translate());
        Apparel chainHarness = FindWornApparelDef("S16_ChainHarnessA");
        if (chainHarness != null) MeasurePill(chainHarness.LabelCap);
        Apparel nipCuffs = FindWornApparelDef("S16_NippleWristCuffs");
        if (nipCuffs != null) MeasurePill(nipCuffs.LabelCap);

        float pillsH = wrapRows * (pillH + 4f) + 4f;
        float h = hung ? Mathf.Max(70f, pillsH + 40f) : Mathf.Max(30f, pillsH);

        Rect row = new(inRect.x, y, inRect.width, h);
        bool active = focus == FluidAccessPartFocus.Wear && detailExpanded;
        bool hi = (Find.TickManager?.TicksGame ?? 0) < bagCardHighlightUntilTick;
        DrawColoredBox(row, ColWearBg, hi || active ? ColActiveBorder : ColWearBorder);
        if (hi)
        {
            Color oldB = GUI.color;
            GUI.color = new Color(ColActiveBorder.r, ColActiveBorder.g, ColActiveBorder.b, 0.45f);
            Widgets.DrawBox(row.ExpandedBy(1f));
            GUI.color = oldB;
        }

        float x = row.x + 6f;
        float py = row.y + 4f;

        void PlacePill(string lab, Color col, bool click, Apparel nanoApparel)
        {
            float pw = Mathf.Min(lineW * 0.45f, Text.CalcSize(lab).x + 14f);
            if (x + pw > row.xMax - 6f - rightReserve && x > row.x + 6.5f) { x = row.x + 6f; py += pillH + 4f; }
            Rect pr = new(x, py, pw, pillH);
            DrawTinyPill(pr, lab, col);
            if (click && Widgets.ButtonInvisible(pr))
            {
                wearFocusThingId = nanoApparel?.thingIDNumber ?? -1;
                ToggleFocus(FluidAccessPartFocus.Wear);
            }
            x += pw + 6f;
        }

        for (int i = 0; i < wearNanoScratch.Count; i++)
        {
            Apparel a = wearNanoScratch[i];
            PlacePill(a.LabelCap, DetailPurple, true, a);
        }
        if (wearNanoScratch.Count == 0 && assimRem)
        {
            string lab = s.FullyAssimilated
                ? "MilkCum.FluidAccessFullyLatexBadge".Translate()
                : "MilkCum.FluidAccessAssimDoing.WithProgress".Translate(s.AssimProgress.ToStringPercent());
            PlacePill(lab, DetailPurple, false, null);
        }
        if (Comp_PortableBreastPump.GetWornBreastPump(producer) != null)
            PlacePill("MilkCum.FluidAccessWearBadgeBreastPump".Translate(), ColReadOnlyBadge, false, null);
        if (Comp_PortableGenitalPumpBase.GetWornGenitalPump(producer, lockedOnly: false) != null)
            PlacePill("MilkCum.FluidAccessWearBadgeGenitalPump".Translate(), ColReadOnlyBadge, false, null);
        if (CatheterUtility.GetWornCatheterComp(producer) != null)
            PlacePill("MilkCum.FluidAccessWearBadgeCatheter".Translate(), ColReadOnlyBadge, false, null);
        if (belt != null)
        {
            string beltLab = "MilkCum.FluidAccessWearBadgeChastity".Translate();
            if (Comp_LockableApparel.IsLockedApparel(belt))
                beltLab = "🔒 " + beltLab;
            PlacePill(beltLab, ColReadOnlyBadge, false, null);
        }
        if (cage != null && belt == null)
        {
            string cageLab = "MilkCum.FluidAccessWearBadgeCage".Translate();
            if (Comp_LockableApparel.IsLockedApparel(cage))
                cageLab = "🔒 " + cageLab;
            PlacePill(cageLab, ColReadOnlyBadge, false, null);
        }
        if (FindWornExternalAnalPlug() != null)
            PlacePill("MilkCum.FluidAccessWearBadgeAnalPlug".Translate(), ColReadOnlyBadge, false, null);
        if (chainHarness != null)
            PlacePill(chainHarness.LabelCap, ColReadOnlyBadge, false, null);
        if (nipCuffs != null)
            PlacePill(nipCuffs.LabelCap, ColReadOnlyBadge, false, null);

        bool bagClicked = DrawSterileBagOnWearStrip(row, s);
        Text.Anchor = TextAnchor.UpperLeft;
        Text.Font = old;
        return y + h + 6f;
    }

    // === 2. 四部位染色卡片 (.cards-row) ===
    float DrawPartCards(Rect inRect, float y, FluidAccessSnapshot s)
    {
        var cards = new List<(FluidAccessPartFocus focus, string title, string body, string foot, string pill, bool pillOk, string badge, Color bg, Color border, Color titleCol)>(4);
        if (s.ShowBreasts)
            cards.Add((FluidAccessPartFocus.Breasts, s.BreastTitle, s.BreastBody, s.BreastFooter, s.BreastPill, s.BreastPillOk, s.BreastAssimBadge, ColBreastBg, ColBreastBorder, ColBreastTitle));
        if (s.ShowGenitalsSemen)
            cards.Add((FluidAccessPartFocus.GenitalsSemen, s.GenitalSemenTitle, s.GenitalSemenBody, s.GenitalSemenFooter, s.GenitalSemenPill, s.GenitalSemenPillOk, s.GenitalSemenAssimBadge, ColGenitalBg, ColGenitalBorder, ColGenitalTitle));
        if (s.ShowGenitalsVagina)
            cards.Add((FluidAccessPartFocus.GenitalsVagina, s.GenitalVaginaTitle, s.GenitalVaginaBody, s.GenitalVaginaFooter, s.GenitalVaginaPill, s.GenitalVaginaPillOk, s.GenitalVaginaAssimBadge, ColGenitalBg, ColGenitalBorder, ColGenitalTitle));
        if (s.ShowBladder)
            cards.Add((FluidAccessPartFocus.Bladder, s.BladderTitle, s.BladderBody, s.BladderFooter, s.BladderPill, s.BladderPillOk, s.BladderAssimBadge, ColUrinaryBg, ColUrinaryBorder, ColUrinaryTitle));
        if (s.ShowAnus)
            cards.Add((FluidAccessPartFocus.Anus, s.AnusTitle, s.AnusBody, s.AnusFooter, s.AnusPill, s.AnusPillOk, s.AnusAssimBadge, ColAnusBg, ColAnusBorder, ColAnusTitle));
        if (cards.Count == 0) return y;

        float gap = 6f;
        float cardW = (inRect.width - gap * (cards.Count - 1)) / cards.Count;
        float x = inRect.x;
        GameFont old = Text.Font;
        TextAnchor oldA = Text.Anchor;

        for (int i = 0; i < cards.Count; i++)
        {
            var c = cards[i];
            Rect r = new(x, y, cardW, CardH);
            bool active = focus == c.focus && detailExpanded;
            DrawColoredBox(r, c.bg, active ? ColActiveBorder : c.border);
            if (active)
            {
                Color oldB = GUI.color;
                GUI.color = new Color(ColActiveBorder.r, ColActiveBorder.g, ColActiveBorder.b, 0.45f);
                Widgets.DrawBox(r.ExpandedBy(1f));
                GUI.color = oldB;
            }

            // 顶行：部位标题 + 同化徽章（绝不吞掉标题）
            Text.Font = GameFont.Tiny;
            float bx = r.xMax - 6f;
            if (!c.badge.NullOrEmpty()
                && (s.Nano != null || s.FullyAssimilated || s.AssimProgress > 0.001f))
            {
                float bw = Mathf.Min(r.width * 0.46f, Text.CalcSize(c.badge).x + 10f);
                bx -= bw;
                DrawTinyPill(new Rect(bx, r.y + 4f, bw, 15f), c.badge, DetailPurple);
                bx -= 4f;
            }
            GUI.color = c.titleCol;
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(new Rect(r.x + 7f, r.y + 3f, Mathf.Max(28f, bx - (r.x + 7f)), 17f), c.title ?? "");
            GUI.color = Color.white;

            // 中行：真实指标
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            if (c.focus == FluidAccessPartFocus.Bladder)
            {
                ResolveBladderDest(out string destLab, out _, out _);
                Widgets.Label(new Rect(r.x + 7f, r.y + 22f, r.width - 14f, 34f), destLab);
            }
            else
                Widgets.Label(new Rect(r.x + 7f, r.y + 22f, r.width - 14f, 34f), c.body ?? "-");

            Widgets.DrawBoxSolid(new Rect(r.x + 7f, r.yMax - 24f, r.width - 14f, 1f), new Color(1f, 1f, 1f, 0.14f));
            Text.Font = GameFont.Tiny;
            GUI.color = c.pillOk ? DetailGreen : DetailGold;
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(new Rect(r.x + 7f, r.yMax - 22f, r.width - 14f, 16f), c.foot ?? "");
            GUI.color = Color.white;
            Text.Anchor = TextAnchor.UpperLeft;

            if (c.focus is FluidAccessPartFocus.Breasts or FluidAccessPartFocus.GenitalsSemen or FluidAccessPartFocus.GenitalsVagina or FluidAccessPartFocus.Bladder or FluidAccessPartFocus.Anus)
                DrawPartFillBar(r, c.focus);

            if (Widgets.ButtonInvisible(r))
                ToggleFocus(c.focus);
            TooltipHandler.TipRegion(r, "MilkCum.FluidAccessCardTip".Translate(c.title ?? ""));
            x += cardW + gap;
        }

        Text.Font = old;
        Text.Anchor = oldA;
        return y + CardH + 6f;
    }

    // === 3. 折叠提示栏 (.detail-bar) + 展开详情面板 (.float-tip) ===
    float DrawDetailPanel(Rect inRect, float y, FluidAccessSnapshot s)
    {
        if (!detailExpanded || focus == FluidAccessPartFocus.All)
        {
            Rect hint = new(inRect.x, y, inRect.width, DetailCollapsedH);
            DrawColoredBox(hint, ColDetailBarBg, ColDetailBarBorder);
            Text.Font = GameFont.Tiny;
            GUI.color = new Color(0.608f, 0.659f, 0.710f);
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(new Rect(hint.x + 10f, hint.y, hint.width - 20f, hint.height), "MilkCum.FluidAccessDetailCollapsed".Translate());
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = Color.white;
            Text.Font = GameFont.Small;
            return y + DetailCollapsedH + 6f;
        }

        string title = CurrentFocusTitle(s);
        string pill = CurrentFocusPill(s);
        bool pillOk = CurrentFocusPillOk(s);

        // 展开面板本体 (.float-tip)
        float pad = 10f;
        float colGap = 8f;
        float colW = (inRect.width - pad * 2f - colGap * 2f) / 3f;
        float headH = 22f;
        bool isWear = focus == FluidAccessPartFocus.Wear;
        bool showCtrl = !isWear && PartControlBarVisible(s);
        float ctrlH = showCtrl ? (PartControlBarNeedsSecondRow(s) ? 82f : 52f) : 0f;

        float colH;
        if (isWear)
        {
            // #5 活体衣三栏动态算高，避免新增总锁/无菌袋按钮溢出（含总锁按钮 26f）；跟随当前焦点衣物 WearFocusNano
            Comp_NanoBodysuit wearNano = WearFocusNano(s) ?? s.Nano;
            float extraMaster = wearNano != null && wearNano.IsHololocked && wearNano.Suit != null ? 26f : 0f;
            float extraBag = extraMaster;
            colH = Mathf.Max(WearDetailExpandedH - headH - pad * 2f - 8f, 180f + extraBag);
        }
        else
        {
            colH = Mathf.Max(
                MeasureDetailColumn(colW, DetailHealthPerm(s), DetailHealthTemp(s), true),
                Mathf.Max(
                    MeasureDetailColumn(colW, DetailLockBlock(s), null, false),
                    MeasureDetailColumn(colW, DetailDeviceBlock(s), null, false)));
            if (colH > DetailColumnsMaxH)
            {
                colH = Mathf.Max(
                    MeasureDetailColumn(colW - 16f, DetailHealthPerm(s), DetailHealthTemp(s), true),
                    Mathf.Max(
                        MeasureDetailColumn(colW - 16f, DetailLockBlock(s), null, false),
                        MeasureDetailColumn(colW - 16f, DetailDeviceBlock(s), null, false)));
                colH = DetailColumnsMaxH;
                detailScrollNeeded = true;
            }
            else
            {
                detailScrollNeeded = false;
            }
        }

        float panelH = pad * 2f + headH + 6f + (showCtrl ? ctrlH + 6f : 0f) + colH;
        Rect panel = new(inRect.x, y, inRect.width, panelH);
        DrawColoredBox(panel, ColModalBg, ColModalBorder);

        // 面板标题行 (.ft-head)：左标题 + 右组合状态胶囊 (.ft-pill)
        float innerY = panel.y + pad;
        Text.Font = GameFont.Small;
        GUI.color = DetailGold;
        Text.Anchor = TextAnchor.MiddleLeft;
        Widgets.Label(new Rect(panel.x + pad, innerY, panel.width * 0.55f, headH), title);
        GUI.color = Color.white;
        if (!pill.NullOrEmpty())
        {
            Text.Font = GameFont.Tiny;
            float pw = Mathf.Min(panel.width * 0.48f, Text.CalcSize(pill).x + 16f);
            DrawTinyPill(new Rect(panel.xMax - pad - pw, innerY + 2f, pw, headH - 4f), pill, pillOk ? DetailGreen : DetailGold);
        }
        Text.Anchor = TextAnchor.UpperLeft;
        innerY += headH;
        Widgets.DrawBoxSolid(new Rect(panel.x + pad, innerY, panel.width - pad * 2f, 1f), ColTitleDivider);
        innerY += 6f;

        if (isWear)
        {
            DrawWearControlsThreeCol(panel, innerY, pad, s, colW, colGap, colH);
        }
        else
        {
            // ★ 关键 1:1 位置：部位锁与设备控制横栏在三栏上方！
            if (showCtrl)
            {
                innerY = DrawPartControlBar(panel, innerY, pad, s);
                innerY += 6f;
            }

            float colY = innerY;
            float x1 = panel.x + pad;
            float x2 = x1 + colW + colGap;
            float x3 = x2 + colW + colGap;
            DrawDetailColumn(new Rect(x1, colY, colW, colH), "MilkCum.FluidAccessColHealth".Translate(), null, DetailHealthPerm(s), DetailHealthTemp(s), true, 0);
            DrawDetailColumn(new Rect(x2, colY, colW, colH), "MilkCum.FluidAccessColLock".Translate(), CurrentFocusLockSub(s), DetailLockBlock(s), null, false, 1);
            DrawDetailColumn(new Rect(x3, colY, colW, colH), "MilkCum.FluidAccessColDevice".Translate(), null, DetailDeviceBlock(s), null, false, 2);
        }

        Text.Font = GameFont.Small;
        return y + panelH + 6f;
    }

    string CurrentFocusTitle(FluidAccessSnapshot s) => focus switch
    {
        FluidAccessPartFocus.Wear => "MilkCum.FluidAccessWearPanelTitle".Translate(),
        FluidAccessPartFocus.Breasts => s.BreastTitle ?? "",
        FluidAccessPartFocus.Genitals => s.GenitalTitle ?? "",
        FluidAccessPartFocus.GenitalsSemen => s.GenitalSemenTitle ?? "",
        FluidAccessPartFocus.GenitalsVagina => s.GenitalVaginaTitle ?? "",
        FluidAccessPartFocus.Bladder => s.BladderTitle ?? "",
        FluidAccessPartFocus.Anus => s.AnusTitle ?? "",
        _ => ""
    };

    string CurrentFocusPill(FluidAccessSnapshot s) => focus switch
    {
        FluidAccessPartFocus.Wear => (WearFocusNano(s) ?? s.Nano) is { IsHololocked: true }
            ? "MilkCum.FluidAccessWearPillLocked".Translate()
            : "MilkCum.FluidAccessWearPillUnlocked".Translate(),
        FluidAccessPartFocus.Breasts => s.BreastPill,
        FluidAccessPartFocus.Genitals => s.GenitalPill,
        FluidAccessPartFocus.GenitalsSemen => s.GenitalSemenPill,
        FluidAccessPartFocus.GenitalsVagina => s.GenitalVaginaPill,
        FluidAccessPartFocus.Bladder => s.BladderPill,
        FluidAccessPartFocus.Anus => s.AnusPill,
        _ => ""
    };

    bool CurrentFocusPillOk(FluidAccessSnapshot s) => focus switch
    {
        FluidAccessPartFocus.Wear => (WearFocusNano(s) ?? s.Nano) is not { IsHololocked: true },
        FluidAccessPartFocus.Breasts => s.BreastPillOk,
        FluidAccessPartFocus.Genitals => s.GenitalPillOk,
        FluidAccessPartFocus.GenitalsSemen => s.GenitalSemenPillOk,
        FluidAccessPartFocus.GenitalsVagina => s.GenitalVaginaPillOk,
        FluidAccessPartFocus.Bladder => s.BladderPillOk,
        FluidAccessPartFocus.Anus => s.AnusPillOk,
        _ => false
    };

    string CurrentFocusLockSub(FluidAccessSnapshot s) => focus switch
    {
        FluidAccessPartFocus.Breasts => s.BreastLockSub,
        FluidAccessPartFocus.Genitals or FluidAccessPartFocus.GenitalsSemen or FluidAccessPartFocus.GenitalsVagina => s.GenitalLockSub,
        FluidAccessPartFocus.Bladder => s.BladderLockSub,
        FluidAccessPartFocus.Anus => s.AnusLockSub,
        _ => null
    };

    string WearAssimProgressLine(FluidAccessSnapshot s, Comp_NanoBodysuit nano, bool remoteColumn)
    {
        if (s.FullyAssimilated)
            return remoteColumn
                ? "MilkCum.FluidAccessRemoteReady".Translate()
                : "MilkCum.FluidAccessFullyLatexBadge".Translate();
        bool showApproach = nano != null && nano.IsHololocked && actor != null && actor != producer
            && !MilkCum.Milk.Permissions.BodyPortResolver.IsRemoteControlAllowed(actor, producer);
        if (showApproach)
            return "MilkCum.FluidAccessRemoteNeed".Translate(Mathf.RoundToInt(s.AssimProgress * 100f));
        return "MilkCum.FluidAccessAssimDoing.WithProgress".Translate(s.AssimProgress.ToStringPercent());
    }

    // === 4. 穿衣三栏（外观形态与锁 / 同化进度 / 控制与影响） ===
    float DrawWearControlsThreeCol(Rect panel, float y, float pad, FluidAccessSnapshot s, float colW, float colGap, float colH)
    {
        Comp_NanoBodysuit nano = WearFocusNano(s) ?? s.Nano;
        float x1 = panel.x + pad;
        float x2 = x1 + colW + colGap;
        float x3 = x2 + colW + colGap;

        // 左栏：外观形态与锁
        Rect c1 = new(x1, y, colW, colH);
        DrawCategoryShell(c1, "MilkCum.FluidAccessWearColForm".Translate(), null, DetailBlue);
        float y1 = c1.y + 24f;
        float iw = c1.width - 14f;
        float ix1 = c1.x + 7f;
        Text.Font = GameFont.Tiny;
        if (nano != null)
        {
            Widgets.Label(new Rect(ix1, y1, iw, 14f), "MilkCum.FluidAccessBodyForm".Translate());
            y1 += 14f;
            bool bodyLocked = nano.IsHololocked;
            y1 = DrawEnumButtons(ix1, y1, iw, true, new[]
            {
                (Comp_NanoBodysuit.BodyLabel(NanoBodyForm.Suit), (Action)(() => ApplyWearChange(bodyLocked, () => nano.SetBodyForm(NanoBodyForm.Suit, false, true)))),
                (Comp_NanoBodysuit.BodyLabel(NanoBodyForm.Robe), (Action)(() => ApplyWearChange(bodyLocked, () => nano.SetBodyForm(NanoBodyForm.Robe, false, true)))),
                (Comp_NanoBodysuit.BodyLabel(NanoBodyForm.Harness), (Action)(() => ApplyWearChange(bodyLocked, () => nano.SetBodyForm(NanoBodyForm.Harness, false, true)))),
                (Comp_NanoBodysuit.BodyLabel(NanoBodyForm.None), (Action)(() => ApplyWearChange(bodyLocked, () => nano.SetBodyForm(NanoBodyForm.None, false, true)))),
            }, BodyFormIndex(nano.BodyForm));
            if (nano.BodyForm != NanoBodyForm.None)
            {
                Widgets.Label(new Rect(ix1, y1, iw, 14f), "MilkCum.FluidAccessBodyStyle".Translate());
                y1 += 14f;
                y1 = DrawEnumButtons(ix1, y1, iw, true, new[]
                {
                    (Comp_NanoBodysuit.StyleLabel(NanoVisualStyle.Obsidian), (Action)(() => ApplyWearChange(bodyLocked, () => nano.SetBodyStyle(NanoVisualStyle.Obsidian, true)))),
                    (Comp_NanoBodysuit.StyleLabel(NanoVisualStyle.Transparent), (Action)(() => ApplyWearChange(bodyLocked, () => nano.SetBodyStyle(NanoVisualStyle.Transparent, true)))),
                    (Comp_NanoBodysuit.StyleLabel(NanoVisualStyle.Invisible), (Action)(() => ApplyWearChange(bodyLocked, () => nano.SetBodyStyle(NanoVisualStyle.Invisible, true)))),
                    (Comp_NanoBodysuit.StyleLabel(NanoVisualStyle.Base), (Action)(() => ApplyWearChange(bodyLocked, () => nano.SetBodyStyle(NanoVisualStyle.Base, true)))),
                }, StyleIndex(nano.BodyStyle));
            }
            Widgets.Label(new Rect(ix1, y1, iw, 14f), "MilkCum.FluidAccessHoodForm".Translate());
            y1 += 14f;
            bool hoodLocked = nano.HoodLocked;
            y1 = DrawEnumButtons(ix1, y1, iw, true, new[]
            {
                (Comp_NanoBodysuit.HoodLabel(NanoHoodForm.Hood), (Action)(() => ApplyWearChange(hoodLocked, () => nano.SetHoodForm(NanoHoodForm.Hood, false, true), MilkCum.Milk.Data.UnifiedBodyPort.Head))),
                (Comp_NanoBodysuit.HoodLabel(NanoHoodForm.Cat), (Action)(() => ApplyWearChange(hoodLocked, () => nano.SetHoodForm(NanoHoodForm.Cat, false, true), MilkCum.Milk.Data.UnifiedBodyPort.Head))),
                (Comp_NanoBodysuit.HoodLabel(NanoHoodForm.Glory), (Action)(() => ApplyWearChange(hoodLocked, () => nano.SetHoodForm(NanoHoodForm.Glory, false, true), MilkCum.Milk.Data.UnifiedBodyPort.Head))),
                (Comp_NanoBodysuit.HoodLabel(NanoHoodForm.None), (Action)(() => ApplyWearChange(hoodLocked, () => nano.SetHoodForm(NanoHoodForm.None, false, true), MilkCum.Milk.Data.UnifiedBodyPort.Head))),
            }, HoodFormIndex(nano.HoodForm));
            if (nano.HoodForm != NanoHoodForm.None)
            {
                Widgets.Label(new Rect(ix1, y1, iw, 14f), "MilkCum.FluidAccessHoodStyle".Translate());
                y1 += 14f;
                y1 = DrawEnumButtons(ix1, y1, iw, true, new[]
                {
                    (Comp_NanoBodysuit.StyleLabel(NanoVisualStyle.Obsidian), (Action)(() => ApplyWearChange(hoodLocked, () => nano.SetHoodStyle(NanoVisualStyle.Obsidian, true), MilkCum.Milk.Data.UnifiedBodyPort.Head))),
                    (Comp_NanoBodysuit.StyleLabel(NanoVisualStyle.Transparent), (Action)(() => ApplyWearChange(hoodLocked, () => nano.SetHoodStyle(NanoVisualStyle.Transparent, true), MilkCum.Milk.Data.UnifiedBodyPort.Head))),
                    (Comp_NanoBodysuit.StyleLabel(NanoVisualStyle.Invisible), (Action)(() => ApplyWearChange(hoodLocked, () => nano.SetHoodStyle(NanoVisualStyle.Invisible, true), MilkCum.Milk.Data.UnifiedBodyPort.Head))),
                    (Comp_NanoBodysuit.StyleLabel(NanoVisualStyle.Base), (Action)(() => ApplyWearChange(hoodLocked, () => nano.SetHoodStyle(NanoVisualStyle.Base, true), MilkCum.Milk.Data.UnifiedBodyPort.Head))),
                }, StyleIndex(nano.HoodStyle));
            }
        }
        else
        {
            GUI.color = DetailKeyColor;
            Widgets.Label(new Rect(ix1, y1, iw, 40f), s.WearLeft ?? "-");
            GUI.color = Color.white;
        }

        // 中栏：同化进度
        Rect c2 = new(x2, y, colW, colH);
        DrawCategoryShell(c2, "MilkCum.FluidAccessWearColAssim".Translate(), s.AssimProgress.ToStringPercent(), DetailPurple);
        float y2 = c2.y + 24f;
        float ix2 = c2.x + 7f;
        float iw2 = c2.width - 14f;
        string assim = WearAssimProgressLine(s, nano, remoteColumn: false);
        GUI.color = s.FullyAssimilated ? DetailPurple : DetailNeutralColor;
        float ah = Mathf.Max(18f, Text.CalcHeight(assim, iw2));
        Widgets.Label(new Rect(ix2, y2, iw2, ah), assim);
        GUI.color = Color.white;
        y2 += ah + 4f;
        if (!s.WearAssimDetail.NullOrEmpty())
        {
            float dh = Mathf.Min(c2.yMax - y2 - 6f, Text.CalcHeight(s.WearAssimDetail, iw2) + 2f);
            if (dh > 10f)
                Widgets.Label(new Rect(ix2, y2, iw2, dh), s.WearAssimDetail);
        }

        // 右栏：控制与影响（3 条真实只读行 + 头套锁 / 远程待机）
        Rect c3 = new(x3, y, colW, colH);
        DrawCategoryShell(c3, "MilkCum.FluidAccessWearColCtrl".Translate(), null, DetailBlue);
        float y3 = c3.y + 24f;
        float ix3 = c3.x + 7f;
        float iw3 = c3.width - 14f;

        if (!s.MutualPartnerLabel.NullOrEmpty())
            y3 = DrawKvLine(ix3, y3, iw3, "MilkCum.FluidAccessWearRowMutual".Translate(), "⇄ " + s.MutualPartnerLabel, DetailPurple);
        if (!s.WearResonanceLabel.NullOrEmpty())
            y3 = DrawKvLine(ix3, y3, iw3, "MilkCum.FluidAccessWearRowRes".Translate(), s.WearResonanceLabel, DetailPurple);
        if (nano != null)
        {
            string stripVal = nano.IsHololocked
                ? "MilkCum.FluidAccessWearStripBlocked".Translate()
                : "MilkCum.FluidAccessWearStripFree".Translate();
            y3 = DrawKvLine(ix3, y3, iw3, "MilkCum.FluidAccessWearRowRemove".Translate(), stripVal, nano.IsHololocked ? DetailOrange : DetailGreen);
        }
        y3 += 4f;

        if (nano != null)
        {
            bool masterOn = nano.IsHololocked;
            // #18 活体衣总锁按钮：持实体钥匙可解锁；无钥匙置灰；脑内密钥提示风险
            if (masterOn && nano.Suit != null)
            {
                Pawn op = actor;
                bool hasPhysKey = op != null && RjwBondageHelper.HasMatchingPhysicalHolokey(op, nano.Suit);
                bool hasNeural = op != null && AccessGate.HoldsLockedGearKey(op, nano.Suit) && !hasPhysKey;
                string mLab = hasPhysKey
                    ? "MilkCum.FluidAccessMasterUnlock".Translate()
                    : hasNeural
                        ? "MilkCum.FluidAccessMasterNeural".Translate()
                        : "MilkCum.FluidAccessMasterLocked".Translate();
                Rect mRect = new(ix3, y3, iw3, 22f);
                if (hasPhysKey)
                {
                    if (DrawStyledButton(mRect, mLab, BtnLockOnBg, BtnLockOnBorder, BtnLockOnText))
                    {
                        var lockComp = nano.Suit.TryGetComp<Comp_LockableApparel>();
                        if (lockComp != null)
                            MilkCum.Milk.Permissions.AccessExecutor.TryDispatchPartControl(op, producer, true, () =>
                            {
                                lockComp.UnlockAndReturnLock(op, allowNeuralKey: false);
                                InvalidateSnapshot();
                                NotifyStateChanged(producer);
                            });
                    }
                }
                else
                {
                    DrawDisabledMasterLockButton(mRect, mLab);
                    if (hasNeural)
                        TooltipHandler.TipRegion(mRect, "MilkCum.FluidAccessMasterNeuralTip".Translate());
                    else
                        TooltipHandler.TipRegion(mRect, "MilkCum.FluidAccessMasterNoKeyTip".Translate());
                }
                y3 += 26f;
            }
            string hoodLockLab = "MilkCum.NanoHoodLock.State".Translate(
                "MilkCum.NanoHoodLock".Translate(),
                nano.HoodLocked ? "MilkCum.FluidAccessCtrlLocked".Translate() : "MilkCum.FluidAccessCtrlUnlocked".Translate());
            Rect hoodLockRect = new(ix3, y3, iw3, 22f);
            if (!masterOn)
            {
                DrawDisabledMasterLockButton(hoodLockRect, hoodLockLab);
                TooltipHandler.TipRegion(hoodLockRect, "MilkCum.FluidAccessNeedMasterLockTip".Translate());
            }
            else if (DrawStyledButton(hoodLockRect, hoodLockLab, nano.HoodLocked ? BtnLockOnBg : BtnBaseBg, nano.HoodLocked ? BtnLockOnBorder : BtnBaseBorder, nano.HoodLocked ? BtnLockOnText : BtnBaseText))
            {
                bool next = !nano.HoodLocked;
                ApplyWearChange(nano.HoodLocked, () => nano.SetHoodLocked(next), MilkCum.Milk.Data.UnifiedBodyPort.Head);
            }
            y3 += 26f;
        }
        string remote = WearAssimProgressLine(s, nano, remoteColumn: true);
        GUI.color = s.FullyAssimilated ? DetailPurple : DetailKeyColor;
        Widgets.Label(new Rect(ix3, y3, iw3, 30f), remote);
        GUI.color = Color.white;

        Text.Font = GameFont.Small;
        return y + colH;
    }

    // === 5. 部位锁与设备控制独立横栏（.nano-ctrl-wrap） ===
    float DrawPartControlBar(Rect panel, float y, float pad, FluidAccessSnapshot s)
    {
        Comp_NanoBodysuit nano = s.Nano;
        AccessGatePart assimPart = focus switch
        {
            FluidAccessPartFocus.Breasts => AccessGatePart.Breasts,
            FluidAccessPartFocus.Genitals or FluidAccessPartFocus.GenitalsSemen or FluidAccessPartFocus.GenitalsVagina => AccessGatePart.Genitals,
            FluidAccessPartFocus.Anus => AccessGatePart.Anus,
            FluidAccessPartFocus.Bladder => AccessGatePart.Urethra,
            _ => AccessGatePart.None,
        };
        float partProg = FluidInfusionUtility.GetPartAssimilation(producer, assimPart);
        bool partFull = partProg >= 0.999f;

        // 标题行：左「XX锁与设备控制」+ 右「已同化 · 可远程 / 需同化…」徽章
        Rect headRow = new(panel.x + pad, y, panel.width - pad * 2f, 18f);
        Text.Font = GameFont.Tiny;
        GUI.color = new Color(0.835f, 0.863f, 0.902f); // #d5dce6
        Text.Anchor = TextAnchor.MiddleLeft;
        string ctrlTitle = focus switch
        {
            FluidAccessPartFocus.Breasts => "MilkCum.FluidAccessCtrlTitleBreasts".Translate(),
            FluidAccessPartFocus.Genitals or FluidAccessPartFocus.GenitalsSemen or FluidAccessPartFocus.GenitalsVagina => "MilkCum.FluidAccessCtrlTitleGenitals".Translate(),
            FluidAccessPartFocus.Bladder => "MilkCum.FluidAccessCtrlTitleBladder".Translate(),
            FluidAccessPartFocus.Anus => "MilkCum.FluidAccessCtrlTitleAnus".Translate(),
            _ => "MilkCum.FluidAccessCtrlTitleDefault".Translate()
        };
        Widgets.Label(new Rect(headRow.x, headRow.y, headRow.width * 0.65f, headRow.height), ctrlTitle);
        GUI.color = Color.white;

        bool partLockedNow = nano != null && focus switch
        {
            FluidAccessPartFocus.Breasts => nano.BreastsLocked,
            FluidAccessPartFocus.Genitals or FluidAccessPartFocus.GenitalsSemen or FluidAccessPartFocus.GenitalsVagina => nano.GenitalsLocked,
            FluidAccessPartFocus.Anus => nano.AnusLocked,
            FluidAccessPartFocus.Bladder => nano.UrethraLocked,
            _ => false
        };
        bool showApproach = !partFull && partLockedNow && actor != null && actor != producer
            && !MilkCum.Milk.Permissions.BodyPortResolver.IsRemoteControlAllowed(actor, producer, MilkCum.Milk.Permissions.BodyPortResolver.FromLegacyPart(assimPart));
        string remoteBadge = partFull
            ? "MilkCum.FluidAccessRemoteReady".Translate()
            : showApproach
                ? "MilkCum.FluidAccessRemoteNeed".Translate(Mathf.RoundToInt(partProg * 100f))
                : "MilkCum.FluidAccessAssimDoing.WithProgress".Translate(partProg.ToStringPercent());
        float rw = Mathf.Min(headRow.width * 0.42f, Text.CalcSize(remoteBadge).x + 14f);
        DrawTinyPill(new Rect(headRow.xMax - rw, headRow.y + 1f, rw, 16f), remoteBadge, partFull ? DetailPurple : DetailBlue);
        Text.Anchor = TextAnchor.UpperLeft;
        y += 20f;

        // 控件盒子 (.nc-box)
        Rect box = new(panel.x + pad, y, panel.width - pad * 2f, PartControlBarNeedsSecondRow(s) ? 60f : 30f);
        DrawColoredBox(box, ColCtrlBoxBg, ColCtrlBoxBorder);
        float x = box.x + 6f;
        float by = box.y + 4f;
        float bh = 22f;

        if (nano != null && focus == FluidAccessPartFocus.Breasts)
        {
            x = DrawDeviceSourceTag(x, by, bh, builtIn: true);
            bool partLocked = nano.BreastsLocked;
            bool open = nano.OpenBreasts;
            bool pumpOn = nano.BreastPumpMode != NanoPumpMode.Off;
            bool forced = nano.BreastPumpMode == NanoPumpMode.Forced;

            string lockLab = (partLocked ? "🔒 " : "🔓 ") + "MilkCum.FluidAccessLockNameBreast".Translate();
            Rect lockRect = new(x, by, 76f, bh);
            if (!nano.IsHololocked)
                DrawDisabledMasterLockButton(lockRect, lockLab);
            else if (DrawStyledButton(lockRect, lockLab, partLocked ? BtnLockOnBg : BtnBaseBg, partLocked ? BtnLockOnBorder : BtnBaseBorder, partLocked ? BtnLockOnText : BtnBaseText))
            {
                MilkCum.Milk.Permissions.AccessExecutor.TryDispatchPartControl(actor, producer, partLocked, () =>
                {
                    nano.SetBreastsLocked(!nano.BreastsLocked);
                    InvalidateSnapshot();
                    NotifyStateChanged(producer);
                }, MilkCum.Milk.Data.UnifiedBodyPort.Breasts);
            }
            x += 80f;

            string openLab = open ? "MilkCum.FluidAccessOpenShortOn".Translate() : "MilkCum.FluidAccessOpenShortOff".Translate();
            Rect openRect = new(x, by, 64f, bh);
            if (DrawStyledButton(openRect, openLab, open ? BtnOnBg : BtnBaseBg, open ? BtnOnBorder : BtnBaseBorder, open ? Color.white : BtnBaseText))
            {
                bool nextOpen = !open;
                MilkCum.Milk.Permissions.AccessExecutor.TryDispatchPartControl(actor, producer, partLocked, () =>
                {
                    nano.SetOpening(breasts: nextOpen, byKeyholder: true);
                    InvalidateSnapshot();
                    NotifyStateChanged(producer);
                }, MilkCum.Milk.Data.UnifiedBodyPort.Breasts);
            }
            x += 68f;

            bool canControl = !partLocked || MilkCum.Milk.Permissions.BodyPortResolver.IsAuthorizedKeyholder(actor, producer, MilkCum.Milk.Data.UnifiedBodyPort.Breasts);
            string pumpLab = pumpOn ? "MilkCum.FluidAccessBreastPumpOnShort".Translate() : "MilkCum.FluidAccessBreastPumpOffShort".Translate();
            Rect pumpRect = new(x, by, 64f, bh);
            if (open)
            {
                DrawStyledButton(pumpRect, pumpLab, new Color(0.14f, 0.16f, 0.19f, 0.6f), BtnBaseBorder, DetailKeyColor, enabled: false);
                TooltipHandler.TipRegion(pumpRect, "MilkCum.FluidAccessPumpBlockedByOpenTip".Translate());
            }
            else if (!canControl)
            {
                DrawStyledButton(pumpRect, pumpLab, new Color(0.14f, 0.16f, 0.19f, 0.6f), BtnBaseBorder, DetailKeyColor, enabled: false);
                TooltipHandler.TipRegion(pumpRect, "MilkCum.FluidAccessLockedNeedKeyholder".Translate());
            }
            else if (DrawStyledButton(pumpRect, pumpLab, pumpOn ? BtnOnBg : BtnBaseBg, pumpOn ? BtnOnBorder : BtnBaseBorder, pumpOn ? Color.white : BtnBaseText))
            {
                MilkCum.Milk.Permissions.AccessExecutor.TryDispatchPartControl(actor, producer, partLocked, () =>
                {
                    nano.SetBreastPumpMode(pumpOn ? NanoPumpMode.Off : NanoPumpMode.Basic, byKeyholder: true);
                    InvalidateSnapshot();
                    NotifyStateChanged(producer);
                }, MilkCum.Milk.Data.UnifiedBodyPort.Breasts);
            }
            x += 68f;

            string modeLab = forced ? "MilkCum.FluidAccessPumpForced".Translate() : "MilkCum.FluidAccessPumpBasic".Translate();
            Rect modeRect = new(x, by, 54f, bh);
            bool modeEnabled = pumpOn && !open && nano.IsHololocked && canControl;
            if (!modeEnabled)
            {
                DrawStyledButton(modeRect, modeLab, new Color(0.14f, 0.16f, 0.19f, 0.6f), BtnBaseBorder, DetailKeyColor, enabled: false);
                if (open) TooltipHandler.TipRegion(modeRect, "MilkCum.FluidAccessPumpBlockedByOpenTip".Translate());
                else if (!canControl) TooltipHandler.TipRegion(modeRect, "MilkCum.FluidAccessLockedNeedKeyholder".Translate());
                else if (!nano.IsHololocked) TooltipHandler.TipRegion(modeRect, "MilkCum.FluidAccessForcedNeedMasterLock".Translate());
                else if (!pumpOn) TooltipHandler.TipRegion(modeRect, "MilkCum.FluidAccessForcedNeedPumpOn".Translate());
            }
            else if (DrawStyledButton(modeRect, modeLab, forced ? BtnPurpleOnBg : BtnOnBg, forced ? BtnPurpleOnBorder : BtnOnBorder, forced ? BtnPurpleOnText : Color.white))
            {
                MilkCum.Milk.Permissions.AccessExecutor.TryDispatchPartControl(actor, producer, partLocked, () =>
                {
                    nano.SetBreastPumpMode(forced ? NanoPumpMode.Basic : NanoPumpMode.Forced, byKeyholder: true);
                    InvalidateSnapshot();
                    NotifyStateChanged(producer);
                }, MilkCum.Milk.Data.UnifiedBodyPort.Breasts);
            }
            x += 58f;
            DrawAbsorbSwapButton(x, by, bh, genital: false, s);

        }
        else if (nano != null && IsGenitalsFocus(focus))
        {
            x = DrawDeviceSourceTag(x, by, bh, builtIn: true);
            bool partLocked = nano.GenitalsLocked;
            bool open = nano.OpenGenitals;
            bool pumpOn = nano.GenitalPumpMode != NanoPumpMode.Off;
            bool forced = nano.GenitalPumpMode == NanoPumpMode.Forced;

            string lockLab = (partLocked ? "🔒 " : "🔓 ") + "MilkCum.FluidAccessLockNameGenital".Translate();
            Rect lockRect = new(x, by, 84f, bh);
            if (!nano.IsHololocked)
                DrawDisabledMasterLockButton(lockRect, lockLab);
            else if (DrawStyledButton(lockRect, lockLab, partLocked ? BtnLockOnBg : BtnBaseBg, partLocked ? BtnLockOnBorder : BtnBaseBorder, partLocked ? BtnLockOnText : BtnBaseText))
            {
                MilkCum.Milk.Permissions.AccessExecutor.TryDispatchPartControl(actor, producer, partLocked, () =>
                {
                    nano.SetGenitalsLocked(!nano.GenitalsLocked);
                    InvalidateSnapshot();
                    NotifyStateChanged(producer);
                }, MilkCum.Milk.Data.UnifiedBodyPort.Genitals);
            }
            x += 88f;

            string openLab = open ? "MilkCum.FluidAccessOpenShortOn".Translate() : "MilkCum.FluidAccessOpenShortOff".Translate();
            Rect openRect = new(x, by, 64f, bh);
            if (DrawStyledButton(openRect, openLab, open ? BtnOnBg : BtnBaseBg, open ? BtnOnBorder : BtnBaseBorder, open ? Color.white : BtnBaseText))
            {
                bool nextOpen = !open;
                MilkCum.Milk.Permissions.AccessExecutor.TryDispatchPartControl(actor, producer, partLocked, () =>
                {
                    nano.SetOpening(genitals: nextOpen, byKeyholder: true);
                    InvalidateSnapshot();
                    NotifyStateChanged(producer);
                }, MilkCum.Milk.Data.UnifiedBodyPort.Genitals);
            }
            x += 68f;

            bool canControl = !partLocked || MilkCum.Milk.Permissions.BodyPortResolver.IsAuthorizedKeyholder(actor, producer, MilkCum.Milk.Data.UnifiedBodyPort.Genitals);
            string pumpLab = pumpOn ? "MilkCum.FluidAccessGenitalPumpOnShort".Translate() : "MilkCum.FluidAccessGenitalPumpOffShort".Translate();
            Rect pumpRect = new(x, by, 64f, bh);
            if (open)
            {
                DrawStyledButton(pumpRect, pumpLab, new Color(0.14f, 0.16f, 0.19f, 0.6f), BtnBaseBorder, DetailKeyColor, enabled: false);
                TooltipHandler.TipRegion(pumpRect, "MilkCum.FluidAccessPumpBlockedByOpenTip".Translate());
            }
            else if (!canControl)
            {
                DrawStyledButton(pumpRect, pumpLab, new Color(0.14f, 0.16f, 0.19f, 0.6f), BtnBaseBorder, DetailKeyColor, enabled: false);
                TooltipHandler.TipRegion(pumpRect, "MilkCum.FluidAccessLockedNeedKeyholder".Translate());
            }
            else if (DrawStyledButton(pumpRect, pumpLab, pumpOn ? BtnOnBg : BtnBaseBg, pumpOn ? BtnOnBorder : BtnBaseBorder, pumpOn ? Color.white : BtnBaseText))
            {
                MilkCum.Milk.Permissions.AccessExecutor.TryDispatchPartControl(actor, producer, partLocked, () =>
                {
                    nano.SetGenitalPumpMode(pumpOn ? NanoPumpMode.Off : NanoPumpMode.Basic, byKeyholder: true);
                    InvalidateSnapshot();
                    NotifyStateChanged(producer);
                }, MilkCum.Milk.Data.UnifiedBodyPort.Genitals);
            }
            x += 68f;

            string modeLab = forced ? "MilkCum.FluidAccessPumpForced".Translate() : "MilkCum.FluidAccessPumpBasic".Translate();
            Rect modeRect = new(x, by, 54f, bh);
            bool modeEnabled = pumpOn && !open && nano.IsHololocked && canControl;
            if (!modeEnabled)
            {
                DrawStyledButton(modeRect, modeLab, new Color(0.14f, 0.16f, 0.19f, 0.6f), BtnBaseBorder, DetailKeyColor, enabled: false);
                if (open) TooltipHandler.TipRegion(modeRect, "MilkCum.FluidAccessPumpBlockedByOpenTip".Translate());
                else if (!canControl) TooltipHandler.TipRegion(modeRect, "MilkCum.FluidAccessLockedNeedKeyholder".Translate());
                else if (!nano.IsHololocked) TooltipHandler.TipRegion(modeRect, "MilkCum.FluidAccessForcedNeedMasterLock".Translate());
                else if (!pumpOn) TooltipHandler.TipRegion(modeRect, "MilkCum.FluidAccessForcedNeedPumpOn".Translate());
            }
            else if (DrawStyledButton(modeRect, modeLab, forced ? BtnPurpleOnBg : BtnOnBg, forced ? BtnPurpleOnBorder : BtnOnBorder, forced ? BtnPurpleOnText : Color.white))
            {
                MilkCum.Milk.Permissions.AccessExecutor.TryDispatchPartControl(actor, producer, partLocked, () =>
                {
                    nano.SetGenitalPumpMode(forced ? NanoPumpMode.Basic : NanoPumpMode.Forced, byKeyholder: true);
                    InvalidateSnapshot();
                    NotifyStateChanged(producer);
                }, MilkCum.Milk.Data.UnifiedBodyPort.Genitals);
            }
            x += 58f;
            x = DrawAbsorbSwapButton(x, by, bh, genital: true, s);
            DrawCageSizeButton(box, x, by, bh, s);

        }
        else if (nano != null && focus == FluidAccessPartFocus.Anus)
        {
            bool partLocked = nano.AnusLocked;
            bool open = nano.OpenAnus;

            string lockLab = (partLocked ? "🔒 " : "🔓 ") + "MilkCum.FluidAccessLockNameAnus".Translate();
            Rect lockRect = new(x, by, 84f, bh);
            if (!nano.IsHololocked)
                DrawDisabledMasterLockButton(lockRect, lockLab);
            else if (DrawStyledButton(lockRect, lockLab, partLocked ? BtnLockOnBg : BtnBaseBg, partLocked ? BtnLockOnBorder : BtnBaseBorder, partLocked ? BtnLockOnText : BtnBaseText))
            {
                MilkCum.Milk.Permissions.AccessExecutor.TryDispatchPartControl(actor, producer, partLocked, () =>
                {
                    nano.SetAnusLocked(!nano.AnusLocked);
                    InvalidateSnapshot();
                    NotifyStateChanged(producer);
                }, MilkCum.Milk.Data.UnifiedBodyPort.Anus);
            }
            x += 88f;

            string openLab = open ? "MilkCum.FluidAccessOpenShortOn".Translate() : "MilkCum.FluidAccessOpenShortOff".Translate();
            Rect openRect = new(x, by, 64f, bh);
            if (DrawStyledButton(openRect, openLab, open ? BtnOnBg : BtnBaseBg, open ? BtnOnBorder : BtnBaseBorder, open ? Color.white : BtnBaseText))
            {
                bool nextOpen = !open;
                MilkCum.Milk.Permissions.AccessExecutor.TryDispatchPartControl(actor, producer, partLocked, () =>
                {
                    nano.SetOpening(anus: nextOpen, byKeyholder: true);
                    InvalidateSnapshot();
                    NotifyStateChanged(producer);
                }, MilkCum.Milk.Data.UnifiedBodyPort.Anus);
            }
            x += 68f;

            if (!open && NanoBodysuitUtility.PluggedDef != null && nano.BodyForm != NanoBodyForm.None)
            {
                string plugLab = nano.PlugWorn ? "MilkCum.NanoPlugRemoveBtn".Translate() : "MilkCum.NanoPlugWearBtn".Translate();
                if (DrawStyledButton(new Rect(x, by, 86f, bh), plugLab, nano.PlugWorn ? BtnOnBg : BtnBaseBg, nano.PlugWorn ? BtnOnBorder : BtnBaseBorder, nano.PlugWorn ? Color.white : BtnBaseText))
                {
                    bool nextWorn = !nano.PlugWorn;
                    MilkCum.Milk.Permissions.AccessExecutor.TryDispatchPartControl(actor, producer, partLocked, () =>
                    {
                        nano.SetPlugWorn(nextWorn, byKeyholder: true);
                        InvalidateSnapshot();
                        NotifyStateChanged(producer);
                    }, MilkCum.Milk.Data.UnifiedBodyPort.Anus);
                }
                x += 90f;
            }
        }
        else if (nano == null && focus == FluidAccessPartFocus.Breasts)
        {
            Apparel bp = StandaloneBreastPump(producer);
            var bpc = bp?.TryGetComp<Comp_PortableBreastPump>();
            if (bpc != null)
            {
                x = DrawDeviceSourceTag(x, by, bh, builtIn: false);
                x = DrawStandalonePumpButtons(x, by, bh, bpc.AutoPump, bpc.ForcedMode, bpc.IsLockedPump,
                    on => bpc.SetAutoPump(on), forced => bpc.SetForcedMode(forced), AccessGatePart.Breasts);
            }
            DrawAbsorbSwapButton(x, by, bh, genital: false);
        }
        else if (nano == null && IsGenitalsFocus(focus))
        {
            Apparel gp = StandaloneGenitalPump(producer);
            var gpc = gp?.TryGetComp<Comp_PortableGenitalPumpBase>();
            if (gpc != null)
            {
                x = DrawDeviceSourceTag(x, by, bh, builtIn: false);
                x = DrawStandalonePumpButtons(x, by, bh, gpc.AutoPump, gpc.ForcedMode, gpc.IsLockedPump,
                    on => gpc.SetAutoPump(on), forced => gpc.SetForcedMode(forced), AccessGatePart.Genitals);
            }
            x = DrawAbsorbSwapButton(x, by, bh, genital: true);
            DrawCageSizeButton(box, x, by, bh, s);
        }
        else if (focus == FluidAccessPartFocus.Bladder)
        {
            bool hasCath = CatheterUtility.TryGetActiveCatheter(producer, out bool valveOpen, out _, out _, out _);
            bool urethraOpen = nano != null && nano.OpenUrethra;
            bool partLocked = nano != null && nano.UrethraLocked;
            if (hasCath)
                x = DrawDeviceSourceTag(x, by, bh, builtIn: CatheterUtility.GetWornCatheterComp(producer) == null);
            if (nano != null)
            {
                string lockLab = (partLocked ? "🔒 " : "🔓 ") + "MilkCum.FluidAccessLockNameUrethra".Translate();
                Rect lockRect = new(x, by, 84f, bh);
                if (!nano.IsHololocked)
                    DrawDisabledMasterLockButton(lockRect, lockLab);
                else if (DrawStyledButton(lockRect, lockLab, partLocked ? BtnLockOnBg : BtnBaseBg, partLocked ? BtnLockOnBorder : BtnBaseBorder, partLocked ? BtnLockOnText : BtnBaseText))
                {
                    MilkCum.Milk.Permissions.AccessExecutor.TryDispatchPartControl(actor, producer, partLocked, () =>
                    {
                        nano.SetUrethraLocked(!nano.UrethraLocked);
                        InvalidateSnapshot();
                        NotifyStateChanged(producer);
                    }, MilkCum.Milk.Data.UnifiedBodyPort.Urethra);
                }
                x += 88f;

                string openLab = urethraOpen ? "MilkCum.FluidAccessOpenShortOn".Translate() : "MilkCum.FluidAccessOpenShortOff".Translate();
                Rect openRect = new(x, by, 64f, bh);
                if (DrawStyledButton(openRect, openLab, urethraOpen ? BtnOnBg : BtnBaseBg, urethraOpen ? BtnOnBorder : BtnBaseBorder, urethraOpen ? Color.white : BtnBaseText))
                {
                    bool nextOpen = !urethraOpen;
                    MilkCum.Milk.Permissions.AccessExecutor.TryDispatchPartControl(actor, producer, partLocked, () =>
                    {
                        nano.SetOpening(byKeyholder: true, urethra: nextOpen);
                        InvalidateSnapshot();
                        NotifyStateChanged(producer);
                    }, MilkCum.Milk.Data.UnifiedBodyPort.Urethra);
                }
                x += 68f;
            }
            if (hasCath && urethraOpen)
            {
                string hidden = "MilkCum.FluidAccessCathHiddenUrethraOpen".Translate();
                float hw = Mathf.Min(box.xMax - x - 6f, Text.CalcSize(hidden).x + 8f);
                GUI.color = DetailKeyColor;
                Widgets.Label(new Rect(x, by + 2f, hw, bh), hidden);
                GUI.color = Color.white;
                x += hw + 4f;
            }
            if (hasCath && !urethraOpen)
            {
                bool cathLocked = MilkCum.Milk.Permissions.BodyPortResolver.IsCatheterLocked(producer);
                if (DrawStyledButton(new Rect(x, by, 72f, bh),
                        valveOpen ? "MilkCum.CatheterValveOpenLabel".Translate() : "MilkCum.CatheterValveClosedLabel".Translate(),
                        valveOpen ? BtnOnBg : BtnBaseBg, valveOpen ? BtnOnBorder : BtnBaseBorder, valveOpen ? Color.white : BtnBaseText))
                {
                    bool nextValve = !valveOpen;
                    MilkCum.Milk.Permissions.AccessExecutor.TryDispatchPartControl(actor, producer, cathLocked, () =>
                    {
                        CatheterUtility.TrySetValve(producer, nextValve, byKeyholder: true);
                        InvalidateSnapshot();
                        NotifyStateChanged(producer);
                    }, MilkCum.Milk.Data.UnifiedBodyPort.Urethra);
                }
                x += 76f;
                if (LatexDualResonanceHelper.TryGetMutualPartner(producer, out var linkPartner, out _, out _) && linkPartner != null)
                {
                    bool paused = CatheterLinkUtility.IsAutoLinkPaused(producer);
                    Rect linkRect = new(x, by, 96f, bh);
                    string linkBtn = paused ? "MilkCum.CatheterLinkPaused".Translate() : "MilkCum.CatheterLinkToggle".Translate();
                    if (DrawStyledButton(linkRect, linkBtn, paused ? BtnBaseBg : BtnPurpleOnBg, paused ? BtnBaseBorder : BtnPurpleOnBorder, paused ? BtnBaseText : BtnPurpleOnText))
                    {
                        MilkCum.Milk.Permissions.AccessExecutor.TryDispatchPartControl(actor, producer, cathLocked, () =>
                        {
                            CatheterLinkUtility.SetAutoLinkPaused(producer, !paused);
                            InvalidateSnapshot();
                        }, MilkCum.Milk.Data.UnifiedBodyPort.Urethra);
                    }
                    TooltipHandler.TipRegion(linkRect, "MilkCum.CatheterLinkToggleTip".Translate());
                    x += 100f;
                }
            }
        }

        Text.Font = GameFont.Small;
        return y + box.height;
    }

    static bool DrawStyledButton(Rect r, string label, Color bg, Color border, Color textColor, bool enabled = true)
    {
        bool hovered = enabled && Mouse.IsOver(r);
        Color drawBg = hovered ? new Color(Mathf.Min(1f, bg.r + 0.08f), Mathf.Min(1f, bg.g + 0.08f), Mathf.Min(1f, bg.b + 0.08f), bg.a) : bg;
        Color drawBorder = hovered ? ColActiveBorder : border;
        DrawColoredBox(r, drawBg, drawBorder);
        Color oldC = GUI.color;
        TextAnchor oldA = Text.Anchor;
        GameFont oldF = Text.Font;
        Text.Font = GameFont.Tiny;
        Text.Anchor = TextAnchor.MiddleCenter;
        GUI.color = textColor;
        Widgets.Label(r, label ?? "");
        GUI.color = oldC;
        Text.Anchor = oldA;
        Text.Font = oldF;
        if (!enabled) return false;
        return Widgets.ButtonInvisible(r);
    }

    float DrawDeviceSourceTag(float x, float by, float bh, bool builtIn)
    {
        string lab = builtIn ? "MilkCum.FluidAccessDeviceBuiltIn".Translate() : "MilkCum.FluidAccessDeviceStandalone".Translate();
        float w = Text.CalcSize(lab).x + 8f;
        Text.Font = GameFont.Tiny;
        GUI.color = DetailKeyColor;
        Text.Anchor = TextAnchor.MiddleLeft;
        Widgets.Label(new Rect(x, by, w, bh), lab);
        GUI.color = Color.white;
        Text.Anchor = TextAnchor.UpperLeft;
        return x + w + 4f;
    }

    float DrawBladderDestLabel(Rect bar, float x, float by, float bh)
    {
        ResolveBladderDest(out string lab, out bool clickBag, out Pawn linkPartner);
        float w = Mathf.Min(Mathf.Max(40f, bar.xMax - x - 6f), Text.CalcSize(lab).x + 10f);
        Rect r = new(x, by, w, bh);
        DrawBladderDestLabelInRect(r);
        return x + w + 4f;
    }

    bool DrawBladderDestLabelInRect(Rect r)
    {
        ResolveBladderDest(out string lab, out bool clickBag, out Pawn linkPartner);
        Text.Font = GameFont.Tiny;
        GUI.color = clickBag || linkPartner != null ? DetailBlue : DetailKeyColor;
        Text.Anchor = TextAnchor.MiddleLeft;
        Widgets.Label(r, lab);
        GUI.color = Color.white;
        Text.Anchor = TextAnchor.UpperLeft;
        if (clickBag && Widgets.ButtonInvisible(r))
        {
            bagCardHighlightUntilTick = (Find.TickManager?.TicksGame ?? 0) + 180;
            SoundDefOf.Click.PlayOneShotOnCamera();
            return true;
        }
        if (linkPartner != null && Widgets.ButtonInvisible(r))
        {
            Find.WindowStack.Add(new Window_ProducerRestrictions(linkPartner, actor));
            SoundDefOf.Click.PlayOneShotOnCamera();
            return true;
        }
        return false;
    }

    void ResolveBladderDest(out string lab, out bool clickBag, out Pawn linkPartner)
    {
        clickBag = false;
        linkPartner = null;
        bool highInfuse = CatheterUtility.IsFlowPathActive(producer, out var hang) && hang == BagHangPosition.HighInfuse;
        if (!highInfuse && CatheterLinkUtility.TryGetActiveLink(producer, out linkPartner) && linkPartner != null)
        {
            lab = "MilkCum.FluidAccessDestLink".Translate(linkPartner.LabelShort);
            return;
        }
        linkPartner = null;
        if (CatheterUtility.IsFlowPathActive(producer, out hang) && hang == BagHangPosition.LowDrain)
        {
            lab = "MilkCum.FluidAccessDestBag".Translate();
            clickBag = true;
            return;
        }
        if (highInfuse)
        {
            lab = "MilkCum.FluidAccessDestHighInfuse".Translate();
            return;
        }
        if (FluidInfusionUtility.IsChamberSealed(producer, FluidInfusionChamber.Bladder))
        {
            lab = "MilkCum.FluidAccessChamberSealed".Translate();
            return;
        }
        lab = "MilkCum.FluidAccessDestLeak".Translate();
    }

    bool DrawSterileBagOnWearStrip(Rect card, FluidAccessSnapshot s)
    {
        bool hung = HasSterileBagHung(out Thing bag);
        const bool locked = false;
        AccessGatePart bagPart = SterileBagAccessPart();
        Text.Font = GameFont.Tiny;
        if (!hung)
        {
            bool allowBagAttach = GameComponent_AnalSterileBag.HasInterface(producer)
                || CatheterUtility.TryGetActiveCatheter(producer, out _, out _, out _, out _)
                || Comp_PortableBreastPump.GetWornBreastPump(producer) != null
                || Comp_PortableGenitalPumpBase.GetWornGenitalPump(producer, lockedOnly: false) != null
                || (s.Nano != null && s.Nano.BodyForm != NanoBodyForm.None);
            if (!allowBagAttach)
                return false;
            Rect hangBtn = new(card.xMax - 76f, card.y + 3f, 70f, card.height - 6f);
            if (DrawStyledButton(hangBtn, "MilkCum.FluidAccessBagHangShort".Translate(), BtnBaseBg, BtnBaseBorder, BtnBaseText))
            {
                MilkCum.Milk.Permissions.AccessExecutor.TryDispatchPartControl(actor, producer, locked, () =>
                {
                    if (!TryHangSterileBagFromUi(out string fail))
                        Messages.Message(fail ?? "MilkCum.SterileBagNeedCatheter".Translate(), producer, MessageTypeDefOf.RejectInput, false);
                    InvalidateSnapshot();
                    NotifyStateChanged(producer);
                }, MilkCum.Milk.Permissions.BodyPortResolver.FromLegacyPart(bagPart));
                return true;
            }
            return Mouse.IsOver(hangBtn) || Mouse.IsOver(new Rect(card.xMax - 168f, card.y, 168f, card.height));
        }

        Comp_SterileBag bagComp = bag?.TryGetComp<Comp_SterileBag>();
        string cap = bagComp == null
            ? "-"
            : "MilkCum.FluidAccessBagCapacity".Translate(bagComp.Amount.ToString("0.##"), bagComp.Capacity.ToString("0.##"));
        string fluids = bagComp == null || bagComp.IsEmpty
            ? "MilkCum.SterileBagEmpty".Translate()
            : bagComp.CompInspectStringExtra().Split('\n')[0];
        string producerLab = bagComp?.SourceProducer != null
            ? "MilkCum.SterileBagProducer".Translate(bagComp.SourceProducer.LabelShort)
            : "MilkCum.FluidAccessBagNoProducer".Translate();
        float textRight = canSwapPreview(bagComp) ? 260f : 180f;
        Widgets.Label(new Rect(card.x + 8f, card.y + 24f, card.width - textRight, 18f), cap + " · " + fluids);
        Widgets.Label(new Rect(card.x + 8f, card.y + 42f, card.width - textRight, 18f), producerLab);
        if (!HasSterileBagInputSource())
        {
            string noInText = "MilkCum.FluidAccessBagNoInput".Translate();
            float noInW = Mathf.Min(card.width - 16f, Mathf.Max(160f, Text.CalcSize(noInText).x + 6f));
            GUI.color = DetailGold;
            Widgets.Label(new Rect(card.xMax - noInW - 8f, card.y + 42f, noInW, 18f), noInText);
            GUI.color = Color.white;
        }

        bool hangClicked = false;
        bool canHang = CatheterUtility.TryGetActiveCatheter(producer, out _, out _, out _, out var curHang)
                       && !CatheterUtility.IsBuiltInHiddenByOpenUrethra(producer);
        Rect hangRect = new(card.xMax - 168f, card.y + 8f, 78f, 24f);
        if (canHang)
        {
            string hangLab = curHang == BagHangPosition.None
                ? "MilkCum.FluidAccessHangUnset".Translate()
                : Comp_Catheter.HangLabel(curHang);
            bool hangOn = curHang != BagHangPosition.None;
            if (DrawStyledButton(hangRect, hangLab, hangOn ? BtnOnBg : BtnBaseBg, hangOn ? BtnOnBorder : BtnBaseBorder, hangOn ? Color.white : BtnBaseText))
            {
                hangClicked = true;
                BagHangPosition nextHang = curHang switch
                {
                    BagHangPosition.None => BagHangPosition.LowDrain,
                    BagHangPosition.LowDrain => BagHangPosition.HighInfuse,
                    _ => BagHangPosition.LowDrain
                };
                MilkCum.Milk.Permissions.AccessExecutor.TryDispatchPartControl(actor, producer, locked, () =>
                {
                    if (!CatheterUtility.TrySetHang(producer, nextHang, byKeyholder: true))
                        Messages.Message("MilkCum.SterileBagNeedCatheter".Translate(), producer, MessageTypeDefOf.RejectInput, false);
                    InvalidateSnapshot();
                    NotifyStateChanged(producer);
                }, MilkCum.Milk.Permissions.BodyPortResolver.FromLegacyPart(bagPart));
            }
        }
        bool canSwap = bagComp != null && bagComp.Fill01 >= 0.80f && FindEmptySterileBag(producer, actor) != null;
        Rect swapRect = new(Mathf.Max(card.x + 8f, card.xMax - 248f), card.y + 8f, 76f, 24f);
        bool swapClicked = false;
        if (canSwap)
        {
            swapClicked = DrawStyledButton(swapRect, "MilkCum.FluidAccessBagSwapEmpty".Translate(), BtnOnBg, BtnOnBorder, Color.white);
            if (swapClicked)
            {
                MilkCum.Milk.Permissions.AccessExecutor.TryDispatchPartControl(actor, producer, locked, () =>
                {
                    TrySwapEmptySterileBag(s);
                }, MilkCum.Milk.Permissions.BodyPortResolver.FromLegacyPart(bagPart));
            }
        }
        Rect detachRect = new(Mathf.Max(card.x + 8f, card.xMax - 80f), card.y + 8f, 76f, 24f);
        bool detachClicked = DrawStyledButton(detachRect, "MilkCum.FluidAccessBagDetachShort".Translate(), BtnPurpleOnBg, BtnPurpleOnBorder, BtnPurpleOnText);
        if (detachClicked)
        {
            MilkCum.Milk.Permissions.AccessExecutor.TryDispatchPartControl(actor, producer, locked, () =>
            {
                Thing detached = CatheterUtility.TryDetachBag(producer, byKeyholder: true);
                Comp_NanoBodysuit nano = s.Nano;
                if (detached == null && nano?.AttachedSterileBag != null)
                    detached = nano.DetachSterileBag();
                if (detached == null && bag != null)
                    detached = bag;
                if (detached != null)
                {
                    if (CatheterUtility.TryGetActiveCatheter(producer, out _, out _, out _, out _)
                        || (nano != null && nano.HasBuiltInCatheter))
                        CatheterUtility.MoveBagToWearerInventory(producer, detached, dropNearIfFull: true);
                    else if (producer.inventory?.innerContainer != null && producer.inventory.innerContainer.Contains(detached))
                    {
                        producer.inventory.innerContainer.Remove(detached);
                        if (producer.MapHeld != null)
                            GenPlace.TryPlaceThing(detached, producer.PositionHeld, producer.MapHeld, ThingPlaceMode.Near);
                    }
                    else
                        CatheterUtility.MoveBagToWearerInventory(producer, detached, dropNearIfFull: true);
                }
                InvalidateSnapshot();
                NotifyStateChanged(producer);
            }, MilkCum.Milk.Permissions.BodyPortResolver.FromLegacyPart(bagPart));
        }

        DrawBagFillBar(card, bagComp);
        Text.Font = GameFont.Small;
        Rect bagInfo = new(card.x + 8f, card.y + 24f, card.width - 16f, card.height - 26f);
        return hangClicked || detachClicked || swapClicked || Mouse.IsOver(hangRect) || Mouse.IsOver(detachRect) || (canSwap && Mouse.IsOver(swapRect)) || Mouse.IsOver(bagInfo);
    }

    void DrawPartFillBar(Rect card, FluidAccessPartFocus part)
    {
        float fill = 0f;
        Color col = Comp_SterileBag.ColorFor(InfusedFluidKind.Milk);
        if (part == FluidAccessPartFocus.Breasts)
        {
            var milk = producer?.CompMilkCumMilkable();
            if (milk != null && milk.maxFullness > 0.01f)
                fill = Mathf.Clamp01(milk.Fullness / milk.maxFullness);
            col = Comp_SterileBag.ColorFor(InfusedFluidKind.Milk);
        }
        else if (part == FluidAccessPartFocus.GenitalsSemen)
        {
            fill = GenitalFluidFill01(producer);
            col = Comp_SterileBag.ColorFor(InfusedFluidKind.Cum);
        }
        else if (part == FluidAccessPartFocus.Anus)
        {
            var anus = FluidInfusionUtility.TryGet(producer, FluidInfusionChamber.Anus);
            fill = Mathf.Clamp01(anus?.parent?.Severity ?? 0f);
            col = Comp_SterileBag.ColorFor(InfusedFluidKind.Cum);
        }
        else if (part == FluidAccessPartFocus.GenitalsVagina)
        {
            var womb = FluidInfusionUtility.TryGet(producer, FluidInfusionChamber.Womb);
            fill = Mathf.Clamp01(womb?.parent?.Severity ?? 0f);
            col = Comp_SterileBag.ColorFor(InfusedFluidKind.GirlCum);
        }
        else if (part == FluidAccessPartFocus.Bladder)
        {
            var bladder = FluidInfusionUtility.TryGet(producer, FluidInfusionChamber.Bladder);
            fill = Mathf.Clamp01(bladder?.parent?.Severity ?? 0f);
            fill = Mathf.Max(fill, MilkCum.Compat.DubsBadHygieneCompat.GetBladderNeed01(producer));
            col = Comp_SterileBag.ColorFor(InfusedFluidKind.Urine);
        }
        if (fill >= 0.80f) col = new Color(0.92f, 0.42f, 0.28f);
        Rect bar = new(card.x + 1f, card.yMax - 4f, card.width - 2f, 3f);
        Widgets.DrawBoxSolid(bar, new Color(0.08f, 0.09f, 0.11f, 0.9f));
        if (fill > 0.001f)
            Widgets.DrawBoxSolid(new Rect(bar.x, bar.y, bar.width * fill, bar.height), col);
    }

    void DrawBagFillBar(Rect card, Comp_SterileBag bag)
    {
        Rect bar = new(card.x + 1f, card.yMax - 4f, card.width - 2f, 3f);
        Widgets.DrawBoxSolid(bar, new Color(0.08f, 0.09f, 0.11f, 0.9f));
        if (bag == null || bag.IsEmpty) return;
        float x = bar.x;
        var entries = bag.EntriesForProducerPurge;
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (e == null || e.amount <= 0.0001f) continue;
            float w = bar.width * Mathf.Clamp01(e.amount / bag.Capacity);
            Color col = Comp_SterileBag.ColorFor(e.kind);
            Widgets.DrawBoxSolid(new Rect(x, bar.y, w, bar.height), col);
            x += w;
        }
        if (bag.Fill01 >= 0.80f)
            Widgets.DrawBoxSolid(new Rect(bar.x, bar.y - 1f, bar.width, 1f), new Color(0.92f, 0.42f, 0.28f));
    }

    static float GenitalFluidFill01(Pawn pawn) => Cumpilation.Common.PartUtility.PenisFluidFill01(pawn);

    bool canSwapPreview(Comp_SterileBag bagComp)
        => bagComp != null && bagComp.Fill01 >= 0.80f && FindEmptySterileBag(producer, actor) != null;

    static Thing FindEmptySterileBag(Pawn pawn, Pawn actor)
    {
        Thing found = FindEmptyBagIn(pawn?.inventory?.innerContainer);
        if (found != null) return found;
        if (actor != null && actor != pawn)
        {
            found = FindEmptyBagIn(actor.inventory?.innerContainer);
            if (found != null) return found;
        }
        Map map = pawn?.MapHeld;
        if (map == null || MilkCumDefOf.MilkCum_SterileBag == null) return null;
        foreach (Thing t in map.listerThings.ThingsOfDef(MilkCumDefOf.MilkCum_SterileBag))
        {
            Comp_SterileBag bag = t?.TryGetComp<Comp_SterileBag>();
            if (t != null && t.Spawned && bag != null && bag.IsEmpty
                && t.Position.DistanceTo(pawn.PositionHeld) <= 12f)
                return t;
        }
        return null;
    }

    static Thing FindEmptyBagIn(ThingOwner container)
    {
        if (container == null) return null;
        for (int i = 0; i < container.Count; i++)
        {
            Comp_SterileBag bag = container[i]?.TryGetComp<Comp_SterileBag>();
            if (bag != null && bag.IsEmpty) return container[i];
        }
        return null;
    }

    void TrySwapEmptySterileBag(FluidAccessSnapshot s)
    {
        Thing empty = FindEmptySterileBag(producer, actor);
        if (empty == null)
        {
            Messages.Message("MilkCum.SterileBagNoneAvailable".Translate(), producer, MessageTypeDefOf.RejectInput, false);
            return;
        }
        HasSterileBagHung(out Thing hungBag);
        Thing detached = CatheterUtility.TryDetachBag(producer, byKeyholder: true);
        Comp_NanoBodysuit nano = s.Nano;
        if (detached == null && nano?.AttachedSterileBag != null)
            detached = nano.DetachSterileBag();
        if (detached == null && hungBag != null)
            detached = hungBag;
        if (detached != null)
        {
            if (CatheterUtility.TryGetActiveCatheter(producer, out _, out _, out _, out _)
                || (nano != null && nano.HasBuiltInCatheter))
                CatheterUtility.MoveBagToWearerInventory(producer, detached, dropNearIfFull: true);
            else if (producer.inventory?.innerContainer != null && producer.inventory.innerContainer.Contains(detached))
            {
                producer.inventory.innerContainer.Remove(detached);
                if (producer.MapHeld != null)
                    GenPlace.TryPlaceThing(detached, producer.PositionHeld, producer.MapHeld, ThingPlaceMode.Near);
            }
            else
                CatheterUtility.MoveBagToWearerInventory(producer, detached, dropNearIfFull: true);
        }
        if (!CatheterUtility.TryAttachBag(producer, empty, byKeyholder: true, out string fail))
            Messages.Message(fail ?? "MilkCum.SterileBagNeedCatheter".Translate(), producer, MessageTypeDefOf.RejectInput, false);
        InvalidateSnapshot();
        NotifyStateChanged(producer);
    }

    bool HasSterileBagInputSource()
    {
        if (CatheterUtility.TryGetActiveCatheter(producer, out _, out _, out _, out _)
            && !CatheterUtility.IsBuiltInHiddenByOpenUrethra(producer))
            return true;
        if (Comp_PortableBreastPump.GetWornBreastPump(producer) != null) return true;
        if (Comp_PortableGenitalPumpBase.GetWornGenitalPump(producer) != null) return true;
        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(producer);
        return nano != null && nano.BodyForm != NanoBodyForm.None;
    }

    AccessGatePart SterileBagAccessPart()
    {
        if (CatheterUtility.TryGetActiveCatheter(producer, out _, out _, out _, out _))
            return AccessGatePart.Urethra;
        if (StandaloneBreastPump(producer) != null) return AccessGatePart.Breasts;
        if (StandaloneGenitalPump(producer) != null) return AccessGatePart.Genitals;
        return AccessGatePart.Urethra;
    }

    float DrawStandalonePumpButtons(float x, float by, float bh, bool pumpOn, bool forced, bool locked,
        Action<bool> setOn, Action<bool> setForced, AccessGatePart part)
    {
        // 独立上锁便携泵仅实体匹配 Holokey 可开关/切档，远程产主不可直接控制。
        Apparel pumpApp = part == AccessGatePart.Breasts ? StandaloneBreastPump(producer) : StandaloneGenitalPump(producer);
        bool canOperate = !locked || (actor != null && RjwBondageHelper.HasMatchingPhysicalHolokey(actor, pumpApp));
        string needKeyTip = "MilkCum.PortablePumpNeedKeyOperator".Translate();

        string pumpLab = pumpOn ? "MilkCum.FluidAccessBreastPumpToOff".Translate() : "MilkCum.FluidAccessBreastPumpToOn".Translate();
        Rect pumpRect = new(x, by, 68f, bh);
        if (!canOperate)
        {
            DrawStyledButton(pumpRect, pumpLab, new Color(0.14f, 0.16f, 0.19f, 0.6f), BtnBaseBorder, DetailKeyColor, enabled: false);
            TooltipHandler.TipRegion(pumpRect, needKeyTip);
        }
        else if (DrawStyledButton(pumpRect, pumpLab, pumpOn ? BtnOnBg : BtnBaseBg, pumpOn ? BtnOnBorder : BtnBaseBorder, pumpOn ? Color.white : BtnBaseText))
        {
            setOn(!pumpOn);
            InvalidateSnapshot();
            NotifyStateChanged(producer);
        }
        x += 72f;
        string modeLab = forced ? "MilkCum.FluidAccessPumpForced".Translate() : "MilkCum.FluidAccessPumpBasic".Translate();
        Rect modeRect = new(x, by, 54f, bh);
        bool modeEnabled = pumpOn && locked && canOperate;
        if (!modeEnabled)
        {
            DrawStyledButton(modeRect, modeLab, new Color(0.14f, 0.16f, 0.19f, 0.6f), BtnBaseBorder, DetailKeyColor, enabled: false);
            if (pumpOn && locked && !canOperate)
                TooltipHandler.TipRegion(modeRect, needKeyTip);
            else if (!pumpOn)
                TooltipHandler.TipRegion(modeRect, "MilkCum.FluidAccessPumpModeOffTip".Translate());
            else if (!locked)
                TooltipHandler.TipRegion(modeRect, "MilkCum.FluidAccessPumpModeUnlockedTip".Translate());
        }
        else if (DrawStyledButton(modeRect, modeLab, forced ? BtnPurpleOnBg : BtnOnBg, forced ? BtnPurpleOnBorder : BtnOnBorder, forced ? BtnPurpleOnText : Color.white))
        {
            bool nextForced = !forced;
            if (nextForced) setOn(true);
            setForced(nextForced);
            InvalidateSnapshot();
            NotifyStateChanged(producer);
        }
        x += 58f;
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
        bool pumpOnlyHang = !CatheterUtility.TryGetActiveCatheter(producer, out _, out _, out _, out _)
            && (StandaloneBreastPump(producer) != null || StandaloneGenitalPump(producer) != null);
        if (pumpOnlyHang && producer.inventory?.innerContainer != null)
        {
            for (int i = 0; i < producer.inventory.innerContainer.Count; i++)
            {
                Thing t = producer.inventory.innerContainer[i];
                if (t?.TryGetComp<Comp_SterileBag>() == null) continue;
                bag = t;
                return true;
            }
        }
        return false;
    }

    bool TryHangSterileBagFromUi(out string fail)
    {
        fail = null;
        if (HasSterileBagHung(out _))
        {
            fail = "MilkCum.SterileBagAlreadyAttached".Translate();
            return false;
        }
        Thing bag = FindSterileBagForHang(producer, actor);
        if (bag == null)
        {
            fail = "MilkCum.SterileBagNoneAvailable".Translate();
            return false;
        }
        return CatheterUtility.TryAttachBag(producer, bag, byKeyholder: true, out fail);
    }

    static Thing FindSterileBagForHang(Pawn pawn, Pawn actor = null)
    {
        if (pawn == null) return null;
        ThingDef bagDef = MilkCumDefOf.MilkCum_SterileBag;
        if (bagDef == null) return null;
        if (pawn.inventory?.innerContainer != null)
        {
            for (int i = 0; i < pawn.inventory.innerContainer.Count; i++)
            {
                Thing t = pawn.inventory.innerContainer[i];
                if (t != null && t.def == bagDef) return t;
            }
        }
        if (actor != null && actor != pawn && actor.inventory?.innerContainer != null)
        {
            for (int i = 0; i < actor.inventory.innerContainer.Count; i++)
            {
                Thing t = actor.inventory.innerContainer[i];
                if (t != null && t.def == bagDef) return t;
            }
        }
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

    // === 辅助方法 ===
    static void DrawDisabledMasterLockButton(Rect r, string label)
    {
        DrawStyledButton(r, label, new Color(0.14f, 0.16f, 0.19f, 0.6f), BtnBaseBorder, DetailKeyColor, enabled: false);
        TooltipHandler.TipRegion(r, "MilkCum.PartLockNeedsMasterLock".Translate());
    }

    void ApplyWearChange(bool controlLocked, Action change, MilkCum.Milk.Data.UnifiedBodyPort port = MilkCum.Milk.Data.UnifiedBodyPort.None)
    {
        MilkCum.Milk.Permissions.AccessExecutor.TryDispatchPartControl(actor, producer, controlLocked, () =>
        {
            change();
            InvalidateSnapshot();
            NotifyStateChanged(producer);
        }, port);
    }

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
            if (DrawStyledButton(r, (on ? "✓ " : "") + items[i].label,
                    on ? BtnOnBg : BtnBaseBg,
                    on ? BtnOnBorder : BtnBaseBorder,
                    enabled ? (on ? Color.white : BtnBaseText) : DetailKeyColor,
                    enabled))
            {
                items[i].action();
            }
        }
        return y + 23f;
    }

    string DetailHealthPerm(FluidAccessSnapshot s) => focus switch
    {
        FluidAccessPartFocus.Breasts => s.BreastHealthPermanent,
        FluidAccessPartFocus.GenitalsSemen => s.GenitalSemenHealthPermanent,
        FluidAccessPartFocus.GenitalsVagina => s.GenitalVaginaHealthPermanent,
        FluidAccessPartFocus.Genitals => s.GenitalHealthPermanent,
        FluidAccessPartFocus.Bladder => s.BladderHealthPermanent,
        FluidAccessPartFocus.Anus => s.AnusHealthPermanent,
        _ => null
    };

    string DetailHealthTemp(FluidAccessSnapshot s) => focus switch
    {
        FluidAccessPartFocus.Breasts => s.BreastHealthTemp,
        FluidAccessPartFocus.GenitalsSemen => s.GenitalSemenHealthTemp,
        FluidAccessPartFocus.GenitalsVagina => s.GenitalVaginaHealthTemp,
        FluidAccessPartFocus.Genitals => s.GenitalHealthTemp,
        FluidAccessPartFocus.Bladder => s.BladderHealthTemp,
        FluidAccessPartFocus.Anus => s.AnusHealthTemp,
        _ => null
    };

    string DetailLockBlock(FluidAccessSnapshot s) => focus switch
    {
        FluidAccessPartFocus.Breasts => s.BreastLockBlock,
        FluidAccessPartFocus.Genitals or FluidAccessPartFocus.GenitalsSemen or FluidAccessPartFocus.GenitalsVagina => s.GenitalLockBlock,
        FluidAccessPartFocus.Bladder => s.BladderLockBlock,
        FluidAccessPartFocus.Anus => s.AnusLockBlock,
        _ => null
    };

    string DetailDeviceBlock(FluidAccessSnapshot s) => focus switch
    {
        FluidAccessPartFocus.Breasts => s.BreastDeviceBlock,
        FluidAccessPartFocus.Genitals or FluidAccessPartFocus.GenitalsSemen or FluidAccessPartFocus.GenitalsVagina => s.GenitalDeviceBlock,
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
            FluidAccessPartFocus.Genitals or FluidAccessPartFocus.GenitalsSemen or FluidAccessPartFocus.GenitalsVagina => nano != null,
            FluidAccessPartFocus.Anus => nano != null,
            FluidAccessPartFocus.Bladder => nano != null || CatheterUtility.GetWornCatheterComp(producer) != null,
            _ => false
        };
        if (focus == FluidAccessPartFocus.Breasts && StandaloneBreastPump(producer) != null) visible = true;
        if (IsGenitalsFocus(focus) && StandaloneGenitalPump(producer) != null) visible = true;
        if (focus == FluidAccessPartFocus.Breasts && FindAbsorbApparel(genital: false) != null) visible = true;
        if (IsGenitalsFocus(focus) && FindAbsorbApparel(genital: true) != null) visible = true;
        if ((focus == FluidAccessPartFocus.GenitalsSemen || focus == FluidAccessPartFocus.Genitals) && s.HasPenis && FindWornCage() != null) visible = true;
        return visible;
    }

    bool PartControlBarNeedsSecondRow(FluidAccessSnapshot s)
    {
        if (focus == FluidAccessPartFocus.Breasts && FindAbsorbApparel(genital: false) != null) return true;
        bool hasCage = (focus == FluidAccessPartFocus.GenitalsSemen || focus == FluidAccessPartFocus.Genitals)
            && s != null && s.HasPenis && FindWornCage() != null;
        if (IsGenitalsFocus(focus) && (FindAbsorbApparel(genital: true) != null || hasCage))
            return true;
        return false;
    }

    Apparel FindAbsorbApparel(bool genital)
    {
        if (producer?.apparel?.WornApparel == null) return null;
        for (int i = 0; i < producer.apparel.WornApparel.Count; i++)
        {
            Apparel ap = producer.apparel.WornApparel[i];
            Comp_ApparelFluidAbsorb absorb = ap?.TryGetComp<Comp_ApparelFluidAbsorb>();
            if (absorb == null) continue;
            if (genital ? absorb.AbsorbsGenital : absorb.AbsorbsMilk) return ap;
        }
        return null;
    }

    Apparel FindWornCage()
    {
        if (producer?.apparel?.WornApparel == null) return null;
        for (int i = 0; i < producer.apparel.WornApparel.Count; i++)
        {
            Apparel ap = producer.apparel.WornApparel[i];
            if (ap?.TryGetComp<Comp_ChastityCageSize>() != null) return ap;
        }
        return null;
    }

    Apparel FindWornChastityBelt()
    {
        if (producer?.apparel?.WornApparel == null) return null;
        for (int i = 0; i < producer.apparel.WornApparel.Count; i++)
        {
            Apparel ap = producer.apparel.WornApparel[i];
            string n = ap?.def?.defName;
            if (n == "ChastityBelt" || n == "ChastityBeltO") return ap;
        }
        return null;
    }

    Apparel FindWornExternalAnalPlug()
    {
        if (producer?.apparel?.WornApparel == null) return null;
        for (int i = 0; i < producer.apparel.WornApparel.Count; i++)
        {
            Apparel ap = producer.apparel.WornApparel[i];
            if (ap?.def is rjwex.anal_plug_def) return ap;
            if (ap?.TryGetComp<Cumpilation.Leaking.Comp_SealCum>() != null) return ap;
        }
        return null;
    }

    Apparel FindWornApparelDef(string defName)
    {
        if (producer?.apparel?.WornApparel == null || defName.NullOrEmpty()) return null;
        for (int i = 0; i < producer.apparel.WornApparel.Count; i++)
        {
            Apparel ap = producer.apparel.WornApparel[i];
            if (ap?.def?.defName == defName) return ap;
        }
        return null;
    }

    float DrawAbsorbSwapButton(float x, float by, float bh, bool genital, FluidAccessSnapshot s = null)
    {
        Apparel ap = FindAbsorbApparel(genital);
        Comp_ApparelFluidAbsorb absorb = ap?.TryGetComp<Comp_ApparelFluidAbsorb>();
        if (absorb == null) return x;
        bool ready = absorb.FillRatio >= 0.75f;
        string lab = genital ? "MilkCum.AbsorbSwapUnderwear".Translate() : "MilkCum.AbsorbSwapPad".Translate();
        float rowY = PartControlBarNeedsSecondRow(s) ? by + 28f : by;
        Rect r = new(x, rowY, 96f, bh);
        if (!ready)
        {
            DrawStyledButton(r, lab, new Color(0.14f, 0.16f, 0.19f, 0.6f), BtnBaseBorder, DetailKeyColor, enabled: false);
            TooltipHandler.TipRegion(r, (genital ? "MilkCum.AbsorbSwapUnderwearDesc" : "MilkCum.AbsorbSwapPadDesc").Translate(absorb.FillRatio.ToStringPercent()));
        }
        else if (DrawStyledButton(r, lab, BtnOnBg, BtnOnBorder, Color.white))
        {
            absorb.ClearStored();
            RealisticOverflowWetHelper.OnPadSwap(ap.Wearer);
            InvalidateSnapshot();
            NotifyStateChanged(producer);
        }
        return x + 100f;
    }

    float DrawCageSizeButton(Rect box, float x, float by, float bh, FluidAccessSnapshot s)
    {
        if (!s.HasPenis) return x;
        Apparel cage = FindWornCage();
        Comp_ChastityCageSize sizeComp = cage?.TryGetComp<Comp_ChastityCageSize>();
        if (sizeComp == null) return x;
        bool locked = Comp_LockableApparel.IsLockedApparel(cage);
        bool canKey = !locked || Comp_ChastityCageSize.AnyAccessibleKey(cage, actor);
        string lab = "MilkCum.ChastityCage.SizeGizmo".Translate(Comp_ChastityCageSize.SizeLabel(sizeComp.Size));
        float rowY = PartControlBarNeedsSecondRow(s) ? by + 28f : by;
        Rect r = new(x, rowY, 110f, bh);
        if (!canKey)
        {
            DrawStyledButton(r, lab, new Color(0.14f, 0.16f, 0.19f, 0.6f), BtnBaseBorder, DetailKeyColor, enabled: false);
            TooltipHandler.TipRegion(r, "MilkCum.ChastityCage.NeedKey".Translate());
        }
        else if (DrawStyledButton(r, lab, BtnBaseBg, BtnBaseBorder, BtnBaseText))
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
        TooltipHandler.TipRegion(r, "MilkCum.ChastityCage.SizeGizmoDesc".Translate());
        return x + 114f;
    }

    struct DetailRow
    {
        public string Key;
        public string Sep;
        public string Value;
        public bool Header;
        public Color HeaderColor;
    }

    static List<DetailRow> BuildDetailRows(string permanent, string temporary, bool healthLabels)
    {
        var rows = new List<DetailRow>();
        if (healthLabels)
            rows.Add(new DetailRow { Header = true, Value = "MilkCum.FluidAccessHealthPermanent".Translate(), HeaderColor = DetailGreen });
        AddDetailLines(rows, permanent.NullOrEmpty() ? "-" : permanent);
        if (!temporary.NullOrEmpty())
        {
            if (healthLabels)
                rows.Add(new DetailRow { Header = true, Value = "MilkCum.FluidAccessHealthTemp".Translate(), HeaderColor = DetailPurple });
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
                rows.Add(new DetailRow { Header = true, Value = line, HeaderColor = DetailGreen });
                continue;
            }
            int idx = line.IndexOf('：');
            int idxEn = line.IndexOf(": ", StringComparison.Ordinal);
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
            if (text.IndexOf(words[i], StringComparison.OrdinalIgnoreCase) >= 0) return true;
        return false;
    }

    static bool HasWholeWord(string text, string word)
    {
        if (text.NullOrEmpty() || word.NullOrEmpty()) return false;
        int start = 0;
        while (start <= text.Length - word.Length)
        {
            int idx = text.IndexOf(word, start, StringComparison.OrdinalIgnoreCase);
            if (idx < 0) return false;
            bool leftOk = idx == 0 || !char.IsLetterOrDigit(text[idx - 1]);
            int end = idx + word.Length;
            bool rightOk = end >= text.Length || !char.IsLetterOrDigit(text[end]);
            if (leftOk && rightOk) return true;
            start = idx + 1;
        }
        return false;
    }

    static Color DetailValueColor(string key, string value)
    {
        if (HasAny(key, "余量已占", "暂停原因", "Remainder occupied", "Pause reason") || HasAny(value, "渗漏", "未密封", "Leaking", "Unsealed"))
            return DetailRed;
        if (HasAny(key, "对连对象", "Linked partner", "共鸣", "Resonance") || HasAny(value, "互联", "对连", "Interconnect", "Linked"))
            return DetailPurple;
        if (HasAny(key, "档位", "当前作业", "奶流速", "Mode", "Current job", "Milk flow", "三腔室", "Chambers") || HasAny(value, "电动挤奶泵", "electric milking", "涨奶", "Engorged", "撑大"))
            return DetailGold;
        if (HasAny(value, "未锁住", "Unlocked", "可脱卸", "已密封", "Sealed"))
            return DetailGreen;
        if (HasAny(value, "已锁住", "锁定", "未开启", "未激活", "已拦截", "未开口", "未接入", "已取下", "关闭", "封住", "封堵", "已暂停",
                "Locked", "Closed", "Inactive", "Blocked", "Not connected", "Paused", "Plugged"))
            return DetailOrange;
        if (HasAny(key, "部位锁定", "Part locked") && value.Trim() == "是")
            return DetailOrange;
        if (HasAny(value, "已开口", "可接触", "正常", "运行中", "已激活", "开启", "无菌袋", "床边站", "通电", "已挂",
                "Open", "Allowed", "Active", "Normal", "Sterile bag", "Bedside", "powered") || HasWholeWord(value, "On"))
            return DetailGreen;
        return DetailNeutralColor;
    }

    static float DetailKeyWidth(DetailRow row, float innerW)
    {
        if (row.Key == null) return 0f;
        float kw = Text.CalcSize(row.Key + row.Sep).x;
        return Mathf.Min(kw, Mathf.Max(40f, innerW * 0.45f));
    }

    static float MeasureDetailColumn(float colW, string permanent, string temporary, bool healthLabels)
    {
        GameFont old = Text.Font;
        Text.Font = GameFont.Tiny;
        float innerW = colW - 14f;
        float h = 24f;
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
        return h + 6f;
    }

    static void DrawCategoryShell(Rect r, string title, string sub, Color accent)
    {
        DrawColoredBox(r, ColCatBoxBg, ColCatBoxBorder);
        Widgets.DrawBoxSolid(new Rect(r.x + 1f, r.y + 1f, r.width - 2f, 19f), new Color(accent.r * 0.14f, accent.g * 0.14f, accent.b * 0.14f, 0.85f));
        Widgets.DrawBoxSolid(new Rect(r.x + 7f, r.y + 20f, r.width - 14f, 1f), ColTitleDivider);
        GameFont old = Text.Font;
        Text.Font = GameFont.Tiny;
        GUI.color = accent;
        Text.Anchor = TextAnchor.MiddleLeft;
        Widgets.Label(new Rect(r.x + 7f, r.y + 2f, r.width * 0.58f, 17f), title ?? "");
        if (!sub.NullOrEmpty())
        {
            GUI.color = new Color(0.851f, 0.761f, 0.541f); // #d9c28a
            Text.Anchor = TextAnchor.MiddleRight;
            Widgets.Label(new Rect(r.x + r.width * 0.48f, r.y + 2f, r.width * 0.52f - 7f, 17f), sub);
        }
        Text.Anchor = TextAnchor.UpperLeft;
        GUI.color = Color.white;
        Text.Font = old;
    }

    static float DrawKvLine(float x, float y, float w, string key, string value, Color valueColor)
    {
        float kw = Mathf.Min(Text.CalcSize(key + "：").x, w * 0.46f);
        float vw = Mathf.Max(20f, w - kw - 6f);
        float rh = Mathf.Max(15f, Mathf.Max(Text.CalcHeight(key + "：", kw), Text.CalcHeight(value ?? "", vw)));
        GUI.color = DetailKeyColor;
        Text.Anchor = TextAnchor.MiddleLeft;
        Widgets.Label(new Rect(x, y, kw, rh), key + "：");
        GUI.color = valueColor;
        Text.Anchor = TextAnchor.MiddleRight;
        Widgets.Label(new Rect(x + kw + 6f, y, vw, rh), value ?? "");
        Text.Anchor = TextAnchor.UpperLeft;
        GUI.color = Color.white;
        return y + rh + 2f;
    }

    static void DrawTinyPill(Rect r, string text, Color accent)
    {
        Widgets.DrawBoxSolid(r, new Color(accent.r * 0.18f, accent.g * 0.18f, accent.b * 0.18f, 0.85f));
        Color oldCol = GUI.color;
        GUI.color = new Color(accent.r, accent.g, accent.b, 0.72f);
        Widgets.DrawBox(r);
        GUI.color = accent;
        TextAnchor oldA = Text.Anchor;
        GameFont oldF = Text.Font;
        Text.Font = GameFont.Tiny;
        Text.Anchor = TextAnchor.MiddleCenter;
        Widgets.Label(r, text ?? "");
        Text.Anchor = oldA;
        Text.Font = oldF;
        GUI.color = oldCol;
    }

    void DrawDetailColumn(Rect r, string title, string sub, string permanent, string temporary, bool healthLabels, int scrollSlot)
    {
        Color accent = scrollSlot switch
        {
            0 => DetailGreen,
            1 => DetailGold,
            _ => DetailBlue,
        };
        DrawCategoryShell(r, title, sub, accent);

        GameFont old = Text.Font;
        Text.Font = GameFont.Tiny;
        List<DetailRow> rows = BuildDetailRows(permanent, temporary, healthLabels);
        bool scroll = detailScrollNeeded;
        float contentH = MeasureDetailColumn(scroll ? r.width - 16f : r.width, permanent, temporary, healthLabels);
        Rect view = new(r.x, r.y + 22f, r.width, r.height - 22f);
        scroll = scroll && contentH - 22f > view.height + 0.5f;
        float innerW = r.width - 14f - (scroll ? 16f : 0f);
        if (scroll)
        {
            ref Vector2 pos = ref detailHealthScroll;
            if (scrollSlot == 1) pos = ref detailLockScroll;
            else if (scrollSlot == 2) pos = ref detailDeviceScroll;
            Widgets.BeginScrollView(view, ref pos, new Rect(0f, 0f, r.width - 16f, contentH - 22f));
        }

        float x = scroll ? 7f : r.x + 7f;
        float y = scroll ? 2f : r.y + 24f;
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
            float vw = Mathf.Max(20f, innerW - kw - 6f);
            float kh = Text.CalcHeight(row.Key + row.Sep, kw);
            float vh = Text.CalcHeight(row.Value, vw);
            float rh = Mathf.Max(14f, Mathf.Max(kh, vh));
            GUI.color = DetailKeyColor;
            Text.Anchor = TextAnchor.UpperLeft;
            Widgets.Label(new Rect(x, y, kw, rh), row.Key + row.Sep);
            GUI.color = DetailValueColor(row.Key, row.Value);
            Text.Anchor = TextAnchor.UpperRight;
            Widgets.Label(new Rect(x + kw + 6f, y, vw, rh), row.Value);
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = Color.white;
            y += rh + 2f;
        }
        if (scroll) Widgets.EndScrollView();
        Text.Font = old;
    }
}
