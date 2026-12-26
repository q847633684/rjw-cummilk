using System;
using System.Collections.Generic;
using System.Text;
using MilkCum.Compat;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Data;
using MilkCum.Milk.Fluids;
using MilkCum.Milk.Helpers;
using MilkCum.Milk.Permissions;
using RimWorld;
using rjwex;
using UnityEngine;
using Verse;

namespace MilkCum.UI;

/// <summary>
/// 高清动态 2D X 光透视画布：
/// Tab 0：左右双乳独立剖面（前后奶分层波形、乳头缺失闭锁、乳腺炎热斑、泵吸液滴、乳胶膜）。
/// Tab 1：骨盆三腔室矢状纵切面（膀胱+男女异构尿道+导管动画 / 子宫+卵巢+处女膜+塞具 或 前列腺+睾丸+结扎夹 / 直肠+肛塞）。
/// 所有数据直连单源真相，控制按钮全部经由 AccessExecutor.TryDispatchPartControl。
/// </summary>
internal static class AnatomyXRayCanvas
{
    static readonly Color ColHindmilk = new(0.96f, 0.80f, 0.36f, 0.94f);
    static readonly Color ColForemilk = new(0.95f, 0.96f, 1.00f, 0.93f);
    static readonly Color ColLatexGlow = new(0.68f, 0.34f, 0.98f, 1.00f);
    static readonly Color ColMastitis = new(0.96f, 0.22f, 0.22f, 1.00f);
    static readonly Color ColEngorged = new(1.00f, 0.72f, 0.24f, 1.00f);
    static readonly Color ColCatheter = new(0.32f, 0.90f, 1.00f, 0.95f);
    static readonly Color ColHymen = new(0.98f, 0.76f, 0.88f, 0.95f);
    static readonly Color ColReticle = new(0.45f, 0.68f, 0.88f, 0.06f);
    static readonly Color ColCardBorder = new(0.24f, 0.34f, 0.44f, 0.90f);

    static readonly StringBuilder TipSb = new(256);

    public static void DrawMammaryXRay(
        Rect canvasRect,
        Rect footerRect,
        Pawn pawn,
        Pawn actor,
        CompMilkCumMilkable comp,
        FluidAccessSnapshot snap,
        ref bool snapDirty)
    {
        AnatomyXRayTextures.EnsureInitialized();

        float gap = 10f;
        float cardW = (canvasRect.width - gap) * 0.5f;
        // 正面透视：屏幕左 = 解剖右乳 (R)，屏幕右 = 解剖左乳 (L)
        Rect rightCard = new(canvasRect.x, canvasRect.y, cardW, canvasRect.height);
        Rect leftCard = new(canvasRect.x + cardW + gap, canvasRect.y, cardW, canvasRect.height);

        DrawSingleBreastCard(rightCard, pawn, comp, snap, isLeft: false);
        DrawSingleBreastCard(leftCard, pawn, comp, snap, isLeft: true);

        DrawMammaryFooter(footerRect, pawn, actor, snap, ref snapDirty);
    }

