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
using rjw;
using rjwex;
using UnityEngine;
using Verse;

namespace MilkCum.UI;

/// <summary>
/// 真实人体医学解剖动态 2D X 光画布（全窗 + Nice Health Tab 原地展开面板共用同一套渲染代码）：
/// - 乳腺矢状真实解剖图：前后奶双色波形、双色鸳鸯乳、舒适容量虚线、乳头缺失闭锁疤痕、乳腺炎热斑、泵吸液滴、乳胶膜。
/// - 骨盆一体化矢状真实解剖图：膀胱+男女异构尿道+导管动画 / 子宫+月经周期内膜+真实精液量+妊娠胎儿(3期)+排卵点+处女膜+塞具+寄生虫 / 前列腺+睾丸+结扎夹 / 直肠+肛塞 / 性交与榨精机插入动画。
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
    static readonly Color ColCardBorder = new(0.24f, 0.34f, 0.44f, 0.90f);
    static readonly Color ColMenstrualBlood = new(0.76f, 0.14f, 0.20f, 0.92f);

    static readonly StringBuilder TipSb = new(256);
    static readonly List<BreastPoolEntry> CompactScratch = new(8);
    static bool _pelvisPreferMale;

    // ─── 全窗入口：左右双乳 X 光 ─────────────────────────────────────────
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
        Rect rightCard = new(canvasRect.x, canvasRect.y, cardW, canvasRect.height);
        Rect leftCard = new(canvasRect.x + cardW + gap, canvasRect.y, cardW, canvasRect.height);

        DrawSingleBreastCard(rightCard, pawn, comp, snap, isLeft: false);
        DrawSingleBreastCard(leftCard, pawn, comp, snap, isLeft: true);

        DrawMammaryFooter(footerRect, pawn, actor, snap, ref snapDirty);
    }

    // ─── Nice Health Tab 原地紧凑面板：单侧真实乳腺 ──────────────────────
    internal static void DrawCompactMammaryPanel(Rect rect, Pawn pawn, bool isLeft)
    {
        AnatomyXRayTextures.EnsureInitialized();
        var comp = pawn?.CompMilkCumMilkable();
        if (pawn == null) return;

        bool realLeaf = pawn.HasRealBreastLeafParts();
        bool missingBreast = realLeaf && pawn.IsBreastSideMissing(isLeft);
        bool missingNipple = !missingBreast && realLeaf && pawn.IsNippleSideMissing(isLeft);
        float assim = LatexAssimilationSystem.GetPortAssimilationProgress(
            pawn, isLeft ? UnifiedBodyPort.LeftBreast : UnifiedBodyPort.RightBreast);

        float fullMl = 0f, baseCapMl = 0f, stretchCapMl = 0f;
        bool hasMastitis = false;
        Color milkTint = Color.white;
        if (comp != null && pawn.IsLactating())
        {
            pawn.GetBreastPoolEntries(CompactScratch);
            for (int i = 0; i < CompactScratch.Count; i++)
            {
                var e = CompactScratch[i];
                if (e.IsLeft != isLeft) continue;
                float f = comp.GetFullnessForKey(e.Key);
                fullMl += BreastVolumeMath.PoolUnitsToMl(f);
                baseCapMl += BreastVolumeMath.PoolUnitsToMl(e.Capacity);
                stretchCapMl += BreastVolumeMath.PoolUnitsToMl(e.Capacity * Mathf.Max(1f, e.StretchCapFactor));
                if (comp.MastitisInflamedSides != null && comp.MastitisInflamedSides.Contains(e.Key))
                    hasMastitis = true;
                var def = comp.ResolveMilkDefForSide(e.Key);
                if (def?.graphicData?.color != null) milkTint = def.graphicData.color;
            }
        }

        float stretchFill01 = baseCapMl > 0.01f ? Mathf.Clamp01(fullMl / Mathf.Max(baseCapMl, stretchCapMl, 1f)) : 0f;
        bool pumping = IsBreastPumpActive(pawn, missingBreast, missingNipple, baseCapMl > 0.01f);

        float sz = Mathf.Min(rect.width - 4f, rect.height - 20f);
        Rect art = new(rect.center.x - sz * 0.5f, rect.y + 2f, sz, sz);
        DrawRealMammaryArtwork(art, isLeft, missingBreast, missingNipple, hasMastitis, pumping, stretchFill01,
            baseCapMl > 0.01f ? Mathf.Clamp01(baseCapMl / Mathf.Max(baseCapMl, stretchCapMl, 1f)) : 0f,
            assim, milkTint);

        Text.Font = GameFont.Tiny;
        Text.Anchor = TextAnchor.MiddleCenter;
        GUI.color = missingBreast ? UiFlowLayout.DetailRed : UiFlowLayout.DetailText;
        string lbl = missingBreast
            ? "MilkCum.XRayMissing".Translate().ToString()
            : $"{(isLeft ? "L" : "R")} {fullMl:0}/{baseCapMl:0} mL";
        Widgets.Label(new Rect(rect.x, rect.yMax - 18f, rect.width, 18f), lbl);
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

        float fullMl = 0f, baseCapMl = 0f, stretchCapMl = 0f, otherCapMl = 0f;
        bool hasMastitis = false;
        int pairCount = 0;
        string milkLabel = null, milkDefName = null, otherMilkDefName = null;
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
        float comfortFrac = lactating && stretchCapMl > baseCapMl * 1.05f ? Mathf.Clamp01(baseCapMl / Mathf.Max(1f, stretchCapMl)) : 0f;
        bool engorged = comfortRatio > 1.02f;
        bool pumpingActive = IsBreastPumpActive(pawn, missingBreast, missingNipple, lactating);

        Color borderCol = hasMastitis ? ColMastitis
            : (assim >= 0.99f ? ColLatexGlow
            : (engorged ? ColEngorged : ColCardBorder));

        var prevColor = GUI.color;
        var prevFont = Text.Font;
        var prevAnchor = Text.Anchor;
        try
        {
            UiFlowLayout.DrawBox(card, AnatomyXRayTextures.ColCardBg, borderCol);

            // 顶部标题与读数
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

            float artAvail = Mathf.Min(card.width - 16f, card.height - 68f);
            Rect artRect = new(
                card.center.x - artAvail * 0.5f,
                card.y + 38f + (card.height - 66f - artAvail) * 0.5f,
                artAvail,
                artAvail);

            DrawRealMammaryArtwork(artRect, isLeft, missingBreast, missingNipple, hasMastitis,
                pumpingActive, stretchFill01, comfortFrac, assim, milkTint);

            // 底部徽章
            var flow = UiFlowLayout.FlowCursor.Init(new Rect(card.x + 8f, card.yMax - 24f, card.width - 16f, 20f), 18f, 4f, 2f);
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

        TipSb.Clear();
        TipSb.Append((isLeft ? "MilkCum.PoolLeftBreast" : "MilkCum.PoolRightBreast").Translate());
        if (missingBreast) TipSb.AppendLine().Append("MilkCum.NhtTipMissing".Translate());
        else if (lactating)
        {
            TipSb.AppendLine().Append($"{fullMl:0.0} / {baseCapMl:0.0} mL ({comfortRatio:P0})");
            if (stretchCapMl > baseCapMl * 1.02f) TipSb.AppendLine().Append($"Max: {stretchCapMl:0.0} mL");
            if (missingNipple) TipSb.AppendLine().Append("MilkCum.NhtTipNippleMissing".Translate());
            if (hasMastitis) TipSb.AppendLine().Append("MilkCum.NhtTipMastitis".Translate());
        }
        if (assim > 0.01f) TipSb.AppendLine().Append($"{"MilkCum.XRayLatex".Translate()}: {assim:P0}");
        TooltipHandler.TipRegion(card, TipSb.ToString());
    }

    static void DrawRealMammaryArtwork(
        Rect artRect,
        bool isLeft,
        bool missingBreast,
        bool missingNipple,
        bool hasMastitis,
        bool pumpingActive,
        float stretchFill01,
        float comfortFrac,
        float assim,
        Color milkTint)
    {
        Texture2D realTex = isLeft ? AnatomyXRayTextures.RealMammaryCutoutL : AnatomyXRayTextures.RealMammaryCutoutR;
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.realtimeSinceStartup * 3.4f + (isLeft ? 1.2f : 0f));

        if (missingBreast)
        {
            GUI.color = new Color(0.55f, 0.58f, 0.65f, 0.25f);
            GUI.DrawTexture(artRect, realTex ?? (isLeft ? AnatomyXRayTextures.BreastRimLeft : AnatomyXRayTextures.BreastRimRight));
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = UiFlowLayout.DetailRed;
            Widgets.Label(artRect, "MilkCum.XRayMissing".Translate() + "\n" + "MilkCum.XRayRegrowHint".Translate());
            return;
        }

        // 腺泡腔体坐标（与 XRay_Mammary_Cutout_L.png 像素校准一致；右乳水平镜像）
        Rect glandBox = isLeft
            ? new Rect(artRect.x + artRect.width * 0.39f, artRect.y + artRect.height * 0.31f, artRect.width * 0.39f, artRect.height * 0.45f)
            : new Rect(artRect.x + artRect.width * 0.22f, artRect.y + artRect.height * 0.31f, artRect.width * 0.39f, artRect.height * 0.45f);

        // 1) 腺体暗底
        Widgets.DrawBoxSolid(glandBox, AnatomyXRayTextures.ColCavityVoid);

        // 2) 动态前后奶分层波形（可叠加双色鸳鸯乳染色）
        if (stretchFill01 > 0.005f)
        {
            Color foreCol = ColForemilk;
            Color hindCol = ColHindmilk;
            if (Mathf.Abs(milkTint.r - 1f) + Mathf.Abs(milkTint.g - 1f) + Mathf.Abs(milkTint.b - 1f) > 0.15f)
            {
                foreCol = Color.Lerp(ColForemilk, milkTint, 0.45f);
                hindCol = Color.Lerp(ColHindmilk, milkTint, 0.30f);
            }
            DrawFluidWaveFill(glandBox, stretchFill01, hindCol, foreCol, boundary01: 0.45f, phaseOffset: isLeft ? 1.7f : 0f);
        }

        // 3) 真实乳腺解剖 PNG 镂空层（务必 Color.white 确保无缝）
        GUI.color = Color.white;
        if (realTex != null)
            GUI.DrawTexture(artRect, realTex);
        else
            GUI.DrawTexture(artRect, isLeft ? AnatomyXRayTextures.BreastCutoutLeft : AnatomyXRayTextures.BreastCutoutRight);

        // 4) 舒适容量虚线
        if (comfortFrac > 0.05f && comfortFrac < 0.99f)
        {
            float cy = glandBox.yMax - glandBox.height * comfortFrac;
            GUI.color = new Color(1f, 0.84f, 0.35f, 0.58f);
            Widgets.DrawLineHorizontal(glandBox.x + glandBox.width * 0.08f, cy, glandBox.width * 0.72f);
        }

        // 5) 乳腺炎脉冲热斑
        if (hasMastitis)
        {
            float mp = 0.25f + 0.16f * Mathf.Sin(Time.realtimeSinceStartup * 4.6f);
            GUI.color = new Color(ColMastitis.r, ColMastitis.g, ColMastitis.b, mp);
            GUI.DrawTexture(glandBox.ContractedBy(glandBox.width * 0.08f), AnatomyXRayTextures.SoftGlow);
        }

        // 6) 活体乳胶膜光泽
        if (assim > 0.02f)
        {
            float la = Mathf.Lerp(0.14f, 0.44f, assim) * (assim >= 0.99f ? (0.82f + 0.18f * pulse) : 1f);
            GUI.color = new Color(ColLatexGlow.r, ColLatexGlow.g, ColLatexGlow.b, la);
            GUI.DrawTexture(glandBox, AnatomyXRayTextures.SoftGlow);
        }

        // 7) 乳头顶点：Option B 缺失闭锁疤痕 or 泵吸液滴
        Vector2 apex = new(
            artRect.x + artRect.width * (isLeft ? 0.785f : 0.215f),
            artRect.y + artRect.height * 0.550f);
        if (missingNipple)
        {
            GUI.color = new Color(1f, 0.42f, 0.20f, 0.35f + 0.28f * pulse);
            GUI.DrawTexture(new Rect(apex.x - 18f, apex.y - 18f, 36f, 36f), AnatomyXRayTextures.SoftGlow);
            GUI.color = new Color(0.95f, 0.24f, 0.22f, 0.95f);
            Widgets.DrawBoxSolid(new Rect(apex.x - 2f, apex.y - 9f, 4f, 18f), GUI.color);
        }
        else if (pumpingActive)
        {
            Vector2 p1 = new(apex.x + (isLeft ? 14f : -14f), apex.y + 3f);
            Vector2 p2 = new(apex.x + (isLeft ? 26f : -26f), apex.y + 20f);
            DrawAnimatedDropletsAlongPath(apex, p1, p2, 4, 1.35f, ColForemilk, reverse: false);
        }
        GUI.color = Color.white;
    }

    // ─── 全窗入口：一体化真实骨盆三腔室矢状 X 光 ──────────────────────────
    public static void DrawPelvicXRay(
        Rect canvasRect,
        Rect footerRect,
        Pawn pawn,
        Pawn actor,
        FluidAccessSnapshot snap,
        ref bool snapDirty)
    {
        AnatomyXRayTextures.EnsureInitialized();

        bool hasVagina = snap?.ShowGenitalsVagina == true;
        bool hasPenis = snap?.ShowGenitalsSemen == true;
        bool showMale = hasPenis && (!hasVagina || _pelvisPreferMale);

        float sideW = Mathf.Clamp(canvasRect.width * 0.32f, 168f, 220f);
        float gap = 8f;
        Rect artCard = new(canvasRect.x, canvasRect.y, canvasRect.width - sideW - gap, canvasRect.height);
        Rect sideCard = new(artCard.xMax + gap, canvasRect.y, sideW, canvasRect.height);

        var prevColor = GUI.color;
        var prevFont = Text.Font;
        var prevAnchor = Text.Anchor;
        try
        {
            UiFlowLayout.DrawBox(artCard, AnatomyXRayTextures.ColCardBg, ColCardBorder);

            // 方向引导 & 双性视角切换按钮
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = UiFlowLayout.DetailKey;
            Widgets.Label(new Rect(artCard.x + 8f, artCard.y + 4f, artCard.width - 108f, 18f), "MilkCum.XRayPelvicOrientation".Translate());

            if (hasVagina && hasPenis)
            {
                string toggleLab = (showMale ? "MilkCum.XRayPelvicViewMale" : "MilkCum.XRayPelvicViewFemale").Translate();
                if (UiFlowLayout.DrawButton(new Rect(artCard.xMax - 92f, artCard.y + 3f, 84f, 20f), toggleLab, UiBtnTone.Purple))
                    _pelvisPreferMale = !_pelvisPreferMale;
            }

            // 4:3 保持真实医学解剖比例居中绘制
            float maxW = artCard.width - 12f;
            float maxH = artCard.height - 28f;
            float w = maxW;
            float h = w * 0.75f;
            if (h > maxH) { h = maxH; w = h * (4f / 3f); }
            Rect imgRect = new(artCard.center.x - w * 0.5f, artCard.y + 24f + (maxH - h) * 0.5f, w, h);

            MenstruationCompat.MenstruationVisualSnapshot mSnap = hasVagina
                ? MenstruationCompat.ReadVisualSnapshot(pawn)
                : default;

            DrawRealPelvicArtwork(imgRect, pawn, snap, mSnap, showMale, compact: false);

            // 右侧三腔室数值侧栏
            DrawPelvicSidebar(sideCard, pawn, snap, mSnap, showMale);
        }
        finally
        {
            GUI.color = prevColor;
            Text.Font = prevFont;
            Text.Anchor = prevAnchor;
        }

        DrawPelvicFooter(footerRect, pawn, actor, snap, ref snapDirty);
    }

    // ─── Nice Health Tab 原地紧凑面板：真实骨盆矢状图 ──────────────────────
    internal static void DrawCompactPelvicPanel(Rect rect, Pawn pawn, bool forceMale)
    {
        AnatomyXRayTextures.EnsureInitialized();
        if (pawn == null) return;
        var snap = FluidAccessSnapshot.Build(pawn, pawn.CompMilkCumMilkable());
        bool hasVagina = snap.ShowGenitalsVagina;
        bool hasPenis = snap.ShowGenitalsSemen;
        bool showMale = hasPenis && (!hasVagina || forceMale);
        MenstruationCompat.MenstruationVisualSnapshot mSnap = hasVagina
            ? MenstruationCompat.ReadVisualSnapshot(pawn)
            : default;

        float maxW = rect.width;
        float maxH = rect.height - 18f;
        float w = maxW;
        float h = w * 0.75f;
        if (h > maxH) { h = maxH; w = h * (4f / 3f); }
        Rect imgRect = new(rect.center.x - w * 0.5f, rect.y + (maxH - h) * 0.5f, w, h);

        DrawRealPelvicArtwork(imgRect, pawn, snap, mSnap, showMale, compact: true);

        Text.Font = GameFont.Tiny;
        Text.Anchor = TextAnchor.MiddleCenter;
        GUI.color = UiFlowLayout.DetailKey;
        string footer = mSnap.Available && !showMale
            ? $"{mSnap.StageLabel} · {mSnap.TotalCumMl:0.#} mL"
            : $"B:{snap.BladderChamber.OccupiedMl:0} · W:{snap.WombChamber.OccupiedMl:0} · R:{snap.RectumChamber.OccupiedMl:0}";
        Widgets.Label(new Rect(rect.x, rect.yMax - 18f, rect.width, 18f), footer);
    }

    static void DrawRealPelvicArtwork(
        Rect imgRect,
        Pawn pawn,
        FluidAccessSnapshot snap,
        MenstruationCompat.MenstruationVisualSnapshot mSnap,
        bool showMale,
        bool compact)
    {
        Texture2D cutout = showMale ? AnatomyXRayTextures.RealPelvisMaleCutout : AnatomyXRayTextures.RealPelvisFemaleCutout;
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.realtimeSinceStartup * 3.0f);

        // 1) 各真实腔室校准 UV 盒
        Rect bladderBox = showMale
            ? SubRect(imgRect, 0.378f, 0.392f, 0.545f, 0.519f)
            : SubRect(imgRect, 0.344f, 0.515f, 0.495f, 0.679f);
        Rect rectumBox = showMale
            ? SubRect(imgRect, 0.553f, 0.350f, 0.681f, 0.679f)
            : SubRect(imgRect, 0.570f, 0.379f, 0.703f, 0.719f);
        Rect uterusBox = SubRect(imgRect, 0.441f, 0.392f, 0.598f, 0.740f);

        // 2) 底层腔室暗底 + 动态波形多液种填充（画在镂空 PNG 背面，自动被真实器官内壁裁切！）
        DrawChamberLumen(bladderBox, snap?.BladderChamber, 0.4f);
        DrawChamberLumen(rectumBox, snap?.RectumChamber, 2.2f);
        if (!showMale)
        {
            Widgets.DrawBoxSolid(uterusBox, AnatomyXRayTextures.ColCavityVoid);
            float wombfill = snap?.WombChamber != null && snap.WombChamber.CapacityMl > 0.01f
                ? Mathf.Clamp01(snap.WombChamber.OccupiedMl / snap.WombChamber.CapacityMl)
                : 0f;
            if (wombfill > 0.005f)
                DrawMultiFluidWaveFill(uterusBox, snap.WombChamber.Segments, wombfill, 1.1f);

            // 融合月经系统真实精液量与经血
            if (mSnap.Available && (mSnap.TotalCumPercent > 0.005f || mSnap.IsBleeding))
            {
                float pct = mSnap.IsBleeding ? Mathf.Max(mSnap.TotalCumPercent, 0.16f) : mSnap.TotalCumPercent;
                Color mix = mSnap.IsBleeding ? Color.Lerp(ColMenstrualBlood, mSnap.MixtureColor, 0.35f) : mSnap.MixtureColor;
                mix.a = 0.88f;
                DrawFluidWaveFill(uterusBox, pct, mix, new Color(mix.r, mix.g, mix.b, 0.72f), boundary01: 0.65f, phaseOffset: 1.5f);
            }
        }

        // 3) 真实骨盆矢状 PNG 镂空图（务必 Color.white 确保无缝）
        GUI.color = Color.white;
        if (cutout != null)
            GUI.DrawTexture(imgRect, cutout);

        // 4) 女性专属叠加：子宫内膜充血光晕 / 排卵卵泡 / 真实妊娠胎儿 / 处女膜 / 阴道塞 / 寄生虫
        if (!showMale)
        {
            // 月经周期内膜微晕
            if (mSnap.Available)
            {
                Color endoCol = mSnap.StageName switch
                {
                    "Bleeding" => new Color(0.86f, 0.16f, 0.22f, 0.26f),
                    "Luteal" => new Color(0.95f, 0.42f, 0.56f, 0.20f),
                    "Ovulatory" => new Color(1.00f, 0.68f, 0.74f, 0.22f),
                    _ => new Color(0.95f, 0.56f, 0.66f, 0.12f),
                };
                GUI.color = endoCol;
                GUI.DrawTexture(uterusBox.ExpandedBy(4f), AnatomyXRayTextures.SoftGlow);

                // 排卵 / 卵子微光点（右侧输卵管/卵巢位置）
                if (mSnap.IsOvulating)
                {
                    Vector2 ov = Pt(imgRect, 0.475f, 0.275f);
                    GUI.color = new Color(1.00f, 0.92f, 0.58f, 0.65f + 0.35f * pulse);
                    GUI.DrawTexture(new Rect(ov.x - 6f, ov.y - 6f, 12f, 12f), AnatomyXRayTextures.SoftGlow);
                }
            }

            // 真实妊娠胎儿 3 期动态显示（兼容 Biotech / RJW / Menstruation 多胎 / 虫卵）
            float pregProg = GetPregnancyInfo(pawn, out int babyCount, out bool isEgg);
            if (pregProg > 0.005f)
            {
                Texture2D fTex = pregProg < 0.25f
                    ? AnatomyXRayTextures.FetusEarly
                    : (pregProg < 0.65f ? AnatomyXRayTextures.FetusMid : AnatomyXRayTextures.FetusLate);
                float fScale = Mathf.Lerp(0.45f, 1.08f, pregProg) * (1f + 0.025f * pulse);
                float fSize = Mathf.Min(uterusBox.width, uterusBox.height) * fScale * 1.1f;
                Vector2 fCenter = Pt(imgRect, 0.472f, 0.445f);
                GUI.color = new Color(1.0f, 0.86f, 0.50f, 0.22f + 0.14f * pulse);
                GUI.DrawTexture(new Rect(fCenter.x - fSize * 0.68f, fCenter.y - fSize * 0.68f, fSize * 1.36f, fSize * 1.36f), AnatomyXRayTextures.SoftGlow);
                GUI.color = isEgg ? new Color(0.82f, 0.96f, 0.65f, 0.95f) : Color.white;
                if (fTex != null)
                    GUI.DrawTexture(new Rect(fCenter.x - fSize * 0.5f, fCenter.y - fSize * 0.5f, fSize, fSize), fTex);
                if (!compact && babyCount > 1)
                    UiFlowLayout.DrawPill(new Rect(fCenter.x + fSize * 0.25f, fCenter.y - fSize * 0.45f, 30f, 15f), $"×{babyCount}", UiFlowLayout.DetailGold);
            }

            // 处女膜指示条（同步 rjw-sexperience）
            var anat = pawn.GetAnatomyComp();
            if (anat?.HasIntactHymen() == true)
            {
                Vector2 hy = Pt(imgRect, 0.515f, 0.708f);
                Widgets.DrawBoxSolid(new Rect(hy.x - 8f, hy.y - 1.5f, 16f, 3f), ColHymen);
            }

            // 阴道塞
            if (FluidInfusionUtility.HasVaginalPlug(pawn))
            {
                Vector2 vp = Pt(imgRect, 0.530f, 0.685f);
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(vp.x - 9f, vp.y - 14f, 18f, 24f), AnatomyXRayTextures.PlugSilhouette);
            }

            // 寄生虫孢子（Gonadz）
            int parasites = GonadzCompat.CountWombOrGonadParasites(pawn);
            if (parasites > 0)
            {
                float pp = 0.60f + 0.35f * Mathf.Sin(Time.realtimeSinceStartup * 4.5f);
                GUI.color = new Color(0.92f, 0.14f, 0.18f, pp);
                int dots = Mathf.Min(4, parasites);
                for (int i = 0; i < dots; i++)
                {
                    Vector2 sp = Pt(imgRect, 0.475f + (i - (dots - 1) * 0.5f) * 0.025f, 0.44f + (i % 2 == 0 ? -0.02f : 0.02f));
                    GUI.DrawTexture(new Rect(sp.x - 5f, sp.y - 5f, 10f, 10f), AnatomyXRayTextures.SoftGlow);
                }
            }
        }
        else
        {
            // 男性结扎夹（精确定位输精管中段）
            if (GenitalStateSync.IsVasectomized(pawn))
            {
                Vector2 vc = Pt(imgRect, 0.335f, 0.565f);
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(vc.x - 10f, vc.y - 10f, 20f, 20f), AnatomyXRayTextures.ClampRing);
            }
        }

        // 5) 肛塞剪影
        bool analPlugged = FluidInfusionUtility.IsChamberSealed(pawn, FluidInfusionChamber.Anus)
            || (PluggedHediffUtil.Def != null && pawn.health?.hediffSet?.HasHediff(PluggedHediffUtil.Def) == true);
        if (analPlugged)
        {
            Vector2 ap = showMale ? Pt(imgRect, 0.578f, 0.660f) : Pt(imgRect, 0.595f, 0.695f);
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(ap.x - 9f, ap.y - 13f, 18f, 24f), AnatomyXRayTextures.PlugSilhouette);
        }

        // 6) 导尿管沿真实尿道路径的流动液滴（女直短 / 男 S 形弯曲）
        if (CatheterUtility.IsFlowPathActive(pawn, out BagHangPosition activeHang))
        {
            bool reverse = activeHang == BagHangPosition.HighInfuse;
            if (showMale)
            {
                DrawAnimatedDropletsAlongPath(
                    Pt(imgRect, 0.475f, 0.495f),
                    Pt(imgRect, 0.455f, 0.640f),
                    Pt(imgRect, 0.280f, 0.640f),
                    4, 1.1f, ColCatheter, reverse);
            }
            else
            {
                DrawAnimatedDropletsAlongPath(
                    Pt(imgRect, 0.435f, 0.645f),
                    Pt(imgRect, 0.425f, 0.715f),
                    Pt(imgRect, 0.405f, 0.775f),
                    3, 1.2f, ColCatheter, reverse);
            }
        }

        // 7) 实时性交 / 榨精机插入动画（沿真实阴道/肛门轴线往复滑动）
        if (!showMale)
            DrawLivePenetrationIfActive(imgRect, pawn);

        // 8) 乳胶同化腔壁微光
        float uAssim = LatexAssimilationSystem.GetPortAssimilationProgress(pawn, UnifiedBodyPort.Urethra);
        float gAssim = LatexAssimilationSystem.GetPortAssimilationProgress(pawn, UnifiedBodyPort.Genitals);
        float aAssim = LatexAssimilationSystem.GetPortAssimilationProgress(pawn, UnifiedBodyPort.Anus);
        if (uAssim > 0.05f) { GUI.color = new Color(ColLatexGlow.r, ColLatexGlow.g, ColLatexGlow.b, uAssim * 0.24f); GUI.DrawTexture(bladderBox, AnatomyXRayTextures.SoftGlow); }
        if (!showMale && gAssim > 0.05f) { GUI.color = new Color(ColLatexGlow.r, ColLatexGlow.g, ColLatexGlow.b, gAssim * 0.24f); GUI.DrawTexture(uterusBox, AnatomyXRayTextures.SoftGlow); }
        if (aAssim > 0.05f) { GUI.color = new Color(ColLatexGlow.r, ColLatexGlow.g, ColLatexGlow.b, aAssim * 0.24f); GUI.DrawTexture(rectumBox, AnatomyXRayTextures.SoftGlow); }
        GUI.color = Color.white;
    }

    static void DrawLivePenetrationIfActive(Rect imgRect, Pawn pawn)
    {
        if (AnatomyXRayTextures.PenetrationShaft == null || pawn == null) return;
        string jobName = pawn.CurJobDef?.defName ?? "";
        bool isFm = jobName.IndexOf("FuckMachine", StringComparison.OrdinalIgnoreCase) >= 0;
        bool isSex = isFm
            || jobName.IndexOf("Sex", StringComparison.OrdinalIgnoreCase) >= 0
            || jobName.IndexOf("Lovin", StringComparison.OrdinalIgnoreCase) >= 0
            || RimworldAnimationsCompat.IsPawnAnimating(pawn);
        if (!isSex) return;

        bool isAnal = jobName.IndexOf("Anal", StringComparison.OrdinalIgnoreCase) >= 0;
        float speed = isFm ? 4.8f : 3.2f;
        float stroke = 0.5f + 0.5f * Mathf.Sin(Time.realtimeSinceStartup * speed);
        Vector2 entry = isAnal ? Pt(imgRect, 0.598f, 0.745f) : Pt(imgRect, 0.505f, 0.775f);
        float angleDeg = isAnal ? 14f : 26f;
        float travel = imgRect.height * 0.11f * stroke;
        float shaftW = imgRect.width * 0.068f;
        float shaftH = imgRect.height * 0.21f;

        var prevMatrix = GUI.matrix;
        var prevColor = GUI.color;
        try
        {
            GUIUtility.RotateAroundPivot(angleDeg, entry);
            GUI.color = isFm ? new Color(0.58f, 0.88f, 0.98f, 0.88f) : new Color(1f, 0.92f, 0.94f, 0.90f);
            Rect r = new(entry.x - shaftW * 0.5f, entry.y - shaftH * 0.45f - travel, shaftW, shaftH);
            GUI.DrawTexture(r, AnatomyXRayTextures.PenetrationShaft);
        }
        finally
        {
            GUI.matrix = prevMatrix;
            GUI.color = prevColor;
        }
    }

    static void DrawPelvicSidebar(
        Rect card,
        Pawn pawn,
        FluidAccessSnapshot snap,
        MenstruationCompat.MenstruationVisualSnapshot mSnap,
        bool showMale)
    {
        UiFlowLayout.DrawBox(card, UiFlowLayout.ColPanelBg, ColCardBorder);
        float x = card.x + 8f;
        float w = card.width - 16f;
        float y = card.y + 8f;

        // 膀胱
        var bVm = snap?.BladderChamber;
        float bOcc = bVm?.OccupiedMl ?? 0f;
        float bCap = Mathf.Max(1f, bVm?.CapacityMl ?? 1000f);
        UiFlowLayout.DrawMiniBar(new Rect(x, y, w, 18f), bOcc / bCap, UiFlowLayout.FluidUrineColor,
            "MilkCum.FluidAccessChamberBladder".Translate(), $"{bOcc:0}/{bCap:0}");
        y += 22f;
        Text.Font = GameFont.Tiny;
        GUI.color = UiFlowLayout.DetailKey;
        var anat = pawn.GetAnatomyComp();
        float uCoeff = (anat != null && anat.HasActiveNodes && anat.GetActiveUrethraFlowCoeff() > 0.01f) ? anat.GetActiveUrethraFlowCoeff() : 1f;
        Widgets.Label(new Rect(x, y, w, 16f), (showMale ? "MilkCum.XRayUrethraMale" : "MilkCum.XRayUrethraFemale").Translate(uCoeff.ToString("0.0#")));
        y += 22f;

        // 子宫 / 月经 / 妊娠
        if (!showMale && snap?.ShowGenitalsVagina == true)
        {
            var wVm = snap.WombChamber;
            float wOcc = wVm?.OccupiedMl ?? 0f;
            float wCap = Mathf.Max(1f, wVm?.CapacityMl ?? 100f);
            UiFlowLayout.DrawMiniBar(new Rect(x, y, w, 18f), wOcc / wCap, UiFlowLayout.FluidGirlCumColor,
                "MilkCum.FluidAccessChamberWomb".Translate(), $"{wOcc:0}/{wCap:0}");
            y += 22f;

            if (mSnap.Available)
            {
                GUI.color = mSnap.IsBleeding ? UiFlowLayout.DetailRed : (mSnap.IsOvulating ? UiFlowLayout.DetailGold : UiFlowLayout.DetailText);
                Widgets.Label(new Rect(x, y, w, 16f), $"{mSnap.StageLabel} · {mSnap.TotalCumMl:0.#}/{mSnap.CumCapacityMl:0} mL");
                y += 17f;
            }
            float preg = GetPregnancyInfo(pawn, out int babies, out bool isEgg);
            if (preg > 0.005f)
            {
                GUI.color = isEgg ? UiFlowLayout.DetailGreen : UiFlowLayout.DetailGold;
                Widgets.Label(new Rect(x, y, w, 16f), $"{(isEgg ? "Egg" : "MilkCum.XRayPregnant".Translate().ToString())} {preg:P0}" + (babies > 1 ? $" ×{babies}" : ""));
                y += 17f;
            }
            if (anat?.HasIntactHymen() == true)
            {
                GUI.color = ColHymen;
                Widgets.Label(new Rect(x, y, w, 16f), "MilkCum.XRayHymenIntact".Translate());
                y += 17f;
            }
            int par = GonadzCompat.CountWombOrGonadParasites(pawn);
            if (par > 0)
            {
                GUI.color = UiFlowLayout.DetailRed;
                Widgets.Label(new Rect(x, y, w, 16f), "MilkCum.XRayParasiteCount".Translate(par));
                y += 17f;
            }
            y += 6f;
        }

        // 男性睾丸活力 / 结扎
        if (showMale || snap?.ShowGenitalsSemen == true)
        {
            bool vas = GenitalStateSync.IsVasectomized(pawn);
            float vit = Mathf.Clamp01(GenitalStateSync.ComputeSpermVitality(pawn));
            UiFlowLayout.DrawMiniBar(new Rect(x, y, w, 18f), vit, vas ? UiFlowLayout.DetailRed : UiFlowLayout.DetailBlue,
                "", vas ? "MilkCum.XRayVasectomized".Translate().ToString() : "MilkCum.XRaySpermVitality".Translate(vit.ToStringPercent()).ToString());
            y += 24f;
        }

        // 直肠
        var rVm = snap?.RectumChamber;
        float rOcc = rVm?.OccupiedMl ?? 0f;
        float rCap = Mathf.Max(1f, rVm?.CapacityMl ?? 500f);
        UiFlowLayout.DrawMiniBar(new Rect(x, y, w, 18f), rOcc / rCap, UiFlowLayout.DetailPurple,
            "MilkCum.FluidAccessChamberAnusCum".Translate(), $"{rOcc:0}/{rCap:0}");
        y += 22f;

        if (FluidInfusionUtility.IsChamberSealed(pawn, FluidInfusionChamber.Anus))
        {
            GUI.color = UiFlowLayout.DetailGold;
            Widgets.Label(new Rect(x, y, w, 16f), "MilkCum.XRayAnalPlugged".Translate());
        }
        GUI.color = Color.white;
    }

    static void DrawChamberLumen(Rect box, ChamberVm vm, float phase)
    {
        Widgets.DrawBoxSolid(box, AnatomyXRayTextures.ColCavityVoid);
        if (vm == null || vm.CapacityMl <= 0.01f || vm.OccupiedMl <= 0.05f) return;
        DrawMultiFluidWaveFill(box, vm.Segments, Mathf.Clamp01(vm.OccupiedMl / vm.CapacityMl), phase);
    }

    static float GetPregnancyInfo(Pawn pawn, out int babyCount, out bool isEgg)
    {
        babyCount = 0;
        isEgg = false;
        var list = pawn?.health?.hediffSet?.hediffs;
        if (list == null) return 0f;
        float max = 0f;
        for (int i = 0; i < list.Count; i++)
        {
            Hediff h = list[i];
            if (h is Hediff_Pregnant hp && hp.Severity > max)
            {
                max = hp.Severity;
                babyCount = 1;
                isEgg = false;
            }
            else if (h is Hediff_BasePregnancy bp && bp.Severity > max)
            {
                max = bp.Severity;
                babyCount = Mathf.Max(1, bp.babies?.Count ?? 1);
                isEgg = false;
            }
            else if (h is Hediff_InsectEgg egg)
            {
                float p = Mathf.Clamp01(egg.GestationProgress);
                if (p > max) { max = p; babyCount = Mathf.Max(1, babyCount + 1); isEgg = true; }
            }
        }
        return Mathf.Clamp01(max);
    }

    static bool IsBreastPumpActive(Pawn pawn, bool missingBreast, bool missingNipple, bool lactating)
    {
        if (missingBreast || missingNipple || !lactating) return false;
        var portable = Comp_PortableBreastPump.GetWornBreastPump(pawn)?.TryGetComp<Comp_PortableBreastPump>();
        if (portable != null && portable.AutoPump) return true;
        var nano = NanoBodysuitUtility.GetWornComp(pawn);
        return nano != null && nano.BreastPumpMode != NanoPumpMode.Off && !nano.OpenBreasts;
    }

    static void DrawMammaryFooter(Rect footer, Pawn pawn, Pawn actor, FluidAccessSnapshot snap, ref bool snapDirty)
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
            string summary = snap?.BreastPhysicalSummary;
            if (string.IsNullOrEmpty(summary)) summary = "MilkCum.XRayBreastLegendSummary".Translate();
            Widgets.Label(new Rect(footer.x + 8f, footer.y + 4f, footer.width - 16f, 20f), summary);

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
                var pc = Comp_PortableBreastPump.GetWornBreastPump(pawn)?.TryGetComp<Comp_PortableBreastPump>();
                if (pc != null)
                {
                    bool nextOn = !pc.AutoPump;
                    string lbl = nextOn ? "MilkCum.FluidAccessBreastPumpToOn".Translate() : "MilkCum.FluidAccessBreastPumpOff".Translate();
                    float w = Mathf.Max(80f, Text.CalcSize(lbl).x + 14f);
                    rx -= w;
                    if (UiFlowLayout.DrawButton(new Rect(rx, rowY, w, 22f), lbl, pc.AutoPump ? UiBtnTone.Active : UiBtnTone.Base))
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
        finally { GUI.color = prevColor; Text.Font = prevFont; Text.Anchor = prevAnchor; }
    }

    static void DrawPelvicFooter(Rect footer, Pawn pawn, Pawn actor, FluidAccessSnapshot snap, ref bool snapDirty)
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

            string line = "MilkCum.XRayPelvicSummary".Translate(
                (snap?.BladderChamber?.OccupiedMl ?? 0f).ToString("0"), (snap?.BladderChamber?.CapacityMl ?? 0f).ToString("0"),
                (snap?.WombChamber?.OccupiedMl ?? 0f).ToString("0"), (snap?.WombChamber?.CapacityMl ?? 0f).ToString("0"),
                (snap?.RectumChamber?.OccupiedMl ?? 0f).ToString("0"), (snap?.RectumChamber?.CapacityMl ?? 0f).ToString("0"));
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
                rx = TryAddOpeningButton(rx, rowY, pawn, actor, nano, NanoOpeningFlags.Anus, nano.OpenAnus, nano.AnusLocked, UnifiedBodyPort.Anus, "MilkCum.NhtMenuOpenAnus", "MilkCum.NhtMenuCloseAnus", ref snapDirty);
                rx = TryAddOpeningButton(rx, rowY, pawn, actor, nano, NanoOpeningFlags.Genitals, nano.OpenGenitals, nano.GenitalsLocked, UnifiedBodyPort.Genitals, "MilkCum.NhtMenuOpenGenitals", "MilkCum.NhtMenuCloseGenitals", ref snapDirty);
                TryAddOpeningButton(rx, rowY, pawn, actor, nano, NanoOpeningFlags.Urethra, nano.OpenUrethra, nano.UrethraLocked, UnifiedBodyPort.Urethra, "MilkCum.NhtMenuOpenUrethra", "MilkCum.NhtMenuCloseUrethra", ref snapDirty);
            }
        }
        finally { GUI.color = prevColor; Text.Font = prevFont; Text.Anchor = prevAnchor; }
    }

    static float TryAddOpeningButton(float rx, float rowY, Pawn pawn, Pawn actor, Comp_NanoBodysuit nano, NanoOpeningFlags flag, bool isOpen, bool isLocked, UnifiedBodyPort port, string openKey, string closeKey, ref bool snapDirty)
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

    static Rect SubRect(Rect r, float u0, float v0, float u1, float v1)
        => new(r.x + r.width * u0, r.y + r.height * v0, r.width * (u1 - u0), r.height * (v1 - v0));

    static Vector2 Pt(Rect r, float u, float v)
        => new(r.x + r.width * u, r.y + r.height * v);

    static void DrawFluidWaveFill(Rect cavity, float fill01, Color bottomCol, Color topCol, float boundary01, float phaseOffset)
    {
        const int cols = 20;
        float colW = cavity.width / cols;
        float t = Time.realtimeSinceStartup;
        float waveAmp = Mathf.Min(3.0f, cavity.height * 0.025f);
        float baseH = cavity.height * Mathf.Clamp01(fill01);

        for (int i = 0; i < cols; i++)
        {
            float wave = Mathf.Sin(t * 2.4f + i * 0.45f + phaseOffset) * waveAmp;
            float colH = Mathf.Clamp(baseH + wave, 0f, cavity.height);
            if (colH <= 0.5f) continue;

            float x = cavity.x + i * colW;
            float w = colW + 0.6f;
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
        float waveAmp = Mathf.Min(2.4f, cavity.height * 0.025f);

        float sumFrac = 0f;
        for (int s = 0; s < segments.Count; s++) sumFrac += Mathf.Max(0f, segments[s].Fraction);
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
                if (s == segments.Count - 1) h = Mathf.Clamp(h + wave, 0f, Mathf.Max(0f, y - cavity.y));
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
            GUI.color = new Color(col.r, col.g, col.b, Mathf.Sin(u * Mathf.PI) * col.a);
            GUI.DrawTexture(new Rect(pos.x - 4f, pos.y - 5f, 8f, 10f), AnatomyXRayTextures.Droplet);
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