    static void DrawSingleBreastCard(
        Rect card,
        Pawn pawn,
        CompMilkCumMilkable comp,
        FluidAccessSnapshot snap,
        bool isLeft)
    {
        bool realLeaf = pawn.HasRealBreastLeafParts();
        bool missingBreast = realLeaf && pawn.IsBreastSideMissing(isLeft);
        bool missingNipple = !missingBreast && realLeaf && pawn.IsNippleSideMissing(isLeft);
        float assim = LatexAssimilationSystem.GetPortAssimilationProgress(
            pawn, isLeft ? UnifiedBodyPort.LeftBreast : UnifiedBodyPort.RightBreast);

        float fullMl = 0f;
        float baseCapMl = 0f;
        float stretchCapMl = 0f;
        float otherCapMl = 0f;
        bool hasMastitis = false;
        int pairCount = 0;
        string milkLabel = null;
        string milkDefName = null;
        string otherMilkDefName = null;
        Color milkTint = Color.white;

        if (snap?.BreastSides != null)
        {
            for (int i = 0; i < snap.BreastSides.Count; i++)
            {
                BreastSideVm side = snap.BreastSides[i];
                if (side == null) continue;
                if (side.IsLeft != isLeft)
                {
                    otherCapMl += side.BaseCapMl;
                    if (string.IsNullOrEmpty(otherMilkDefName) && !string.IsNullOrEmpty(side.MilkDefName))
                        otherMilkDefName = side.MilkDefName;
                    continue;
                }
                fullMl += side.FullnessMl;
                baseCapMl += side.BaseCapMl;
                stretchCapMl += side.StretchCapMl;
                if (side.HasMastitis) hasMastitis = true;
                if (string.IsNullOrEmpty(milkLabel) && !string.IsNullOrEmpty(side.MilkLabel))
                    milkLabel = side.MilkLabel;
                if (string.IsNullOrEmpty(milkDefName) && !string.IsNullOrEmpty(side.MilkDefName))
                {
                    milkDefName = side.MilkDefName;
                    milkTint = side.MilkTint;
                }
                pairCount++;
            }
        }
        bool isDualColor = !string.IsNullOrEmpty(milkDefName)
            && !string.IsNullOrEmpty(otherMilkDefName)
            && !string.Equals(milkDefName, otherMilkDefName, StringComparison.Ordinal);
        bool isDominant = otherCapMl > 1f && baseCapMl >= otherCapMl * 1.25f;

        bool lactating = pawn.IsLactating() && comp != null && baseCapMl > 0.01f;
        float comfortRatio = lactating ? fullMl / Mathf.Max(1f, baseCapMl) : 0f;
        float stretchFill01 = lactating ? Mathf.Clamp01(fullMl / Mathf.Max(baseCapMl, stretchCapMl, 1f)) : 0f;
        bool engorged = comfortRatio > 1.02f;

        Comp_NanoBodysuit nano = snap?.Nano;
        Apparel portablePump = Comp_PortableBreastPump.GetWornBreastPump(pawn);
        Comp_PortableBreastPump pumpComp = portablePump?.TryGetComp<Comp_PortableBreastPump>();
        bool pumpingActive = !missingBreast && !missingNipple && lactating && (
            (pumpComp != null && pumpComp.AutoPump) ||
            (nano != null && nano.BreastPumpMode != NanoPumpMode.Off && !nano.OpenBreasts));

        Color borderCol = hasMastitis ? ColMastitis
            : (assim >= 0.99f ? ColLatexGlow
            : (engorged ? ColEngorged : ColCardBorder));

        var prevColor = GUI.color;
        var prevFont = Text.Font;
        var prevAnchor = Text.Anchor;
        try
        {
            UiFlowLayout.DrawBox(card, AnatomyXRayTextures.ColCardBg, borderCol);
            DrawRadiographReticle(card);

            // 顶部标题与实时 mL 读数
            Rect headRect = new(card.x + 10f, card.y + 6f, card.width - 20f, 34f);
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = UiFlowLayout.ColBreastTitle;
            string sideTitle = (isLeft ? "MilkCum.PoolLeftBreast" : "MilkCum.PoolRightBreast").Translate();
            if (pairCount > 1) sideTitle += $" ×{pairCount}";
            Widgets.Label(new Rect(headRect.x, headRect.y, headRect.width * 0.55f, 20f), sideTitle);

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.UpperRight;
            GUI.color = missingBreast ? UiFlowLayout.DetailRed : UiFlowLayout.DetailText;
            string metricTxt = missingBreast
                ? "MilkCum.XRayMissing".Translate().ToString()
                : (lactating
                    ? $"{fullMl:0} / {baseCapMl:0} mL ({comfortRatio:P0})"
                    : "MilkCum.FluidAccessNotLactating".Translate().ToString());
            Widgets.Label(new Rect(headRect.x, headRect.y + 2f, headRect.width, 18f), metricTxt);

            if (!string.IsNullOrEmpty(milkLabel) && !missingBreast)
            {
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = UiFlowLayout.DetailKey;
                Widgets.Label(new Rect(headRect.x, headRect.y + 18f, headRect.width, 16f), milkLabel);
            }

            // 图像区（保持正方形居中，随充盈度轻微缩放）
            float artAvail = Mathf.Min(card.width - 28f, card.height - 84f);
            float swellScale = missingBreast ? 0.90f : Mathf.Lerp(0.86f, 1.04f, Mathf.Clamp01(comfortRatio * 0.85f));
            float size = Mathf.Max(80f, artAvail * swellScale);
            Rect artRect = new(
                card.center.x - size * 0.5f,
                card.y + 42f + (card.height - 80f - size) * 0.5f,
                size,
                size);

            Texture2D cutout = isLeft ? AnatomyXRayTextures.BreastCutoutLeft : AnatomyXRayTextures.BreastCutoutRight;
            Texture2D rim = isLeft ? AnatomyXRayTextures.BreastRimLeft : AnatomyXRayTextures.BreastRimRight;
            Texture2D ducts = isLeft ? AnatomyXRayTextures.BreastDuctsLeft : AnatomyXRayTextures.BreastDuctsRight;
            Texture2D nipple = isLeft ? AnatomyXRayTextures.BreastNippleLeft : AnatomyXRayTextures.BreastNippleRight;
            Texture2D scarCap = isLeft ? AnatomyXRayTextures.BreastScarCapLeft : AnatomyXRayTextures.BreastScarCapRight;

            if (missingBreast)
            {
                GUI.color = new Color(0.55f, 0.58f, 0.65f, 0.28f);
                GUI.DrawTexture(artRect, rim);
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = UiFlowLayout.DetailRed;
                Widgets.Label(artRect, "MilkCum.XRayMissing".Translate() + "\n" + "MilkCum.XRayRegrowHint".Translate());
            }
            else
            {
                // 1) 腔室底色
                Widgets.DrawBoxSolid(artRect, AnatomyXRayTextures.ColCavityVoid);

                // 2) 前后奶分层动态波形（下层 45% 为高脂后奶，上层为清亮前奶）
                if (stretchFill01 > 0.005f)
                {
                    Rect cavity = new(
                        artRect.x + artRect.width * 0.14f,
                        artRect.y + artRect.height * 0.14f,
                        artRect.width * 0.68f,
                        artRect.height * 0.72f);
                    Color foreCol = ColForemilk;
                    Color hindCol = ColHindmilk;
                    if (Mathf.Abs(milkTint.r - 1f) + Mathf.Abs(milkTint.g - 1f) + Mathf.Abs(milkTint.b - 1f) > 0.15f)
                    {
                        foreCol = Color.Lerp(ColForemilk, milkTint, 0.45f);
                        hindCol = Color.Lerp(ColHindmilk, milkTint, 0.30f);
                    }
                    DrawFluidWaveFill(
                        cavity,
                        stretchFill01,
                        hindCol,
                        foreCol,
                        boundary01: 0.45f,
                        phaseOffset: isLeft ? 1.7f : 0f);
                }

                // 3) 反相镂空遮罩（务必 Color.white 确保零接缝）
                GUI.color = Color.white;
                GUI.DrawTexture(artRect, cutout);

                // 4) 舒适容量虚线提示（当存在弹性撑大空间时）
                if (lactating && stretchCapMl > baseCapMl * 1.05f)
                {
                    float comfortFrac = Mathf.Clamp01(baseCapMl / Mathf.Max(1f, stretchCapMl));
                    float cy = artRect.y + artRect.height * (0.86f - 0.72f * comfortFrac);
                    GUI.color = new Color(1f, 0.84f, 0.35f, 0.55f);
                    Widgets.DrawLineHorizontal(artRect.x + artRect.width * 0.18f, cy, artRect.width * 0.56f);
                }

                // 5) 乳腺导管网络
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.realtimeSinceStartup * 3.2f + (isLeft ? 1.2f : 0f));
                GUI.color = pumpingActive
                    ? new Color(1f, 0.96f, 0.82f, 0.55f + 0.30f * pulse)
                    : new Color(0.75f, 0.90f, 1.0f, 0.35f + 0.15f * stretchFill01);
                GUI.DrawTexture(artRect, ducts);

                // 6) 乳腺炎脉冲热斑
                if (hasMastitis)
                {
                    float mPulse = 0.24f + 0.16f * Mathf.Sin(Time.realtimeSinceStartup * 4.6f);
                    GUI.color = new Color(ColMastitis.r, ColMastitis.g, ColMastitis.b, mPulse);
                    Rect glow = new(artRect.x + artRect.width * (isLeft ? 0.22f : 0.36f), artRect.y + artRect.height * 0.26f, artRect.width * 0.44f, artRect.height * 0.44f);
                    GUI.DrawTexture(glow, AnatomyXRayTextures.SoftGlow);
                    GUI.color = new Color(ColMastitis.r, ColMastitis.g, ColMastitis.b, 0.55f + 0.30f * pulse);
                    GUI.DrawTexture(artRect, rim);
                }

                // 7) 活体乳胶同化黑紫膜
                if (assim > 0.02f)
                {
                    float lAlpha = Mathf.Lerp(0.18f, 0.92f, assim) * (assim >= 0.99f ? (0.82f + 0.18f * pulse) : 1f);
                    GUI.color = new Color(ColLatexGlow.r, ColLatexGlow.g, ColLatexGlow.b, lAlpha);
                    GUI.DrawTexture(artRect, rim);
                }
                else if (engorged)
                {
                    GUI.color = new Color(ColEngorged.r, ColEngorged.g, ColEngorged.b, 0.35f + 0.25f * pulse);
                    GUI.DrawTexture(artRect, rim);
                }

                // 8) 乳头 / Option B 缺失闭锁疤痕
                if (missingNipple)
                {
                    GUI.color = new Color(1f, 0.45f, 0.20f, 0.28f + 0.24f * pulse);
                    Rect trapGlow = new(
                        artRect.x + artRect.width * (isLeft ? 0.62f : 0.08f),
                        artRect.y + artRect.height * 0.42f,
                        artRect.width * 0.30f,
                        artRect.height * 0.30f);
                    GUI.DrawTexture(trapGlow, AnatomyXRayTextures.SoftGlow);
                    GUI.color = Color.white;
                    GUI.DrawTexture(artRect, scarCap);
                }
                else
                {
                    GUI.color = Color.white;
                    GUI.DrawTexture(artRect, nipple);

                    // 9) 泵吸流动液滴动画
                    if (pumpingActive)
                    {
                        Vector2 p0 = new(
                            artRect.x + artRect.width * (isLeft ? 0.87f : 0.13f),
                            artRect.y + artRect.height * 0.60f);
                        Vector2 p1 = new(p0.x + (isLeft ? 16f : -16f), p0.y + 4f);
                        Vector2 p2 = new(p0.x + (isLeft ? 28f : -28f), p0.y + 22f);
                        DrawAnimatedDropletsAlongPath(p0, p1, p2, 4, 1.35f, ColForemilk, reverse: false);
                    }
                }
            }

            // 底部状态徽章行
            var flow = UiFlowLayout.FlowCursor.Init(new Rect(card.x + 8f, card.yMax - 26f, card.width - 16f, 20f), 18f, 4f, 2f);
            if (hasMastitis) flow.Pill("MilkCum.UiAlertMastitis".Translate(), UiFlowLayout.DetailRed);
            if (isDualColor) flow.Pill("MilkCum.XRayDualColorMilk".Translate(), UiFlowLayout.DetailGold);
            if (isDominant) flow.Pill("MilkCum.XRayDominantSide".Translate(), UiFlowLayout.DetailBlue);
            if (missingNipple) flow.Pill("MilkCum.XRayNippleSealed".Translate(), UiFlowLayout.DetailOrange);
            if (pumpingActive) flow.Pill("MilkCum.XRayPumping".Translate(), UiFlowLayout.DetailBlue);
            if (assim > 0.02f) flow.Pill($"{"MilkCum.XRayLatex".Translate()} {assim:P0}", UiFlowLayout.DetailPurple);
            if (BodyPortResolver.IsPortLocked(pawn, isLeft ? UnifiedBodyPort.LeftBreast : UnifiedBodyPort.RightBreast))
                flow.Pill("MilkCum.FluidAccessLockedShort".Translate(), UiFlowLayout.DetailRed);
        }
        finally
        {
            GUI.color = prevColor;
            Text.Font = prevFont;
            Text.Anchor = prevAnchor;
        }

        // 悬停详单
        TipSb.Clear();
        TipSb.Append((isLeft ? "MilkCum.PoolLeftBreast" : "MilkCum.PoolRightBreast").Translate());
        if (missingBreast)
        {
            TipSb.AppendLine().Append("MilkCum.NhtTipMissing".Translate());
        }
        else if (lactating)
        {
            TipSb.AppendLine().Append($"当前：{fullMl:0.0} mL / 舒适容量：{baseCapMl:0.0} mL");
            if (stretchCapMl > baseCapMl * 1.02f)
                TipSb.AppendLine().Append($"极限撑大容量：{stretchCapMl:0.0} mL");
            if (missingNipple)
                TipSb.AppendLine().Append("MilkCum.NhtTipNippleMissing".Translate());
            if (hasMastitis)
                TipSb.AppendLine().Append("MilkCum.NhtTipMastitis".Translate());
        }
        if (assim > 0.01f)
            TipSb.AppendLine().Append($"{"MilkCum.XRayLatex".Translate()}：{assim:P0}");
        TooltipHandler.TipRegion(card, TipSb.ToString());
    }

    static void DrawMammaryFooter(Rect footer, Pawn pawn, Pawn actor, FluidAccessSnapshot snap, ref bool snapDirty)
    {
        var prevColor = GUI.color;
        var prevFont = Text.Font;
        var prevAnchor = Text.Anchor;
        try
        {
            UiFlowLayout.DrawBox(footer, UiFlowLayout.ColPanelBg, UiFlowLayout.ColCardBorder);

            // 第一行：物理指标摘要（自动尊重 RJW 隐私模式）
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = UiFlowLayout.DetailText;
            string summary = snap?.BreastPhysicalSummary;
            if (string.IsNullOrEmpty(summary))
                summary = "MilkCum.XRayBreastLegendSummary".Translate();
            Widgets.Label(new Rect(footer.x + 8f, footer.y + 4f, footer.width - 16f, 20f), summary);

            // 第二行：图例（左）+ 快捷控制按钮（右，全走 AccessExecutor）
            float rowY = footer.y + 27f;
            float lx = footer.x + 8f;
            lx = DrawLegendSwatch(lx, rowY + 3f, ColHindmilk, "MilkCum.XRayLegendHindmilk".Translate());
            lx = DrawLegendSwatch(lx + 8f, rowY + 3f, ColForemilk, "MilkCum.XRayLegendForemilk".Translate());
            DrawLegendSwatch(lx + 8f, rowY + 3f, ColLatexGlow, "MilkCum.XRayLatex".Translate());

            float rx = footer.xMax - 8f;
            Comp_NanoBodysuit nano = snap?.Nano;
            if (nano != null && nano.BodyForm != NanoBodyForm.None && nano.HasOpeningCapability(NanoOpeningFlags.Breasts))
            {
                NanoPumpMode nextMode = NextPumpMode(nano.BreastPumpMode);
                string pumpBtn = "MilkCum.NhtMenuCycleBreastPump".Translate(PumpModeLabel(nextMode));
                float pw = Mathf.Max(88f, Text.CalcSize(pumpBtn).x + 14f);
                rx -= pw;
                if (UiFlowLayout.DrawButton(new Rect(rx, rowY, pw, 22f), pumpBtn,
                        nano.BreastPumpMode != NanoPumpMode.Off ? UiBtnTone.Active : UiBtnTone.Base))
                {
                    AccessExecutor.TryDispatchPartControl(actor, pawn, nano.BreastsLocked, () =>
                    {
                        nano.SetBreastPumpMode(nextMode, byKeyholder: true);
                        Window_ProducerRestrictions.NotifyStateChanged(pawn);
                    }, UnifiedBodyPort.Breasts);
                    snapDirty = true;
                }
                rx -= 6f;

                bool nextOpen = !nano.OpenBreasts;
                string openBtn = (nextOpen ? "MilkCum.NhtMenuOpenBreasts" : "MilkCum.NhtMenuCloseBreasts").Translate();
                float ow = Mathf.Max(74f, Text.CalcSize(openBtn).x + 14f);
                rx -= ow;
                if (UiFlowLayout.DrawButton(new Rect(rx, rowY, ow, 22f), openBtn,
                        nano.OpenBreasts ? UiBtnTone.Active : UiBtnTone.Base))
                {
                    AccessExecutor.TryDispatchPartControl(actor, pawn, nano.BreastsLocked, () =>
                    {
                        nano.SetOpening(breasts: nextOpen, byKeyholder: true, actor: actor);
                        Window_ProducerRestrictions.NotifyStateChanged(pawn);
                    }, UnifiedBodyPort.Breasts);
                    snapDirty = true;
                }
            }
            else
            {
                Apparel portable = Comp_PortableBreastPump.GetWornBreastPump(pawn);
                Comp_PortableBreastPump pc = portable?.TryGetComp<Comp_PortableBreastPump>();
                if (pc != null)
                {
                    bool nextOn = !pc.AutoPump;
                    string lbl = nextOn ? "MilkCum.FluidAccessBreastPumpToOn".Translate() : "MilkCum.FluidAccessBreastPumpOff".Translate();
                    float w = Mathf.Max(80f, Text.CalcSize(lbl).x + 14f);
                    rx -= w;
                    if (UiFlowLayout.DrawButton(new Rect(rx, rowY, w, 22f), lbl,
                            pc.AutoPump ? UiBtnTone.Active : UiBtnTone.Base))
                    {
                        AccessExecutor.TryDispatchPartControl(actor, pawn, pc.IsLockedPump, () =>
                        {
                            pc.SetAutoPump(nextOn, byKeyholder: true);
                            Window_ProducerRestrictions.NotifyStateChanged(pawn);
                        }, UnifiedBodyPort.Breasts);
                        snapDirty = true;
                    }
                }
            }
        }
        finally
        {
            GUI.color = prevColor;
            Text.Font = prevFont;
            Text.Anchor = prevAnchor;
        }
    }

    public static void DrawPelvicXRay(
        Rect canvasRect,
        Rect footerRect,
        Pawn pawn,
        Pawn actor,
        FluidAccessSnapshot snap,
        ref bool snapDirty)
    {
        AnatomyXRayTextures.EnsureInitialized();

        // 方向引导栏
        Rect dirRect = new(canvasRect.x, canvasRect.y, canvasRect.width, 18f);
        var prevColor = GUI.color;
        var prevFont = Text.Font;
        var prevAnchor = Text.Anchor;
        try
        {
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = UiFlowLayout.DetailKey;
            Widgets.Label(dirRect, "MilkCum.XRayPelvicOrientation".Translate());
        }
        finally
        {
            GUI.color = prevColor;
            Text.Font = prevFont;
            Text.Anchor = prevAnchor;
        }

        float bodyY = dirRect.yMax + 4f;
        float bodyH = canvasRect.height - 22f;
        float gap = 8f;
        float colW = (canvasRect.width - gap * 2f) / 3f;

        Rect colBladder = new(canvasRect.x, bodyY, colW, bodyH);
        Rect colRepro = new(colBladder.xMax + gap, bodyY, colW, bodyH);
        Rect colRectum = new(colRepro.xMax + gap, bodyY, colW, bodyH);

        Comp_PawnAnatomy anat = pawn.GetAnatomyComp();
        DrawBladderColumn(colBladder, pawn, snap, anat);
        DrawReproductiveColumn(colRepro, pawn, snap, anat);
        DrawRectumColumn(colRectum, pawn, snap);

        DrawPelvicFooter(footerRect, pawn, actor, snap, anat, ref snapDirty);
    }

    static void DrawBladderColumn(Rect card, Pawn pawn, FluidAccessSnapshot snap, Comp_PawnAnatomy anat)
    {
        bool present = BodyPortResolver.IsPortPhysicallyPresent(pawn, UnifiedBodyPort.Urethra);
        float assim = LatexAssimilationSystem.GetPortAssimilationProgress(pawn, UnifiedBodyPort.Urethra);
        ChamberVm vm = snap?.BladderChamber;
        float capMl = vm != null && vm.CapacityMl > 0.01f ? vm.CapacityMl : 1f;
        float occMl = vm?.OccupiedMl ?? 0f;
        float fill01 = Mathf.Clamp01(occMl / capMl);

        bool hasMaleUrethra = anat?.GetNode(Comp_PawnAnatomy.NodeUrethraMale) != null;
        float flowCoeff = (anat != null && anat.HasActiveNodes && anat.GetActiveUrethraFlowCoeff() > 0.01f)
            ? anat.GetActiveUrethraFlowCoeff()
            : 1f;
        bool hasCath = CatheterUtility.TryGetActiveCatheter(pawn, out bool vOpen, out bool cLocked, out _, out BagHangPosition hang);
        bool flowActive = CatheterUtility.IsFlowPathActive(pawn, out BagHangPosition activeHang);

        Color border = cLocked ? UiFlowLayout.DetailRed
            : (assim >= 0.99f ? ColLatexGlow
            : (fill01 >= 0.85f ? ColEngorged : ColCardBorder));

        var prevColor = GUI.color;
        var prevFont = Text.Font;
        var prevAnchor = Text.Anchor;
        try
        {
            UiFlowLayout.DrawBox(card, AnatomyXRayTextures.ColCardBg, border);
            DrawRadiographReticle(card);

            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = UiFlowLayout.ColUrinaryTitle;
            Widgets.Label(new Rect(card.x + 8f, card.y + 6f, card.width - 16f, 20f), "MilkCum.FluidAccessChamberBladder".Translate());

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.UpperRight;
            GUI.color = present ? UiFlowLayout.DetailText : UiFlowLayout.DetailRed;
            Widgets.Label(new Rect(card.x + 8f, card.y + 8f, card.width - 16f, 18f),
                present ? $"{occMl:0}/{capMl:0} mL" : "MilkCum.XRayMissing".Translate().ToString());

            if (!present)
            {
                Rect ghost = new(card.center.x - 52f, card.y + 52f, 104f, 104f);
                GUI.color = new Color(0.55f, 0.58f, 0.65f, 0.25f);
                GUI.DrawTexture(ghost, AnatomyXRayTextures.BladderRim);
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = UiFlowLayout.DetailRed;
                Widgets.Label(ghost, "MilkCum.XRayMissing".Translate() + "\n" + "MilkCum.XRayRegrowHint".Translate());
                return;
            }

            float sacSize = Mathf.Min(card.width - 36f, 124f) * Mathf.Lerp(0.86f, 1.05f, fill01);
            Rect sacRect = new(card.center.x - sacSize * 0.5f, card.y + 38f, sacSize, sacSize);

            Widgets.DrawBoxSolid(sacRect, AnatomyXRayTextures.ColCavityVoid);
            if (fill01 > 0.005f)
            {
                Rect cav = new(sacRect.x + sacSize * 0.14f, sacRect.y + sacSize * 0.12f, sacSize * 0.72f, sacSize * 0.76f);
                DrawMultiFluidWaveFill(cav, vm?.Segments, fill01, 0.4f);
            }
            GUI.color = Color.white;
            GUI.DrawTexture(sacRect, AnatomyXRayTextures.BladderCutout);

            if (assim > 0.02f)
            {
                GUI.color = new Color(ColLatexGlow.r, ColLatexGlow.g, ColLatexGlow.b, Mathf.Lerp(0.20f, 0.90f, assim));
                GUI.DrawTexture(sacRect, AnatomyXRayTextures.BladderRim);
            }

            // 尿道管路（男弯曲 0.8× / 女直短 1.0×）
            float uSize = Mathf.Min(card.width - 44f, 96f);
            Rect uRect = new(card.center.x - uSize * 0.5f, sacRect.yMax - 8f, uSize, uSize);
            GUI.color = flowActive ? ColCatheter : new Color(0.80f, 0.92f, 1.0f, 0.85f);
            GUI.DrawTexture(uRect, hasMaleUrethra ? AnatomyXRayTextures.UrethraMaleCurve : AnatomyXRayTextures.UrethraFemaleStraight);

            if (flowActive)
            {
                Vector2 p0 = new(uRect.x + uRect.width * 0.50f, uRect.y + 4f);
                Vector2 p1 = hasMaleUrethra
                    ? new Vector2(uRect.x + uRect.width * 0.34f, uRect.y + uRect.height * 0.52f)
                    : new Vector2(uRect.x + uRect.width * 0.50f, uRect.y + uRect.height * 0.40f);
                Vector2 p2 = hasMaleUrethra
                    ? new Vector2(uRect.x + uRect.width * 0.20f, uRect.y + uRect.height * 0.92f)
                    : new Vector2(uRect.x + uRect.width * 0.50f, uRect.y + uRect.height * 0.72f);
                bool reverse = activeHang == BagHangPosition.HighInfuse;
                DrawAnimatedDropletsAlongPath(p0, p1, p2, 4, 1.25f, ColCatheter, reverse);
            }

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = UiFlowLayout.DetailKey;
            string uLabel = (hasMaleUrethra ? "MilkCum.XRayUrethraMale" : "MilkCum.XRayUrethraFemale").Translate(flowCoeff.ToString("0.0#"));
            Widgets.Label(new Rect(card.x + 6f, card.yMax - 46f, card.width - 12f, 18f), uLabel);

            var flow = UiFlowLayout.FlowCursor.Init(new Rect(card.x + 6f, card.yMax - 25f, card.width - 12f, 20f), 18f, 4f, 2f);
            if (hasCath)
            {
                string cTxt = vOpen ? Comp_Catheter.HangLabel(hang) : "MilkCum.CatheterValveClosedLabel".Translate().ToString();
                flow.Pill(cTxt, cLocked ? UiFlowLayout.DetailRed : UiFlowLayout.DetailBlue);
            }
            if (assim > 0.02f) flow.Pill($"{assim:P0}", UiFlowLayout.DetailPurple);
        }
        finally
        {
            GUI.color = prevColor;
            Text.Font = prevFont;
            Text.Anchor = prevAnchor;
        }
    }

    static void DrawReproductiveColumn(Rect card, Pawn pawn, FluidAccessSnapshot snap, Comp_PawnAnatomy anat)
    {
        bool hasVagina = snap != null && snap.ShowGenitalsVagina;
        bool hasPenis = snap != null && snap.ShowGenitalsSemen;
        float assim = LatexAssimilationSystem.GetPortAssimilationProgress(pawn, UnifiedBodyPort.Genitals);

        var prevColor = GUI.color;
        var prevFont = Text.Font;
        var prevAnchor = Text.Anchor;
        try
        {
            UiFlowLayout.DrawBox(card, AnatomyXRayTextures.ColCardBg, assim >= 0.99f ? ColLatexGlow : ColCardBorder);
            DrawRadiographReticle(card);

            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = UiFlowLayout.ColGenitalTitle;
            Widgets.Label(new Rect(card.x + 8f, card.y + 6f, card.width - 16f, 20f), "MilkCum.FluidAccessFuncGenitals".Translate());

            if (!hasVagina && !hasPenis)
            {
                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = UiFlowLayout.DetailKey;
                Widgets.Label(card, "MilkCum.XRayNoReproChamber".Translate());
                return;
            }

            float topY = card.y + 28f;
            float availH = card.height - 56f;
            if (hasVagina && hasPenis)
            {
                DrawUterusSection(new Rect(card.x + 6f, topY, card.width - 12f, availH * 0.62f), pawn, snap, anat, assim);
                DrawMaleGonadsSection(new Rect(card.x + 6f, topY + availH * 0.64f, card.width - 12f, availH * 0.36f), pawn, anat, compact: true);
            }
            else if (hasVagina)
            {
                DrawUterusSection(new Rect(card.x + 6f, topY, card.width - 12f, availH), pawn, snap, anat, assim);
            }
            else
            {
                DrawMaleGonadsSection(new Rect(card.x + 6f, topY, card.width - 12f, availH), pawn, anat, compact: false);
            }

            var flow = UiFlowLayout.FlowCursor.Init(new Rect(card.x + 6f, card.yMax - 25f, card.width - 12f, 20f), 18f, 4f, 2f);
            if (assim > 0.02f) flow.Pill($"{"MilkCum.XRayLatex".Translate()} {assim:P0}", UiFlowLayout.DetailPurple);
            if (BodyPortResolver.IsPortLocked(pawn, UnifiedBodyPort.Genitals))
                flow.Pill("MilkCum.FluidAccessLockedShort".Translate(), UiFlowLayout.DetailRed);
        }
        finally
        {
            GUI.color = prevColor;
            Text.Font = prevFont;
            Text.Anchor = prevAnchor;
        }
    }

    static void DrawUterusSection(Rect area, Pawn pawn, FluidAccessSnapshot snap, Comp_PawnAnatomy anat, float assim)
    {
        ChamberVm vm = snap?.WombChamber;
        float capMl = vm != null && vm.CapacityMl > 0.01f ? vm.CapacityMl : 1f;
        float occMl = vm?.OccupiedMl ?? 0f;
        float fill01 = Mathf.Clamp01(occMl / capMl);
        bool pregnant = vm?.IsPregnant == true;
        float wombScale = GonadzCompat.GetWombCountScale(pawn);
        bool intactHymen = anat?.HasIntactHymen() == true;
        bool hasPlug = FluidInfusionUtility.HasVaginalPlug(pawn);

        float size = Mathf.Min(area.width - 20f, area.height - 34f) * Mathf.Lerp(0.86f, 1.04f, fill01);
        Rect uRect = new(area.center.x - size * 0.5f, area.y + 4f, size, size);

        if (pregnant)
        {
            float pulse = 0.25f + 0.14f * Mathf.Sin(Time.realtimeSinceStartup * 2.5f);
            GUI.color = new Color(1.0f, 0.85f, 0.45f, pulse);
            GUI.DrawTexture(uRect.ExpandedBy(10f), AnatomyXRayTextures.SoftGlow);
        }

        Widgets.DrawBoxSolid(uRect, AnatomyXRayTextures.ColCavityVoid);
        if (fill01 > 0.005f)
        {
            Rect cav = new(uRect.x + size * 0.16f, uRect.y + size * 0.16f, size * 0.68f, size * 0.68f);
            DrawMultiFluidWaveFill(cav, vm?.Segments, fill01, 1.1f);
        }
        GUI.color = Color.white;
        GUI.DrawTexture(uRect, AnatomyXRayTextures.UterusCutout);

        if (assim > 0.02f)
        {
            GUI.color = new Color(ColLatexGlow.r, ColLatexGlow.g, ColLatexGlow.b, Mathf.Lerp(0.20f, 0.90f, assim));
            GUI.DrawTexture(uRect, AnatomyXRayTextures.UterusRim);
        }

        // 左右卵巢状态点（同步 Gonadz Reloaded）
        DrawOvaryDot(new Vector2(uRect.x + size * 0.15f, uRect.y + size * 0.24f), anat, Comp_PawnAnatomy.NodeLeftOvary);
        DrawOvaryDot(new Vector2(uRect.x + size * 0.85f, uRect.y + size * 0.24f), anat, Comp_PawnAnatomy.NodeRightOvary);

        // 处女膜指示条（同步 rjw-sexperience）
        if (intactHymen)
        {
            float hyY = uRect.yMax - size * 0.14f;
            Widgets.DrawBoxSolid(new Rect(uRect.center.x - size * 0.09f, hyY, size * 0.18f, 3.5f), ColHymen);
        }

        // 阴道塞
        if (hasPlug)
        {
            Rect plugR = new(uRect.center.x - 12f, uRect.yMax - 28f, 24f, 32f);
            GUI.color = Color.white;
            GUI.DrawTexture(plugR, AnatomyXRayTextures.PlugSilhouette);
        }

        // 右上多子宫徽章（Gonadz）+ 寄生虫暗红孢子点
        if (wombScale > 1.01f)
            UiFlowLayout.DrawPill(new Rect(area.xMax - 40f, area.y, 38f, 16f), $"×{wombScale:0.#}", UiFlowLayout.DetailGold);
        int parasiteCount = GonadzCompat.CountWombOrGonadParasites(pawn);
        if (parasiteCount > 0)
        {
            float pPulse = 0.55f + 0.35f * Mathf.Sin(Time.realtimeSinceStartup * 4.2f);
            GUI.color = new Color(0.85f, 0.14f, 0.18f, pPulse);
            int dots = Mathf.Min(4, parasiteCount);
            for (int d = 0; d < dots; d++)
            {
                float dx = uRect.center.x + (d - (dots - 1) * 0.5f) * 10f;
                float dy = uRect.center.y - size * 0.08f + (d % 2 == 0 ? -4f : 4f);
                GUI.DrawTexture(new Rect(dx - 5f, dy - 5f, 10f, 10f), AnatomyXRayTextures.SoftGlow);
            }
            GUI.color = Color.white;
        }

        Text.Font = GameFont.Tiny;
        Text.Anchor = TextAnchor.MiddleCenter;
        GUI.color = parasiteCount > 0 ? UiFlowLayout.DetailRed : UiFlowLayout.DetailText;
        string info = $"{occMl:0}/{capMl:0} mL";
        if (parasiteCount > 0) info += " · " + "MilkCum.XRayParasiteCount".Translate(parasiteCount);
        else if (intactHymen) info += " · " + "MilkCum.XRayHymenIntact".Translate();
        else if (hasPlug) info += " · " + "MilkCum.XRayPlugged".Translate();
        else if (pregnant) info += " · " + "MilkCum.XRayPregnant".Translate();
        Widgets.Label(new Rect(area.x, area.yMax - 20f, area.width, 18f), info);
    }

    static void DrawOvaryDot(Vector2 center, Comp_PawnAnatomy anat, string nodeDef)
    {
        var inst = anat?.GetNode(nodeDef);
        if (inst == null) return;
        Color col = inst.intact ? new Color(0.95f, 0.65f, 0.78f, 0.95f) : UiFlowLayout.DetailRed;
        GUI.color = col;
        GUI.DrawTexture(new Rect(center.x - 6f, center.y - 6f, 12f, 12f), AnatomyXRayTextures.SoftGlow);
        GUI.color = Color.white;
    }

    static void DrawMaleGonadsSection(Rect area, Pawn pawn, Comp_PawnAnatomy anat, bool compact)
    {
        bool vasectomized = GenitalStateSync.IsVasectomized(pawn);
        float vitality = Mathf.Clamp01(GenitalStateSync.ComputeSpermVitality(pawn));

        float midX = area.center.x;
        float topY = area.y + (compact ? 6f : 28f);
        float orbSize = compact ? 22f : 34f;
        float spread = compact ? 26f : 36f;

        Vector2 prostate = new(midX, topY + 6f);
        Vector2 leftT = new(midX - spread, topY + (compact ? 30f : 62f));
        Vector2 rightT = new(midX + spread, topY + (compact ? 30f : 62f));

        // 输精管连线
        GUI.color = vasectomized ? new Color(0.95f, 0.32f, 0.28f, 0.75f) : new Color(0.55f, 0.85f, 0.98f, 0.85f);
        Widgets.DrawLine(leftT, prostate, GUI.color, 2f);
        Widgets.DrawLine(rightT, prostate, GUI.color, 2f);

        // 前列腺
        GUI.color = new Color(0.75f, 0.82f, 0.96f, 0.85f);
        GUI.DrawTexture(new Rect(prostate.x - 14f, prostate.y - 10f, 28f, 20f), AnatomyXRayTextures.SoftGlow);

        // 结扎夹
        if (vasectomized)
        {
            GUI.color = Color.white;
            Vector2 midL = Vector2.Lerp(leftT, prostate, 0.55f);
            Vector2 midR = Vector2.Lerp(rightT, prostate, 0.55f);
            GUI.DrawTexture(new Rect(midL.x - 9f, midL.y - 9f, 18f, 18f), AnatomyXRayTextures.ClampRing);
            GUI.DrawTexture(new Rect(midR.x - 9f, midR.y - 9f, 18f, 18f), AnatomyXRayTextures.ClampRing);
        }

        DrawTestisOrb(leftT, orbSize, anat, Comp_PawnAnatomy.NodeLeftTestis, "L");
        DrawTestisOrb(rightT, orbSize, anat, Comp_PawnAnatomy.NodeRightTestis, "R");

        Rect barRect = new(area.x + 8f, area.yMax - 22f, area.width - 16f, 18f);
        string vTxt = vasectomized
            ? "MilkCum.XRayVasectomized".Translate().ToString()
            : "MilkCum.XRaySpermVitality".Translate(vitality.ToStringPercent()).ToString();
        UiFlowLayout.DrawMiniBar(barRect, vitality, vasectomized ? UiFlowLayout.DetailRed : UiFlowLayout.DetailBlue, "", vTxt);
    }

    static void DrawTestisOrb(Vector2 center, float size, Comp_PawnAnatomy anat, string nodeDef, string tag)
    {
        var inst = anat?.GetNode(nodeDef);
        bool intact = inst == null || inst.intact;
        GUI.color = intact ? new Color(0.68f, 0.86f, 1.0f, 0.92f) : new Color(0.95f, 0.28f, 0.28f, 0.90f);
        Rect r = new(center.x - size * 0.5f, center.y - size * 0.5f, size, size);
        GUI.DrawTexture(r, AnatomyXRayTextures.SoftGlow);
        Text.Font = GameFont.Tiny;
        Text.Anchor = TextAnchor.MiddleCenter;
        GUI.color = intact ? Color.white : new Color(1f, 0.78f, 0.78f);
        Widgets.Label(r, intact ? tag : "×");
        GUI.color = Color.white;
    }

    static void DrawRectumColumn(Rect card, Pawn pawn, FluidAccessSnapshot snap)
    {
        bool present = BodyPortResolver.IsPortPhysicallyPresent(pawn, UnifiedBodyPort.Anus);
        float assim = LatexAssimilationSystem.GetPortAssimilationProgress(pawn, UnifiedBodyPort.Anus);
        ChamberVm vm = snap?.RectumChamber;
        float capMl = vm != null && vm.CapacityMl > 0.01f ? vm.CapacityMl : 1f;
        float occMl = vm?.OccupiedMl ?? 0f;
        float fill01 = Mathf.Clamp01(occMl / capMl);

        bool plugged = FluidInfusionUtility.IsChamberSealed(pawn, FluidInfusionChamber.Anus)
            || (PluggedHediffUtil.Def != null && pawn.health?.hediffSet?.HasHediff(PluggedHediffUtil.Def) == true);

        Color border = plugged ? ColEngorged
            : (assim >= 0.99f ? ColLatexGlow : ColCardBorder);

        var prevColor = GUI.color;
        var prevFont = Text.Font;
        var prevAnchor = Text.Anchor;
        try
        {
            UiFlowLayout.DrawBox(card, AnatomyXRayTextures.ColCardBg, border);
            DrawRadiographReticle(card);

            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = UiFlowLayout.ColAnusTitle;
            Widgets.Label(new Rect(card.x + 8f, card.y + 6f, card.width - 16f, 20f), "MilkCum.FluidAccessChamberAnusCum".Translate());

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.UpperRight;
            GUI.color = present ? UiFlowLayout.DetailText : UiFlowLayout.DetailRed;
            Widgets.Label(new Rect(card.x + 8f, card.y + 8f, card.width - 16f, 18f),
                present ? $"{occMl:0}/{capMl:0} mL" : "MilkCum.XRayMissing".Translate().ToString());

            if (!present)
            {
                Rect ghost = new(card.center.x - 52f, card.y + 52f, 104f, 118f);
                GUI.color = new Color(0.55f, 0.58f, 0.65f, 0.25f);
                GUI.DrawTexture(ghost, AnatomyXRayTextures.RectumRim);
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = UiFlowLayout.DetailRed;
                Widgets.Label(ghost, "MilkCum.XRayMissing".Translate() + "\n" + "MilkCum.XRayRegrowHint".Translate());
                return;
            }

            float h = Mathf.Min(card.width - 28f, 142f) * Mathf.Lerp(0.86f, 1.05f, fill01);
            float w = h * (128f / 144f);
            Rect rRect = new(card.center.x - w * 0.5f, card.y + 40f, w, h);

            Widgets.DrawBoxSolid(rRect, AnatomyXRayTextures.ColCavityVoid);
            if (fill01 > 0.005f)
            {
                Rect cav = new(rRect.x + w * 0.16f, rRect.y + h * 0.12f, w * 0.68f, h * 0.78f);
                DrawMultiFluidWaveFill(cav, vm?.Segments, fill01, 2.3f);
            }
            GUI.color = Color.white;
            GUI.DrawTexture(rRect, AnatomyXRayTextures.RectumCutout);

            if (assim > 0.02f)
            {
                GUI.color = new Color(ColLatexGlow.r, ColLatexGlow.g, ColLatexGlow.b, Mathf.Lerp(0.20f, 0.90f, assim));
                GUI.DrawTexture(rRect, AnatomyXRayTextures.RectumRim);
            }

            if (plugged)
            {
                Rect plugR = new(rRect.center.x - 16f, rRect.yMax - 36f, 32f, 42f);
                GUI.color = Color.white;
                GUI.DrawTexture(plugR, AnatomyXRayTextures.PlugSilhouette);
            }

            var flow = UiFlowLayout.FlowCursor.Init(new Rect(card.x + 6f, card.yMax - 25f, card.width - 12f, 20f), 18f, 4f, 2f);
            if (plugged) flow.Pill("MilkCum.XRayAnalPlugged".Translate(), UiFlowLayout.DetailGold);
            if (assim > 0.02f) flow.Pill($"{"MilkCum.XRayLatex".Translate()} {assim:P0}", UiFlowLayout.DetailPurple);
            if (BodyPortResolver.IsPortLocked(pawn, UnifiedBodyPort.Anus))
                flow.Pill("MilkCum.FluidAccessLockedShort".Translate(), UiFlowLayout.DetailRed);
        }
        finally
        {
            GUI.color = prevColor;
            Text.Font = prevFont;
            Text.Anchor = prevAnchor;
        }
    }

    static void DrawPelvicFooter(Rect footer, Pawn pawn, Pawn actor, FluidAccessSnapshot snap, Comp_PawnAnatomy anat, ref bool snapDirty)
    {
        var prevColor = GUI.color;
        var prevFont = Text.Font;
        var prevAnchor = Text.Anchor;
        try
        {
            UiFlowLayout.DrawBox(footer, UiFlowLayout.ColPanelBg, UiFlowLayout.ColCardBorder);
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = UiFlowLayout.DetailText;

            float bOcc = snap?.BladderChamber?.OccupiedMl ?? 0f;
            float bCap = snap?.BladderChamber?.CapacityMl ?? 0f;
            float wOcc = snap?.WombChamber?.OccupiedMl ?? 0f;
            float wCap = snap?.WombChamber?.CapacityMl ?? 0f;
            float rOcc = snap?.RectumChamber?.OccupiedMl ?? 0f;
            float rCap = snap?.RectumChamber?.CapacityMl ?? 0f;
            string line = "MilkCum.XRayPelvicSummary".Translate(
                bOcc.ToString("0"), bCap.ToString("0"),
                wOcc.ToString("0"), wCap.ToString("0"),
                rOcc.ToString("0"), rCap.ToString("0"));
            Widgets.Label(new Rect(footer.x + 8f, footer.y + 4f, footer.width - 16f, 20f), line);

            float rowY = footer.y + 27f;
            float rx = footer.xMax - 8f;

            if (CatheterUtility.TryGetActiveCatheter(pawn, out bool vOpen, out bool cLocked, out Thing bag, out BagHangPosition hang))
            {
                if (bag != null)
                {
                    BagHangPosition nextHang = hang == BagHangPosition.HighInfuse ? BagHangPosition.LowDrain : BagHangPosition.HighInfuse;
                    string hLab = "MilkCum.NhtMenuCatheterHang".Translate(Comp_Catheter.HangLabel(nextHang));
                    float hw = Mathf.Max(82f, Text.CalcSize(hLab).x + 14f);
                    rx -= hw;
                    if (UiFlowLayout.DrawButton(new Rect(rx, rowY, hw, 22f), hLab, UiBtnTone.Active))
                    {
                        AccessExecutor.TryDispatchPartControl(actor, pawn, cLocked, () =>
                        {
                            CatheterUtility.TrySetHang(pawn, nextHang, byKeyholder: true);
                            Window_ProducerRestrictions.NotifyStateChanged(pawn);
                        }, UnifiedBodyPort.Urethra);
                        snapDirty = true;
                    }
                    rx -= 6f;
                }

                bool nextValve = !vOpen;
                string vLab = (nextValve ? "MilkCum.NhtMenuCatheterOpen" : "MilkCum.NhtMenuCatheterClose").Translate();
                float vw = Mathf.Max(78f, Text.CalcSize(vLab).x + 14f);
                rx -= vw;
                if (UiFlowLayout.DrawButton(new Rect(rx, rowY, vw, 22f), vLab, vOpen ? UiBtnTone.Active : UiBtnTone.Base))
                {
                    AccessExecutor.TryDispatchPartControl(actor, pawn, cLocked, () =>
                    {
                        CatheterUtility.TrySetValve(pawn, nextValve, byKeyholder: true);
                        Window_ProducerRestrictions.NotifyStateChanged(pawn);
                    }, UnifiedBodyPort.Urethra);
                    snapDirty = true;
                }
                rx -= 6f;
            }

            Comp_NanoBodysuit nano = snap?.Nano;
            if (nano != null && nano.BodyForm != NanoBodyForm.None)
            {
                rx = TryAddOpeningButton(rx, rowY, pawn, actor, nano, NanoOpeningFlags.Anus, nano.OpenAnus, nano.AnusLocked,
                    UnifiedBodyPort.Anus, "MilkCum.NhtMenuOpenAnus", "MilkCum.NhtMenuCloseAnus", ref snapDirty);
                rx = TryAddOpeningButton(rx, rowY, pawn, actor, nano, NanoOpeningFlags.Genitals, nano.OpenGenitals, nano.GenitalsLocked,
                    UnifiedBodyPort.Genitals, "MilkCum.NhtMenuOpenGenitals", "MilkCum.NhtMenuCloseGenitals", ref snapDirty);
                TryAddOpeningButton(rx, rowY, pawn, actor, nano, NanoOpeningFlags.Urethra, nano.OpenUrethra, nano.UrethraLocked,
                    UnifiedBodyPort.Urethra, "MilkCum.NhtMenuOpenUrethra", "MilkCum.NhtMenuCloseUrethra", ref snapDirty);
            }
        }
        finally
        {
            GUI.color = prevColor;
            Text.Font = prevFont;
            Text.Anchor = prevAnchor;
        }
    }

    static float TryAddOpeningButton(
        float rx,
        float rowY,
        Pawn pawn,
        Pawn actor,
        Comp_NanoBodysuit nano,
        NanoOpeningFlags flag,
        bool isOpen,
        bool isLocked,
        UnifiedBodyPort port,
        string openKey,
        string closeKey,
        ref bool snapDirty)
    {
        if (!nano.HasOpeningCapability(flag)) return rx;
        bool nextOpen = !isOpen;
        string lbl = (nextOpen ? openKey : closeKey).Translate();
        float w = Mathf.Max(70f, Text.CalcSize(lbl).x + 12f);
        rx -= w;
        if (UiFlowLayout.DrawButton(new Rect(rx, rowY, w, 22f), lbl, isOpen ? UiBtnTone.Active : UiBtnTone.Base))
        {
            AccessExecutor.TryDispatchPartControl(actor, pawn, isLocked, () =>
            {
                if (flag == NanoOpeningFlags.Anus) nano.SetOpening(anus: nextOpen, byKeyholder: true, actor: actor);
                else if (flag == NanoOpeningFlags.Genitals) nano.SetOpening(genitals: nextOpen, byKeyholder: true, actor: actor);
                else if (flag == NanoOpeningFlags.Urethra) nano.SetOpening(urethra: nextOpen, byKeyholder: true, actor: actor);
                Window_ProducerRestrictions.NotifyStateChanged(pawn);
            }, port);
            snapDirty = true;
        }
        return rx - 6f;
    }

    static void DrawRadiographReticle(Rect r)
    {
        Color old = GUI.color;
        GUI.color = ColReticle;
        float step = 32f;
        for (float x = r.x + step; x < r.xMax; x += step)
            Widgets.DrawLineVertical(x, r.y + 1f, r.height - 2f);
        for (float y = r.y + step; y < r.yMax; y += step)
            Widgets.DrawLineHorizontal(r.x + 1f, y, r.width - 2f);
        GUI.color = old;
    }

    static void DrawFluidWaveFill(Rect cavity, float fill01, Color bottomCol, Color topCol, float boundary01, float phaseOffset)
    {
        const int cols = 20;
        float colW = cavity.width / cols;
        float t = Time.realtimeSinceStartup;
        float waveAmp = Mathf.Min(3.2f, cavity.height * 0.025f);
        float baseH = cavity.height * Mathf.Clamp01(fill01);

        for (int i = 0; i < cols; i++)
        {
            float wave = Mathf.Sin(t * 2.4f + i * 0.45f + phaseOffset) * waveAmp;
            float colH = Mathf.Clamp(baseH + wave, 0f, cavity.height);
            if (colH <= 0.5f) continue;

            float x = cavity.x + i * colW;
            float w = colW + 0.6f; // 微重叠防止接缝
            float hindCapH = cavity.height * boundary01;
            float hindH = Mathf.Min(colH, hindCapH);
            float foreH = colH - hindH;

            Widgets.DrawBoxSolid(new Rect(x, cavity.yMax - hindH, w, hindH), bottomCol);
            if (foreH > 0.4f)
                Widgets.DrawBoxSolid(new Rect(x, cavity.yMax - colH, w, foreH), topCol);
        }
    }

    static void DrawMultiFluidWaveFill(Rect cavity, IReadOnlyList<FluidSegmentVm> segments, float totalFill01, float phaseOffset)
    {
        if (segments == null || segments.Count == 0) return;
        const int cols = 16;
        float colW = cavity.width / cols;
        float t = Time.realtimeSinceStartup;
        float waveAmp = Mathf.Min(2.8f, cavity.height * 0.025f);

        float sumFrac = 0f;
        for (int s = 0; s < segments.Count; s++)
            sumFrac += Mathf.Max(0f, segments[s].Fraction);
        if (sumFrac <= 1e-4f) return;

        float scale = Mathf.Clamp01(totalFill01) / sumFrac;
        for (int i = 0; i < cols; i++)
        {
            float x = cavity.x + i * colW;
            float w = colW + 0.6f;
            float wave = Mathf.Sin(t * 2.3f + i * 0.50f + phaseOffset) * waveAmp;
            float y = cavity.yMax;
            for (int s = 0; s < segments.Count; s++)
            {
                FluidSegmentVm seg = segments[s];
                float h = Mathf.Max(0f, seg.Fraction) * scale * cavity.height;
                if (s == segments.Count - 1)
                    h = Mathf.Clamp(h + wave, 0f, Mathf.Max(0f, y - cavity.y));
                if (h <= 0.4f) continue;
                y -= h;
                Widgets.DrawBoxSolid(new Rect(x, y, w, h + 0.3f), seg.Color);
            }
        }
    }

    static void DrawAnimatedDropletsAlongPath(Vector2 p0, Vector2 p1, Vector2 p2, int count, float speed, Color col, bool reverse)
    {
        float now = Time.realtimeSinceStartup * speed;
        Color old = GUI.color;
        for (int i = 0; i < count; i++)
        {
            float u = Mathf.Repeat(now + i / (float)count, 1f);
            float t = reverse ? (1f - u) : u;
            float inv = 1f - t;
            Vector2 pos = inv * inv * p0 + 2f * inv * t * p1 + t * t * p2;
            float alpha = Mathf.Sin(u * Mathf.PI) * col.a;
            GUI.color = new Color(col.r, col.g, col.b, alpha);
            GUI.DrawTexture(new Rect(pos.x - 4.5f, pos.y - 5.5f, 9f, 11f), AnatomyXRayTextures.Droplet);
        }
        GUI.color = old;
    }

    static float DrawLegendSwatch(float x, float y, Color col, string label)
    {
        Widgets.DrawBoxSolid(new Rect(x, y + 3f, 9f, 9f), col);
        float w = Text.CalcSize(label).x + 6f;
        GUI.color = UiFlowLayout.DetailKey;
        Text.Anchor = TextAnchor.MiddleLeft;
        Widgets.Label(new Rect(x + 12f, y - 1f, w, 17f), label);
        return x + 12f + w;
    }

    static NanoPumpMode NextPumpMode(NanoPumpMode current) => current switch
    {
        NanoPumpMode.Off => NanoPumpMode.Basic,
        NanoPumpMode.Basic => NanoPumpMode.Forced,
        _ => NanoPumpMode.Off
    };

    static string PumpModeLabel(NanoPumpMode mode) => mode switch
    {
        NanoPumpMode.Off => "MilkCum.NhtPumpModeOff".Translate(),
        NanoPumpMode.Basic => "MilkCum.NhtPumpModeGentle".Translate(),
        _ => "MilkCum.NhtPumpModeForce".Translate()
    };
}
