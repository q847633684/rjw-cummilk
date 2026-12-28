using System;
using System.Collections.Generic;
using System.Text;
using MilkCum.Compat;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Data;
using MilkCum.Milk.Defs;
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
    static readonly List<(Color color, string label, float ml)> DonorBreakdownScratch = new(8);
    static readonly List<(string label, Color color)> CustomBadgeScratch = new(4);
    static HediffDef _iudDef;
    static bool _iudDefChecked;

    static HediffDef GetIudDef()
    {
        if (!_iudDefChecked)
        {
            _iudDefChecked = true;
            _iudDef = DefDatabase<HediffDef>.GetNamedSilentFail("ImplantedIUD");
        }
        return _iudDef;
    }

    static bool HasImplantedIUD(Pawn pawn)
    {
        HediffDef def = GetIudDef();
        return def != null && pawn?.health?.hediffSet?.HasHediff(def) == true;
    }
    static readonly Dictionary<(int pawnId, int channel), FluidFlowChannelState> FlowStates = new();
    enum MammaryViewMode : byte
    {
        FrontOverview = 0,
        SideLeft = 1,
        SideRight = 2,
    }

    static MammaryViewMode _mammaryViewMode;
    static int _mammaryViewPawnId = -1;
    static int _selectedBreastPairIndex;
    static bool _pelvisPreferMale;
    static bool _pelvisPreferFuta = true;
    static bool _pelvisShowLinked = true;
    static int _partnerSnapPawnId;
    static int _partnerSnapTick = -99999;
    static FluidAccessSnapshot _partnerSnapCache;

    internal static void ClearTransientCaches()
    {
        FlowStates.Clear();
        _partnerSnapCache = null;
        _partnerSnapPawnId = 0;
        _partnerSnapTick = -99999;
        _mammaryViewMode = MammaryViewMode.FrontOverview;
        _mammaryViewPawnId = -1;
        _selectedBreastPairIndex = 0;
        _pelvisPreferFuta = true;
    }

    static XRayOrganMaterialKind ResolveOrganMaterial(Pawn pawn, float assim01, bool isBionic)
    {
        if (assim01 >= 0.45f) return XRayOrganMaterialKind.LivingLatex;
        if (isBionic) return XRayOrganMaterialKind.BionicMetal;
        string defName = pawn?.def?.defName ?? "";
        if (defName.IndexOf("Slime", StringComparison.OrdinalIgnoreCase) >= 0)
            return XRayOrganMaterialKind.SlimeExotic;
        return XRayOrganMaterialKind.Organic;
    }

    static void DrawTwinResonanceBridgeOverlay(Rect rect, FluidAccessSnapshot snap)
    {
        if (snap == null || (!snap.SiblingTwinContract && snap.BioTier <= ResonanceTier.None))
            return;
        Texture2D bridge = XRayV2Renderer.GetLosslessAssetTexture("FX/Twin_Resonance_Bridge.png");
        if (bridge == null) return;
        float bw = Mathf.Min(rect.width * 0.48f, 150f);
        float bh = bw * (48f / 256f);
        Rect br = new(rect.center.x - bw * 0.5f, rect.y + 4f, bw, bh);
        float a = 0.48f + 0.25f * Mathf.Sin(Time.realtimeSinceStartup * 2.6f);
        GUI.color = new Color(1f, 1f, 1f, a);
        GUI.DrawTexture(br, bridge);
        GUI.color = Color.white;
    }

    static readonly List<XRayV2FluidLayer> SingleOrganLayerScratch = new(6);

    /// <summary>单器官独立高精度剖面渲染入口（膀胱 / 子宫阴道 / 阴茎前列腺 / 直肠肛门 / 胃）。</summary>
    public static void DrawSingleOrganXRay(
        Rect canvasRect,
        Rect footerRect,
        Pawn pawn,
        FluidAccessSnapshot snap,
        string organKey,
        int maskChannel,
        string organTitle)
    {
        UiFlowLayout.DrawBox(canvasRect, AnatomyXRayTextures.ColCardBg, ColCardBorder);
        SingleOrganLayerScratch.Clear();

        float occ = 0f, cap = 0f;
        switch (organKey)
        {
            case "Organ_Bladder":
            case "Organ_PenisProstate":
                occ = snap?.BladderChamber?.OccupiedMl ?? 0f;
                cap = snap?.BladderChamber?.CapacityMl ?? 0f;
                if (cap > 0.01f && occ > 0.01f)
                    SingleOrganLayerScratch.Add(new XRayV2FluidLayer(XRayV2FluidKind.Urine, Mathf.Clamp01(occ / cap)));
                break;
            case "Organ_UterusVagina":
                occ = snap?.WombChamber?.OccupiedMl ?? 0f;
                cap = snap?.WombChamber?.CapacityMl ?? 0f;
                if (cap > 0.01f && occ > 0.01f)
                    SingleOrganLayerScratch.Add(new XRayV2FluidLayer(XRayV2FluidKind.Cum, Mathf.Clamp01(occ / cap)));
                break;
            case "Organ_Rectum":
                occ = snap?.RectumChamber?.OccupiedMl ?? 0f;
                cap = snap?.RectumChamber?.CapacityMl ?? 0f;
                if (cap > 0.01f && occ > 0.01f)
                    SingleOrganLayerScratch.Add(new XRayV2FluidLayer(XRayV2FluidKind.Latex, Mathf.Clamp01(occ / cap)));
                break;
            case "Organ_Stomach":
                occ = pawn?.needs?.food != null ? pawn.needs.food.CurLevel * 100f : 0f;
                cap = 100f;
                if (occ > 0.5f)
                    SingleOrganLayerScratch.Add(new XRayV2FluidLayer(XRayV2FluidKind.Milk, Mathf.Clamp01(occ / cap)));
                break;
        }

        XRayOrganMaterialKind mat = ResolveOrganMaterial(pawn, snap?.AssimProgress ?? 0f, false);
        Texture2D tex = XRayV2Renderer.RenderSingleOrgan(pawn, organKey, maskChannel, SingleOrganLayerScratch, mat);
        if (tex != null)
        {
            Rect drawRect = canvasRect.ContractedBy(8f);
            GUI.color = Color.white;
            GUI.DrawTexture(drawRect, tex, ScaleMode.ScaleToFit);
        }
        else
        {
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = UiFlowLayout.DetailKey;
            Widgets.Label(canvasRect, $"{organTitle} ({organKey}.png)");
        }

        UiFlowLayout.DrawBox(footerRect, UiFlowLayout.ColPanelBg, ColCardBorder);
        float fill = cap > 0.01f ? Mathf.Clamp01(occ / cap) : 0f;
        string valTxt = organKey == "Organ_Stomach" ? $"{occ:0}%" : $"{occ:0} / {cap:0} mL";
        Color barCol = organKey == "Organ_Bladder" || organKey == "Organ_PenisProstate"
            ? UiFlowLayout.FluidUrineColor
            : (organKey == "Organ_UterusVagina" ? UiFlowLayout.DetailPurple : UiFlowLayout.DetailOrange);
        UiFlowLayout.DrawMiniBar(footerRect.ContractedBy(10f), fill, barCol, organTitle, valTxt);
    }

    /// <summary>全窗入口：头部 / 口腔 / 咽喉剖面 X-Ray（支持活体乳胶 Growth、口球/头套叠层与像素反查热区）。</summary>
    public static void DrawHeadOralXRay(
        Rect canvasRect,
        Rect footerRect,
        Pawn pawn,
        Pawn actor,
        FluidAccessSnapshot snap,
        ref bool snapDirty)
    {
        _ = snapDirty;
        var prevColor = GUI.color;
        var prevFont = Text.Font;
        var prevAnchor = Text.Anchor;
        try
        {
            UiFlowLayout.DrawBox(canvasRect, AnatomyXRayTextures.ColCardBg, ColCardBorder);
            float hAssim = LatexAssimilationSystem.GetPortAssimilationProgress(pawn, UnifiedBodyPort.Head);
            Texture2D headTex = XRayV2Renderer.RenderHeadOral(pawn, hAssim, compact: false);
            if (headTex != null)
            {
                Rect imgRect = FitAspectRect(canvasRect.ContractedBy(8f), headTex.width / (float)Mathf.Max(1, headTex.height));
                GUI.color = Color.white;
                GUI.DrawTexture(imgRect, headTex);
                XRayOverlayRegistry.DrawSlotOverlays(imgRect, pawn, XRayOverlaySlot.HeadOral, pawn?.gender == Gender.Male, snap?.HeadMouthBlocked == true ? 1f : 0f, false);
                DrawTwinResonanceBridgeOverlay(imgRect, snap);

                if (Mouse.IsOver(imgRect))
                {
                    Event ev = Event.current;
                    Vector2 mp = ev != null ? ev.mousePosition : Vector2.zero;
                    float u = Mathf.Clamp01((mp.x - imgRect.x) / Mathf.Max(1f, imgRect.width));
                    float v = Mathf.Clamp01((mp.y - imgRect.y) / Mathf.Max(1f, imgRect.height));
                    XRayMaskHitKind hit = XRayV2Renderer.HitTestHeadOral(u, v);
                    if (hit != XRayMaskHitKind.None)
                    {
                        string lbl = hit switch
                        {
                            XRayMaskHitKind.OralCavity => "MilkCum.XRayHotspotOral".Translate(),
                            XRayMaskHitKind.Pharynx => "MilkCum.XRayHotspotPharynx".Translate(),
                            _ => "MilkCum.XRayHotspotAirway".Translate(),
                        };
                        TooltipHandler.TipRegion(imgRect, $"{lbl}\n{"MilkCum.XRayRightClickHint".Translate()}");
                    }
                    if (ev != null && ev.type == EventType.MouseDown && ev.button == 1)
                    {
                        ev.Use();
                        NiceHealthTabQuickMenu.OpenForPort(pawn, UnifiedBodyPort.Head, actor, fromXRay: true);
                    }
                }
            }
            else
            {
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = UiFlowLayout.DetailKey;
                Widgets.Label(canvasRect, "MilkCum.XRayHeadNoAsset".Translate());
            }

            UiFlowLayout.DrawBox(footerRect, UiFlowLayout.ColPanelBg, UiFlowLayout.ColCardBorder);
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = UiFlowLayout.DetailText;
            string headSum = snap?.HeadTitle ?? "MilkCum.XRayTabHeadOral".Translate().ToString();
            if (snap?.HeadMouthBlocked == true) headSum += " · " + "MilkCum.XRayMouthBlocked".Translate();
            Widgets.Label(new Rect(footerRect.x + 8f, footerRect.y + 4f, footerRect.width - 16f, footerRect.height - 8f), headSum);
        }
        finally
        {
            GUI.color = prevColor;
            Text.Font = prevFont;
            Text.Anchor = prevAnchor;
        }
    }

    static FluidAccessSnapshot GetPartnerSnapshotCached(Pawn partner)
    {
        if (partner == null || partner.Destroyed) return null;
        int now = Find.TickManager?.TicksGame ?? 0;
        if (_partnerSnapCache == null || _partnerSnapPawnId != partner.thingIDNumber || now - _partnerSnapTick >= 15)
        {
            _partnerSnapCache = FluidAccessSnapshot.Build(partner, partner.CompMilkCumMilkable());
            _partnerSnapPawnId = partner.thingIDNumber;
            _partnerSnapTick = now;
        }
        return _partnerSnapCache;
    }

    static Rect FitAspectRect(Rect container, float aspectWOverH)
    {
        float w = container.width;
        float h = w / Mathf.Max(0.1f, aspectWOverH);
        if (h > container.height)
        {
            h = container.height;
            w = h * aspectWOverH;
        }
        return new Rect(container.center.x - w * 0.5f, container.center.y - h * 0.5f, w, h);
    }


    static sbyte SampleFlow(Pawn pawn, int channel, float currentMl, out float intensity01)
    {
        intensity01 = 0f;
        if (pawn == null) return 0;
        if (FlowStates.Count > 128) FlowStates.Clear();
        var key = (pawn.thingIDNumber, channel);
        FlowStates.TryGetValue(key, out FluidFlowChannelState st);
        sbyte dir = FluidFlowDeltaMath.UpdateFlow(ref st, currentMl, Time.realtimeSinceStartup, holdSeconds: 2.2f, minDeltaMl: 0.04f);
        FlowStates[key] = st;
        intensity01 = st.Intensity01;
        return dir;
    }

    static sbyte PeekFlowDirection(Pawn pawn, int channel)
    {
        if (pawn == null) return 0;
        return FlowStates.TryGetValue((pawn.thingIDNumber, channel), out FluidFlowChannelState st) ? st.Direction : (sbyte)0;
    }

    // ─── 全窗入口：乳房正面双乳总览 ⇄ 点击左/右乳切入侧面剖面 ─────────────────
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

        if (pawn != null && _mammaryViewPawnId != pawn.thingIDNumber)
        {
            _mammaryViewPawnId = pawn.thingIDNumber;
            _mammaryViewMode = MammaryViewMode.FrontOverview;
            _selectedBreastPairIndex = 0;
        }

        int totalPairs = 1;
        if (snap?.BreastSides != null && snap.BreastSides.Count > 2)
            totalPairs = Mathf.Max(1, (snap.BreastSides.Count + 1) / 2);
        if (_selectedBreastPairIndex >= totalPairs) _selectedBreastPairIndex = 0;

        const float topBarH = 24f;
        Rect topBar = new(canvasRect.x, canvasRect.y, canvasRect.width, topBarH);
        Rect bodyRect = new(canvasRect.x, topBar.yMax + 4f, canvasRect.width, Mathf.Max(80f, canvasRect.height - topBarH - 4f));
        Event ev = Event.current;

        if (_mammaryViewMode == MammaryViewMode.FrontOverview)
        {
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = UiFlowLayout.DetailKey;
            Widgets.Label(new Rect(topBar.x + 4f, topBar.y, topBar.width - 8f, topBarH),
                $"{"MilkCum.XRayBreastViewFront".Translate()} · {"MilkCum.XRayBreastClickToInspect".Translate()}");
            GUI.color = Color.white;

            if (XRayV2Renderer.HasMammaryFrontAsset)
            {
                DrawMammaryFrontOverviewAsset(bodyRect, pawn, actor, comp, snap);
            }
            else
            {
                float gap = 10f;
                float cardW = (bodyRect.width - gap) * 0.5f;
                Rect rightCard = new(bodyRect.x, bodyRect.y, cardW, bodyRect.height);
                Rect leftCard = new(bodyRect.x + cardW + gap, bodyRect.y, cardW, bodyRect.height);

                DrawSingleBreastCard(rightCard, pawn, comp, snap, isLeft: false);
                DrawSingleBreastCard(leftCard, pawn, comp, snap, isLeft: true);

                if (Mouse.IsOver(rightCard)) Widgets.DrawHighlight(rightCard);
                else if (Mouse.IsOver(leftCard)) Widgets.DrawHighlight(leftCard);

                if (ev != null && ev.type == EventType.MouseDown && ev.button == 0)
                {
                    if (Mouse.IsOver(rightCard))
                    {
                        ev.Use();
                        _mammaryViewMode = MammaryViewMode.SideRight;
                    }
                    else if (Mouse.IsOver(leftCard))
                    {
                        ev.Use();
                        _mammaryViewMode = MammaryViewMode.SideLeft;
                    }
                }
                else if (ev != null && ev.type == EventType.MouseDown && ev.button == 1)
                {
                    if (Mouse.IsOver(rightCard))
                    {
                        ev.Use();
                        NiceHealthTabQuickMenu.OpenForPort(pawn, UnifiedBodyPort.RightBreast, actor, fromXRay: true);
                    }
                    else if (Mouse.IsOver(leftCard))
                    {
                        ev.Use();
                        NiceHealthTabQuickMenu.OpenForPort(pawn, UnifiedBodyPort.LeftBreast, actor, fromXRay: true);
                    }
                }
            }
        }
        else
        {
            bool isLeft = _mammaryViewMode == MammaryViewMode.SideLeft;
            string backLbl = "MilkCum.XRayBreastBackToFront".Translate();
            float backW = Mathf.Max(88f, Text.CalcSize(backLbl).x + 16f);
            if (UiFlowLayout.DrawButton(new Rect(topBar.x, topBar.y + 1f, backW, topBarH - 2f), backLbl, UiBtnTone.Base))
                _mammaryViewMode = MammaryViewMode.FrontOverview;

            string switchLbl = "MilkCum.XRayBreastSideSwitch".Translate((isLeft ? "MilkCum.PoolRightBreast" : "MilkCum.PoolLeftBreast").Translate());
            float switchW = Mathf.Max(92f, Text.CalcSize(switchLbl).x + 16f);
            float tabX = topBar.x + backW + 6f;
            if (UiFlowLayout.DrawButton(new Rect(tabX, topBar.y + 1f, switchW, topBarH - 2f), switchLbl, UiBtnTone.Purple))
                _mammaryViewMode = isLeft ? MammaryViewMode.SideRight : MammaryViewMode.SideLeft;
            tabX += switchW + 8f;

            // 多对乳切换胶囊（仅在多对乳时显示）
            if (totalPairs > 1)
            {
                for (int pi = 0; pi < totalPairs && pi < 4; pi++)
                {
                    string pLbl = "MilkCum.XRayBreastPairN".Translate(pi + 1);
                    float pw = Mathf.Max(46f, Text.CalcSize(pLbl).x + 10f);
                    if (UiFlowLayout.DrawButton(new Rect(tabX, topBar.y + 1f, pw, topBarH - 2f), pLbl,
                            _selectedBreastPairIndex == pi ? UiBtnTone.Active : UiBtnTone.Base))
                        _selectedBreastPairIndex = pi;
                    tabX += pw + 4f;
                }
            }

            float sideW = Mathf.Min(bodyRect.width, Mathf.Max(bodyRect.height * 1.15f, bodyRect.width * 0.72f));
            Rect focusedCard = new(bodyRect.center.x - sideW * 0.5f, bodyRect.y, sideW, bodyRect.height);
            DrawSingleBreastCard(focusedCard, pawn, comp, snap, isLeft: isLeft, pairFilterIndex: totalPairs > 1 ? _selectedBreastPairIndex : -1);

            if (ev != null && ev.type == EventType.MouseDown && ev.button == 1 && Mouse.IsOver(focusedCard))
            {
                ev.Use();
                NiceHealthTabQuickMenu.OpenForPort(pawn, isLeft ? UnifiedBodyPort.LeftBreast : UnifiedBodyPort.RightBreast, actor, fromXRay: true);
            }
        }

        if (ev != null && ev.type == EventType.MouseDown && ev.button == 1 && Mouse.IsOver(footerRect))
        {
            ev.Use();
            NiceHealthTabQuickMenu.OpenOverview(pawn, actor, fromXRay: true);
        }

        DrawMammaryFooter(footerRect, pawn, actor, snap, ref snapDirty);
    }

    static void DrawMammaryFrontOverviewAsset(
        Rect bodyRect,
        Pawn pawn,
        Pawn actor,
        CompMilkCumMilkable comp,
        FluidAccessSnapshot snap)
    {
        UiFlowLayout.DrawBox(bodyRect, AnatomyXRayTextures.ColCardBg, ColCardBorder);
        SummarizeBreastSide(snap, pawn, comp, isLeft: true, out float lFill, out float lHind, out Color lTint, out bool lMast, out float lMl, out float lCap, out string lCup);
        SummarizeBreastSide(snap, pawn, comp, isLeft: false, out float rFill, out float rHind, out Color rTint, out bool rMast, out float rMl, out float rCap, out string rCup);

        float frontAssim = Mathf.Max(
            LatexAssimilationSystem.GetPortAssimilationProgress(pawn, UnifiedBodyPort.LeftBreast),
            LatexAssimilationSystem.GetPortAssimilationProgress(pawn, UnifiedBodyPort.RightBreast));
        Texture2D frontTex = XRayV2Renderer.RenderMammaryFront(
            pawn, lFill, lHind, lTint, lMast, rFill, rHind, rTint, rMast, compact: false, assimProgress01: frontAssim);
        if (frontTex == null) return;

        Rect imgRect = FitAspectRect(bodyRect.ContractedBy(6f), frontTex.width / (float)Mathf.Max(1, frontTex.height));
        GUI.color = Color.white;
        GUI.DrawTexture(imgRect, frontTex);
        XRayOverlayRegistry.DrawSlotOverlays(imgRect, pawn, XRayOverlaySlot.MammaryFront, pawn?.gender == Gender.Male, Mathf.Max(lFill, rFill), false);
        DrawTwinResonanceBridgeOverlay(imgRect, snap);

        if (Mouse.IsOver(imgRect))
        {
            Event ev = Event.current;
            Vector2 mp = ev != null ? ev.mousePosition : Vector2.zero;
            float u = Mathf.Clamp01((mp.x - imgRect.x) / Mathf.Max(1f, imgRect.width));
            float v = Mathf.Clamp01((mp.y - imgRect.y) / Mathf.Max(1f, imgRect.height));
            XRayMaskHitKind hit = XRayV2Renderer.HitTestMammaryFront(u, v);
            if (hit == XRayMaskHitKind.LeftBreast || hit == XRayMaskHitKind.RightBreast)
            {
                bool hitLeft = hit == XRayMaskHitKind.LeftBreast;
                string sideLbl = (hitLeft ? "MilkCum.PoolLeftBreast" : "MilkCum.PoolRightBreast").Translate();
                string cup = hitLeft ? lCup : rCup;
                float ml = hitLeft ? lMl : rMl;
                float cap = hitLeft ? lCap : rCap;
                TooltipHandler.TipRegion(imgRect, $"{sideLbl}{(string.IsNullOrEmpty(cup) ? "" : " " + cup)} · {ml:0}/{cap:0} mL\n{"MilkCum.XRayBreastClickToInspect".Translate()}");

                if (ev != null && ev.type == EventType.MouseDown && ev.button == 0)
                {
                    ev.Use();
                    _mammaryViewMode = hitLeft ? MammaryViewMode.SideLeft : MammaryViewMode.SideRight;
                }
                else if (ev != null && ev.type == EventType.MouseDown && ev.button == 1)
                {
                    ev.Use();
                    NiceHealthTabQuickMenu.OpenForPort(pawn, hitLeft ? UnifiedBodyPort.LeftBreast : UnifiedBodyPort.RightBreast, actor, fromXRay: true);
                }
            }
        }
    }

    static void SummarizeBreastSide(
        FluidAccessSnapshot snap,
        Pawn pawn,
        CompMilkCumMilkable comp,
        bool isLeft,
        out float stretchFill01,
        out float hindRatio,
        out Color milkTint,
        out bool hasMastitis,
        out float fullMl,
        out float baseCapMl,
        out string cupLabel)
    {
        fullMl = 0f; baseCapMl = 0f;
        float stretchCapMl = 0f, hindSum = 0f;
        int pairs = 0;
        hasMastitis = false;
        milkTint = Color.white;
        cupLabel = null;
        if (snap?.BreastSides != null)
        {
            for (int i = 0; i < snap.BreastSides.Count; i++)
            {
                BreastSideVm side = snap.BreastSides[i];
                if (side == null || side.IsLeft != isLeft) continue;
                fullMl += side.FullnessMl;
                baseCapMl += side.BaseCapMl;
                stretchCapMl += side.StretchCapMl;
                hindSum += side.HindmilkRatio;
                if (side.HasMastitis) hasMastitis = true;
                if (string.IsNullOrEmpty(cupLabel) && !string.IsNullOrEmpty(side.CurrentCup)) cupLabel = side.CurrentCup;
                if (milkTint == Color.white) milkTint = side.MilkTint;
                pairs++;
            }
        }
        hindRatio = pairs > 0 ? Mathf.Clamp01(hindSum / pairs) : 0.45f;
        bool lactating = pawn != null && pawn.IsLactating() && comp != null && baseCapMl > 0.01f;
        stretchFill01 = lactating ? Mathf.Clamp01(fullMl / Mathf.Max(baseCapMl, stretchCapMl, 1f)) : 0f;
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
        DrawRealMammaryArtwork(art, pawn, isLeft, missingBreast, missingNipple, hasMastitis, pumping, stretchFill01,
            baseCapMl > 0.01f ? Mathf.Clamp01(baseCapMl / Mathf.Max(baseCapMl, stretchCapMl, 1f)) : 0f,
            assim, milkTint, hindmilkRatio: 0.45f, letdownMult: 1f, overflowLeak: 0f, sizeScale: 1f, engorged: false, liveTotalMl: fullMl + baseCapMl * 0.5f, cupLabel: null);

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
        bool isLeft,
        int pairFilterIndex = -1)
    {
        bool realLeaf = pawn.HasRealBreastLeafParts();
        bool missingBreast = realLeaf && pawn.IsBreastSideMissing(isLeft);
        bool missingNipple = !missingBreast && realLeaf && pawn.IsNippleSideMissing(isLeft);
        float assim = LatexAssimilationSystem.GetPortAssimilationProgress(
            pawn, isLeft ? UnifiedBodyPort.LeftBreast : UnifiedBodyPort.RightBreast);

        float fullMl = 0f, baseCapMl = 0f, stretchCapMl = 0f, otherCapMl = 0f;
        float tissueMl = 0f, weightG = 0f, adaptMult = 1f, weanRatio = 1f, letdownMult = 1f, overflowLeak = 0f, hindRatioSum = 0f;
        bool hasMastitis = false;
        int pairCount = 0;
        int sameSideIdx = 0;
        int otherSideIdx = 0;
        string milkLabel = null, milkDefName = null, otherMilkDefName = null, cupLabel = null;
        Color milkTint = Color.white;

        if (snap?.BreastSides != null)
        {
            for (int i = 0; i < snap.BreastSides.Count; i++)
            {
                BreastSideVm side = snap.BreastSides[i];
                if (side == null) continue;
                if (side.IsLeft != isLeft)
                {
                    if (pairFilterIndex < 0 || otherSideIdx == pairFilterIndex)
                    {
                        otherCapMl += side.BaseCapMl;
                        if (string.IsNullOrEmpty(otherMilkDefName) && !string.IsNullOrEmpty(side.MilkDefName))
                            otherMilkDefName = side.MilkDefName;
                    }
                    otherSideIdx++;
                    continue;
                }
                if (pairFilterIndex >= 0 && sameSideIdx != pairFilterIndex)
                {
                    sameSideIdx++;
                    continue;
                }
                sameSideIdx++;
                fullMl += side.FullnessMl;
                baseCapMl += side.BaseCapMl;
                stretchCapMl += side.StretchCapMl;
                tissueMl += side.SingleTissueMl;
                weightG += side.CurrentWeightGrams;
                adaptMult = Mathf.Max(adaptMult, side.AdaptationMult);
                weanRatio = Mathf.Min(weanRatio, side.WeaningFlowRatio);
                letdownMult = Mathf.Max(letdownMult, side.LetdownMult);
                overflowLeak += side.OverflowLeak;
                hindRatioSum += side.HindmilkRatio;
                if (side.HasMastitis) hasMastitis = true;
                if (string.IsNullOrEmpty(cupLabel) && !string.IsNullOrEmpty(side.CurrentCup)) cupLabel = side.CurrentCup;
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

        float hindRatio = pairCount > 0 ? Mathf.Clamp01(hindRatioSum / pairCount) : 0.45f;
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

        // 胸壁比例保持锁定，仅在弹性胀满时微胀 1.00..1.03；真实大小变化由 10 档罩杯真图 (B..L) 呈现
        float liveTotalMl = tissueMl + fullMl;
        float sizeScale = engorged ? Mathf.Clamp(1.0f + (comfortRatio - 1f) * 0.06f, 1.0f, 1.03f) : 1.0f;

        Color borderCol = hasMastitis ? ColMastitis
            : (assim >= 0.99f ? ColLatexGlow
            : (engorged ? ColEngorged : ColCardBorder));

        var prevColor = GUI.color;
        var prevFont = Text.Font;
        var prevAnchor = Text.Anchor;
        try
        {
            UiFlowLayout.DrawBox(card, AnatomyXRayTextures.ColCardBg, borderCol);

            // 顶部标题与读数（含实时罩杯、重量、储奶量与饱和度）
            Rect headRect = new(card.x + 10f, card.y + 6f, card.width - 20f, 34f);
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = UiFlowLayout.ColBreastTitle;
            string sideTitle = (isLeft ? "MilkCum.PoolLeftBreast" : "MilkCum.PoolRightBreast").Translate();
            if (pairCount > 1) sideTitle += $" ×{pairCount}";
            if (!missingBreast && !string.IsNullOrEmpty(cupLabel)) sideTitle += $" {cupLabel}";
            Widgets.Label(new Rect(headRect.x, headRect.y, headRect.width * 0.56f, 20f), sideTitle);

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.UpperRight;
            GUI.color = missingBreast ? UiFlowLayout.DetailRed : UiFlowLayout.DetailText;
            string metricTxt = missingBreast
                ? "MilkCum.XRayMissing".Translate().ToString()
                : (lactating
                    ? $"{fullMl:0}/{baseCapMl:0} mL ({comfortRatio:P0})"
                    : "MilkCum.FluidAccessNotLactating".Translate().ToString());
            Widgets.Label(new Rect(headRect.x, headRect.y + 2f, headRect.width, 18f), metricTxt);

            if (!missingBreast)
            {
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = UiFlowLayout.DetailKey;
                string sub = !string.IsNullOrEmpty(milkLabel) ? milkLabel : "";
                if (weightG > 1f) sub = string.IsNullOrEmpty(sub) ? $"{weightG:0} g" : $"{sub} · {weightG:0} g";
                if (lactating) sub += (string.IsNullOrEmpty(sub) ? "" : " · ") + $"前{Mathf.RoundToInt((1f - hindRatio) * 100f)}/后{Mathf.RoundToInt(hindRatio * 100f)}%";
                Widgets.Label(new Rect(headRect.x, headRect.y + 18f, headRect.width, 16f), sub);
            }

            float artAvail = Mathf.Min(card.width - 16f, card.height - 68f);
            float scaledSz = artAvail * sizeScale;
            float baseX = isLeft ? card.x + 12f : card.xMax - 12f - scaledSz;
            float baseY = card.y + 38f + (card.height - 66f - scaledSz) * 0.5f;
            Rect artRect = new(baseX, baseY, scaledSz, scaledSz);

            DrawRealMammaryArtwork(artRect, pawn, isLeft, missingBreast, missingNipple, hasMastitis,
                pumpingActive, stretchFill01, comfortFrac, assim, milkTint, hindRatio, letdownMult, overflowLeak, sizeScale, engorged, liveTotalMl, cupLabel);

            // 底部全方位乳池徽章
            var flow = UiFlowLayout.FlowCursor.Init(new Rect(card.x + 8f, card.yMax - 24f, card.width - 16f, 20f), 18f, 4f, 2f);
            if (hasMastitis) flow.Pill("MilkCum.UiAlertMastitis".Translate(), UiFlowLayout.DetailRed);
            if (engorged) flow.Pill("撑大", UiFlowLayout.DetailOrange);
            if (letdownMult > 1.05f) flow.Pill($"喷乳 {letdownMult:0.0}×", UiFlowLayout.DetailGold);
            if (overflowLeak > 0.0005f) flow.Pill("溢奶", UiFlowLayout.DetailGold);
            if (adaptMult > 1.05f) flow.Pill($"适应 +{Mathf.RoundToInt((adaptMult - 1f) * 100f)}%", UiFlowLayout.DetailGreen);
            if (weanRatio < 0.95f && lactating) flow.Pill($"回乳 {Mathf.RoundToInt(weanRatio * 100f)}%", UiFlowLayout.DetailOrange);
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
        if (!string.IsNullOrEmpty(cupLabel)) TipSb.Append($" · {cupLabel}");
        if (weightG > 1f) TipSb.Append($" · {weightG:0} g");
        if (missingBreast) TipSb.AppendLine().Append("MilkCum.NhtTipMissing".Translate());
        else if (lactating)
        {
            TipSb.AppendLine().Append($"奶量: {fullMl:0.0} / {baseCapMl:0.0} mL ({comfortRatio:P0})");
            if (stretchCapMl > baseCapMl * 1.02f) TipSb.AppendLine().Append($"弹性撑大上限: {stretchCapMl:0.0} mL");
            TipSb.AppendLine().Append($"前奶 {Mathf.RoundToInt((1f - hindRatio) * 100f)}% / 后奶 {Mathf.RoundToInt(hindRatio * 100f)}%");
            if (adaptMult > 1.01f) TipSb.AppendLine().Append($"泌乳适应扩容: {adaptMult:P0}");
            if (weanRatio < 0.99f) TipSb.AppendLine().Append($"回乳流速: {weanRatio:P0}");
            if (letdownMult > 1.01f) TipSb.AppendLine().Append($"喷乳反射: {letdownMult:0.00}×");
            if (overflowLeak > 0.0005f) TipSb.AppendLine().Append("状态: 正在溢奶");
            if (missingNipple) TipSb.AppendLine().Append("MilkCum.NhtTipNippleMissing".Translate());
            if (hasMastitis) TipSb.AppendLine().Append("MilkCum.NhtTipMastitis".Translate());
        }
        if (assim > 0.01f) TipSb.AppendLine().Append($"{"MilkCum.XRayLatex".Translate()}: {assim:P0}");
        TooltipHandler.TipRegion(card, TipSb.ToString());
    }

    readonly struct MammaryCupSpec
    {
        public readonly float G0, G1, G2, G3, ApexU, ApexV;
        public MammaryCupSpec(float g0, float g1, float g2, float g3, float au, float av)
        { G0 = g0; G1 = g1; G2 = g2; G3 = g3; ApexU = au; ApexV = av; }
    }

    // 与 scratch/xray_uv_table.json 像素校准完全一致（B, C, D, F, G, H, I, J, K, L）
    static readonly MammaryCupSpec[] CupSpecs =
    {
        new(0.389f, 0.238f, 0.715f, 0.840f, 0.730f, 0.547f), // B
        new(0.389f, 0.238f, 0.717f, 0.840f, 0.732f, 0.547f), // C
        new(0.389f, 0.238f, 0.730f, 0.840f, 0.746f, 0.549f), // D
        new(0.389f, 0.238f, 0.775f, 0.840f, 0.791f, 0.564f), // F
        new(0.389f, 0.238f, 0.836f, 0.840f, 0.852f, 0.641f), // G
        new(0.389f, 0.238f, 0.795f, 0.840f, 0.811f, 0.582f), // H
        new(0.389f, 0.238f, 0.803f, 0.840f, 0.818f, 0.607f), // I
        new(0.389f, 0.238f, 0.787f, 0.840f, 0.803f, 0.611f), // J
        new(0.389f, 0.238f, 0.770f, 0.840f, 0.785f, 0.582f), // K
        new(0.389f, 0.238f, 0.781f, 0.840f, 0.797f, 0.568f), // L
    };

    static int ResolveMammaryCupIndex(string cupLabel, float liveTotalMl, bool engorged)
    {
        if (!string.IsNullOrEmpty(cupLabel))
        {
            char ch = char.ToUpperInvariant(cupLabel[0]);
            if (ch == 'A' || ch == 'B') return 0;
            if (ch == 'C') return 1;
            if (ch == 'D') return 2;
            if (ch == 'E' || ch == 'F') return 3;
            if (ch == 'G') return 4;
            if (ch == 'H') return 5;
            if (ch == 'I') return 6;
            if (ch == 'J') return 7;
            if (ch == 'K') return 8;
            if (ch >= 'L') return 9;
        }
        int idx = Mathf.Clamp(Mathf.FloorToInt(liveTotalMl / 140f), 0, 9);
        if (engorged && idx < 9) idx++;
        return idx;
    }

    static bool HasBionicBreast(Pawn pawn)
    {
        var list = pawn?.health?.hediffSet?.hediffs;
        if (list == null) return false;
        for (int i = 0; i < list.Count; i++)
        {
            Hediff h = list[i];
            if (h?.def?.defName == null) continue;
            string pDef = h.Part?.def?.defName;
            if (pDef != "Chest" && pDef != "MilkCum_LeftBreast" && pDef != "MilkCum_RightBreast") continue;
            string dn = h.def.defName;
            if (dn.IndexOf("Bionic", StringComparison.OrdinalIgnoreCase) >= 0
                || dn.IndexOf("Archotech", StringComparison.OrdinalIgnoreCase) >= 0
                || dn.IndexOf("Synthetic", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
        }
        return false;
    }

    static Texture2D ResolveNonHumanFetusTexture(Pawn pawn, bool isEgg, string speciesLabel)
    {
        if (isEgg) return AnatomyXRayTextures.FetusInsect;
        string s = speciesLabel ?? "";
        if (s.IndexOf("mechanoid", StringComparison.OrdinalIgnoreCase) >= 0 || s.IndexOf("mech", StringComparison.OrdinalIgnoreCase) >= 0 || s.IndexOf("机械", StringComparison.Ordinal) >= 0)
            return AnatomyXRayTextures.FetusMechanoid;
        if (s.IndexOf("slime", StringComparison.OrdinalIgnoreCase) >= 0 || s.IndexOf("史莱姆", StringComparison.Ordinal) >= 0)
            return AnatomyXRayTextures.FetusSlime;
        if (s.IndexOf("insect", StringComparison.OrdinalIgnoreCase) >= 0 || s.IndexOf("megaspider", StringComparison.OrdinalIgnoreCase) >= 0 || s.IndexOf("虫", StringComparison.Ordinal) >= 0)
            return AnatomyXRayTextures.FetusInsect;
        if (s.IndexOf("dog", StringComparison.OrdinalIgnoreCase) >= 0 || s.IndexOf("wolf", StringComparison.OrdinalIgnoreCase) >= 0 || s.IndexOf("canine", StringComparison.OrdinalIgnoreCase) >= 0 || s.IndexOf("fox", StringComparison.OrdinalIgnoreCase) >= 0 || s.IndexOf("犬", StringComparison.Ordinal) >= 0 || s.IndexOf("狼", StringComparison.Ordinal) >= 0)
            return AnatomyXRayTextures.FetusCanine;
        if (s.IndexOf("cat", StringComparison.OrdinalIgnoreCase) >= 0 || s.IndexOf("feline", StringComparison.OrdinalIgnoreCase) >= 0 || s.IndexOf("cougar", StringComparison.OrdinalIgnoreCase) >= 0 || s.IndexOf("猫", StringComparison.Ordinal) >= 0 || s.IndexOf("豹", StringComparison.Ordinal) >= 0)
            return AnatomyXRayTextures.FetusFeline;
        if (s.IndexOf("cow", StringComparison.OrdinalIgnoreCase) >= 0 || s.IndexOf("bull", StringComparison.OrdinalIgnoreCase) >= 0 || s.IndexOf("bovine", StringComparison.OrdinalIgnoreCase) >= 0 || s.IndexOf("muffalo", StringComparison.OrdinalIgnoreCase) >= 0 || s.IndexOf("牛", StringComparison.Ordinal) >= 0)
            return AnatomyXRayTextures.FetusBovine;
        return null;
    }

    static void DrawMenstruationCycleOverlays(Rect rect, Pawn pawn, in MenstruationCompat.MenstruationVisualSnapshot mSnap, bool isEgg, int babyCount, float pregProg, float pulse)
    {
        if (mSnap.Available)
        {
            // 卵巢 3 态指示（左下宫旁角位）：0=静息, 1=成熟滤泡, 2=排卵破口
            int ovStage = mSnap.IsOvulating ? 2 : (string.Equals(mSnap.StageName, "Follicular", StringComparison.OrdinalIgnoreCase) && mSnap.StageProgress01 > 0.55f ? 1 : 0);
            Texture2D ovTex = AnatomyXRayTextures.GetMenstOvary(ovStage);
            if (ovTex != null)
            {
                Vector2 op = Pt(rect, 0.355f, 0.395f);
                GUI.color = new Color(1f, 1f, 1f, mSnap.IsOvulating ? (0.85f + 0.15f * pulse) : 0.80f);
                GUI.DrawTexture(new Rect(op.x - 16f, op.y - 16f, 32f, 32f), ovTex, ScaleMode.ScaleToFit);
            }

            // 经期出血 / 内膜脱落透明叠加层
            if (mSnap.IsBleeding && AnatomyXRayTextures.MenstWombBleedingOverlay != null)
            {
                Rect br = SubRect(rect, 0.415f, 0.380f, 0.595f, 0.720f);
                GUI.color = new Color(1f, 1f, 1f, 0.55f + 0.25f * pulse);
                GUI.DrawTexture(br, AnatomyXRayTextures.MenstWombBleedingOverlay, ScaleMode.ScaleToFit);
            }

            // 排卵 → 受精 3 帧动画 → 分裂 3 阶段 → 着床
            if (pregProg <= 0.005f && !isEgg)
            {
                Vector2 ep = Pt(rect, 0.495f, 0.415f);
                Texture2D eggTex = null;
                if (mSnap.IsEggFertilizing)
                {
                    int frame = Mathf.FloorToInt(Time.realtimeSinceStartup * 2.8f) % 3;
                    eggTex = AnatomyXRayTextures.GetMenstEggFertilizing(frame);
                }
                else if (mSnap.EggFertilizedTime > 0)
                {
                    int stage = mSnap.EggFertilizedTime < 12000 ? 0 : (mSnap.EggFertilizedTime < 30000 ? 1 : 2);
                    eggTex = AnatomyXRayTextures.GetMenstEggFertilized(stage);
                    if (stage == 2 && mSnap.ImplantChance > 0.35f && AnatomyXRayTextures.MenstEggImplanted != null)
                        eggTex = AnatomyXRayTextures.MenstEggImplanted;
                }
                else if (mSnap.IsOvulating || mSnap.EggStack > 0)
                {
                    eggTex = AnatomyXRayTextures.MenstEggOvum;
                }
                if (eggTex != null)
                {
                    float sz = 24f * (1f + 0.05f * pulse);
                    GUI.color = new Color(1f, 1f, 1f, 0.94f);
                    GUI.DrawTexture(new Rect(ep.x - sz * 0.5f, ep.y - sz * 0.5f, sz, sz), eggTex, ScaleMode.ScaleToFit);
                }
            }
        }

        // 虫卵寄生 4 档渐进填充
        if (isEgg)
        {
            int idx = Mathf.Clamp(babyCount >= 12 ? 3 : (babyCount >= 6 ? 2 : (babyCount >= 3 ? 1 : 0)), 0, 3);
            Texture2D eTex = AnatomyXRayTextures.GetMenstInsectEgged(idx);
            if (eTex != null)
            {
                Rect er = SubRect(rect, 0.395f, 0.320f, 0.615f, 0.560f);
                float breath = 1f + 0.025f * pulse;
                Vector2 c = er.center;
                float ew = er.width * breath, eh = er.height * breath;
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(c.x - ew * 0.5f, c.y - eh * 0.5f, ew, eh), eTex, ScaleMode.ScaleToFit);
            }
        }
        GUI.color = Color.white;
    }

    static void DrawRealMammaryArtwork(
        Rect artRect,
        Pawn pawn,
        bool isLeft,
        bool missingBreast,
        bool missingNipple,
        bool hasMastitis,
        bool pumpingActive,
        float stretchFill01,
        float comfortFrac,
        float assim,
        Color milkTint,
        float hindmilkRatio,
        float letdownMult,
        float overflowLeak,
        float sizeScale,
        bool engorged,
        float liveTotalMl,
        string cupLabel)
    {
        int cupIdx = ResolveMammaryCupIndex(cupLabel, liveTotalMl, engorged);
        bool isBionicBreast = HasBionicBreast(pawn);
        Texture2D bionicTex = isBionicBreast
            ? (isLeft ? AnatomyXRayTextures.RealMammaryBionicL : AnatomyXRayTextures.RealMammaryBionicR)
            : null;
        Texture2D realTex = bionicTex ?? AnatomyXRayTextures.GetRealMammaryCup(cupIdx, isLeft);
        MammaryCupSpec spec = CupSpecs[cupIdx];
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.realtimeSinceStartup * 3.4f + (isLeft ? 1.2f : 0f));

        if (missingBreast)
        {
            Texture2D missDash = XRayV2Renderer.GetLosslessAssetTexture("FX/Missing_Dashed_Breast.png");
            GUI.color = new Color(0.75f, 0.45f, 0.45f, 0.65f);
            GUI.DrawTexture(artRect, missDash ?? realTex ?? (isLeft ? AnatomyXRayTextures.BreastRimLeft : AnatomyXRayTextures.BreastRimRight));
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = UiFlowLayout.DetailRed;
            Widgets.Label(artRect, "MilkCum.XRayMissing".Translate() + "\n" + "MilkCum.XRayRegrowHint".Translate());
            return;
        }

        // 腺泡腔体坐标（按乳头锚点实际朝向自动适配 Blender 3D 朝左 _L.png 与旧右朝向镂空图）
        string cupTagEarly = AnatomyXRayTextures.MammaryCupTags[Mathf.Clamp(cupIdx, 0, 9)];
        bool hasNipAnchorEarly = XRayV2Renderer.TryGetNippleAnchor(cupTagEarly, "Teardrop", isLeft, out float earlyAnchorU, out _, out _);
        bool glandFacesRight = hasNipAnchorEarly ? (earlyAnchorU >= 0.5f) : isLeft;
        Rect glandBox = glandFacesRight
            ? new Rect(artRect.x + artRect.width * spec.G0, artRect.y + artRect.height * spec.G1, artRect.width * (spec.G2 - spec.G0), artRect.height * (spec.G3 - spec.G1))
            : new Rect(artRect.x + artRect.width * (1f - spec.G2), artRect.y + artRect.height * spec.G1, artRect.width * (spec.G2 - spec.G0), artRect.height * (spec.G3 - spec.G1));

        bool compactMam = artRect.width < 140f;
        XRayOrganMaterialKind mamMat = ResolveOrganMaterial(pawn, assim, isBionicBreast);
        float flowInt = (pumpingActive || letdownMult > 1.05f || overflowLeak > 0.0005f) ? 0.90f : (stretchFill01 > 0.08f ? 0.28f : 0f);
        float regenProg = 0f;
        if (missingNipple && pawn?.health?.hediffSet?.hediffs != null)
        {
            var hediffs = pawn.health.hediffSet.hediffs;
            for (int hi = 0; hi < hediffs.Count; hi++)
            {
                var assimComp = hediffs[hi]?.TryGetComp<HediffComp_LatexAssimilation>();
                if (assimComp != null && assimComp.regrowthProgress > 0.001f)
                {
                    regenProg = assimComp.regrowthProgress;
                    break;
                }
            }
        }

        // 乳腺 X-Ray 2.0：优先数据驱动乳房工具序列（如 12 帧 Ping-Pong 吸奶泵负压拉长），其次三通道光学合成
        Texture2D mamV2 = null;
        bool usedPumpAnim = false;
        if (pumpingActive)
        {
            LiveSexXRayState dummySex = default;
            XRayToolAnimDef pumpAnim = XRayToolAnimRegistry.TryResolveActiveTool(pawn, XRayToolAnimSlot.Mammary, false, in dummySex, false, false);
            if (pumpAnim != null)
            {
                mamV2 = XRayV2Renderer.RenderMammaryToolAnimation(
                    pawn, pumpAnim, isLeft, stretchFill01, hindmilkRatio, milkTint, hasMastitis, assim, compactMam);
                usedPumpAnim = mamV2 != null;
            }
        }
        if (mamV2 == null && !(isBionicBreast && bionicTex != null))
        {
            mamV2 = XRayV2Renderer.RenderMammary(
                pawn, cupIdx, isLeft, spec.G0, spec.G1, spec.G2, spec.G3,
                stretchFill01, hindmilkRatio, milkTint, hasMastitis,
                Color.white, compactMam, "Teardrop", assim, flowInt, regenProg, mamMat);
        }
        if (mamV2 != null)
        {
            GUI.color = Color.white;
            GUI.DrawTexture(artRect, mamV2);
        }
        else
        {
            // 1) 腺体暗底
            Widgets.DrawBoxSolid(glandBox, AnatomyXRayTextures.ColCavityVoid);

            // 2) 真实前后奶分层乳汁体积渲染（底部金黄浓后奶 + 上层珍珠白前奶，高度严格按实际满度显示）
            DrawMammaryRealisticMilk(glandBox, isLeft, stretchFill01, hindmilkRatio, milkTint);

            // 3) 真实乳腺解剖 PNG 镂空层（务必 Color.white 确保无缝）
            GUI.color = Color.white;
            if (realTex != null)
                GUI.DrawTexture(artRect, realTex);
            else
                GUI.DrawTexture(artRect, isLeft ? AnatomyXRayTextures.BreastCutoutLeft : AnatomyXRayTextures.BreastCutoutRight);
        }

        // 弹性撑大张力暖金光晕
        if (engorged && AnatomyXRayTextures.SoftGlow != null)
        {
            GUI.color = new Color(ColEngorged.r, ColEngorged.g, ColEngorged.b, 0.16f + 0.14f * pulse);
            GUI.DrawTexture(glandBox.ExpandedBy(8f), AnatomyXRayTextures.SoftGlow);
        }

        // 4) 舒适容量边缘短刻度（不再横穿整个乳房画黄线）
        if (comfortFrac > 0.05f && comfortFrac < 0.99f)
        {
            float cy = glandBox.yMax - glandBox.height * comfortFrac;
            GUI.color = new Color(1f, 0.84f, 0.35f, 0.72f);
            Widgets.DrawLineHorizontal(glandBox.x - 4f, cy, 8f);
            Widgets.DrawLineHorizontal(glandBox.xMax - 4f, cy, 8f);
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

        // 7) 喷乳反射沿输乳管冲涌 + 乳头顶点设备轮廓（优先使用 Blender Anchor_Nipple 自动导出表，缺失回退 CupSpecs）
        string cupTag = AnatomyXRayTextures.MammaryCupTags[Mathf.Clamp(cupIdx, 0, 9)];
        float apexU = isLeft ? spec.ApexU : (1f - spec.ApexU);
        float apexV = spec.ApexV;
        if (XRayV2Renderer.TryGetNippleAnchor(cupTag, "Teardrop", isLeft, out float aUvX, out float aUvY, out _))
        {
            apexU = aUvX;
            apexV = aUvY;
        }
        Vector2 apex = new(
            artRect.x + artRect.width * apexU,
            artRect.y + artRect.height * apexV);

        if (Mouse.IsOver(artRect) && Event.current != null)
        {
            float su = Mathf.Clamp01((Event.current.mousePosition.x - artRect.x) / Mathf.Max(1f, artRect.width));
            float sv = Mathf.Clamp01((Event.current.mousePosition.y - artRect.y) / Mathf.Max(1f, artRect.height));
            XRayMaskHitKind mHit = XRayV2Renderer.HitTestMammarySide(cupIdx, isLeft, su, sv);
            if (mHit == XRayMaskHitKind.MammarySinus)
                TooltipHandler.TipRegion(artRect, "MilkCum.XRayHotspotSinus".Translate());
            else if (mHit == XRayMaskHitKind.MammaryAlveoli)
                TooltipHandler.TipRegion(artRect, "MilkCum.XRayHotspotAlveoli".Translate());
            else if (mHit == XRayMaskHitKind.MammaryDuct)
                TooltipHandler.TipRegion(artRect, "MilkCum.XRayHotspotDuct".Translate());
        }

        if (letdownMult > 1.05f && !missingNipple)
        {
            Vector2 pUpper = new(glandBox.x + glandBox.width * (isLeft ? 0.24f : 0.76f), glandBox.y + glandBox.height * 0.24f);
            Vector2 pMid = new(glandBox.x + glandBox.width * (isLeft ? 0.20f : 0.80f), glandBox.y + glandBox.height * 0.52f);
            Vector2 pLower = new(glandBox.x + glandBox.width * (isLeft ? 0.26f : 0.74f), glandBox.y + glandBox.height * 0.78f);
            DrawAnimatedDropletsAlongPath(pUpper, Vector2.Lerp(pUpper, apex, 0.5f), apex, 2, 1.5f, ColHindmilk, reverse: false);
            DrawAnimatedDropletsAlongPath(pMid, Vector2.Lerp(pMid, apex, 0.5f), apex, 2, 1.7f, ColForemilk, reverse: false);
            DrawAnimatedDropletsAlongPath(pLower, Vector2.Lerp(pLower, apex, 0.5f), apex, 2, 1.4f, ColHindmilk, reverse: false);
        }

        if (missingNipple)
        {
            Texture2D nipDash = XRayV2Renderer.GetLosslessAssetTexture("Nipples/Nipple_Missing_Dashed.png");
            if (nipDash != null)
            {
                GUI.color = new Color(1f, 0.65f, 0.65f, 0.72f + 0.25f * pulse);
                GUI.DrawTexture(new Rect(apex.x - 16f, apex.y - 16f, 32f, 32f), nipDash);
            }
            else
            {
                GUI.color = new Color(1f, 0.42f, 0.20f, 0.35f + 0.28f * pulse);
                GUI.DrawTexture(new Rect(apex.x - 18f, apex.y - 18f, 36f, 36f), AnatomyXRayTextures.SoftGlow);
                GUI.color = new Color(0.95f, 0.24f, 0.22f, 0.95f);
                Widgets.DrawBoxSolid(new Rect(apex.x - 2f, apex.y - 9f, 4f, 18f), GUI.color);
            }
        }
        else
        {
            // 在 Anchor_Nipple 处叠加独立乳晕与 5 态乳头（中性 Straight Alpha 按泌乳/同化动态染色）
            if (!compactMam)
            {
                string areolaTag = cupIdx >= 6 ? "Large" : (cupIdx >= 3 ? "Medium" : "Small");
                Texture2D areolaTex = XRayV2Renderer.GetLosslessAssetTexture($"Areolas/Areola_{areolaTag}.png");
                if (areolaTex != null)
                {
                    Color arCol = assim >= 0.5f ? new Color(0.76f, 0.58f, 0.96f, 0.45f)
                        : (stretchFill01 > 0.4f ? new Color(0.86f, 0.62f, 0.66f, 0.38f) : new Color(0.92f, 0.80f, 0.82f, 0.30f));
                    GUI.color = arCol;
                    float asz = Mathf.Clamp(artRect.width * 0.14f, 22f, 44f);
                    GUI.DrawTexture(new Rect(apex.x - asz * 0.5f, apex.y - asz * 0.5f, asz, asz), areolaTex);
                }
                string nipTag = pumpingActive ? "Protruding" : (engorged ? "Enlarged" : (stretchFill01 > 0.25f ? "Standard" : "Flat"));
                Texture2D nipTex = XRayV2Renderer.GetLosslessAssetTexture($"Nipples/Nipple_{nipTag}.png");
                if (nipTex != null)
                {
                    GUI.color = new Color(1f, 1f, 1f, 0.72f);
                    float nsz = Mathf.Clamp(artRect.width * 0.085f, 14f, 26f);
                    GUI.DrawTexture(new Rect(apex.x - nsz * 0.5f, apex.y - nsz * 0.5f, nsz, nsz), nipTex);
                }
            }
            DrawMammaryDevices(artRect, apex, isLeft, pawn, pumpingActive, overflowLeak, skipPumpCup: usedPumpAnim);
            DrawMammaryFlowEffects(glandBox, apex, isLeft, pawn, stretchFill01, milkTint, pumpingActive, overflowLeak, letdownMult);
        }

        // 大窗 LOD：神经丛敏感脉冲
        if (!compactMam && (pumpingActive || hasMastitis || letdownMult > 1.05f))
        {
            Texture2D plexus = XRayV2Renderer.GetLosslessAssetTexture("FX/Neural_Plexus_Breast.png");
            if (plexus != null)
            {
                float pa = (hasMastitis ? 0.42f : 0.28f) * (0.65f + 0.35f * pulse);
                GUI.color = hasMastitis ? new Color(1f, 0.48f, 0.48f, pa) : new Color(0.70f, 0.94f, 1f, pa);
                GUI.DrawTexture(artRect, plexus);
            }
        }
        XRayOverlayRegistry.DrawSlotOverlays(artRect, pawn, XRayOverlaySlot.MammaryDetail, pawn?.gender == Gender.Male, stretchFill01, false);
        GUI.color = Color.white;
    }

    static void DrawMammaryFlowEffects(
        Rect glandBox,
        Vector2 apex,
        bool isLeft,
        Pawn pawn,
        float stretchFill01,
        Color milkTint,
        bool pumpingActive,
        float overflowLeak,
        float letdownMult)
    {
        bool customTint = Mathf.Abs(milkTint.r - 1f) + Mathf.Abs(milkTint.g - 1f) + Mathf.Abs(milkTint.b - 1f) > 0.15f;
        Color foreCol = customTint ? Color.Lerp(ColForemilk, milkTint, 0.42f) : ColForemilk;
        Color hindCol = customTint ? Color.Lerp(ColHindmilk, milkTint, 0.30f) : ColHindmilk;
        string jobName = pawn?.CurJobDef?.defName ?? "";
        bool milkingJob = jobName.IndexOf("Milk", StringComparison.OrdinalIgnoreCase) >= 0
            || jobName.IndexOf("Breastfeed", StringComparison.OrdinalIgnoreCase) >= 0
            || jobName.IndexOf("Suckle", StringComparison.OrdinalIgnoreCase) >= 0;

        float estMl = stretchFill01 * 500f;
        sbyte flowDir = SampleFlow(pawn, isLeft ? 0 : 1, estMl, out float intensity);
        bool lactating = pawn != null && pawn.IsLactating();

        // 根据实际乳头锚点自动判断朝向（同时兼容 Blender 3D 朝左 _L.png 与旧镂空底图）
        bool facesRight = apex.x >= glandBox.center.x;
        float outSign = facesRight ? 1f : -1f;
        float glandBackFrac = facesRight ? 0.14f : 0.86f;

        // 1) 流入（乳腺腺泡合成蓄乳微滴）：液量增长时高亮，泌乳未满时维持柔和生理微流
        if (flowDir > 0 || (lactating && stretchFill01 < 0.99f))
        {
            float spd = flowDir > 0 ? Mathf.Lerp(0.85f, 1.45f, intensity) : 0.42f;
            float alpha = flowDir > 0 ? Mathf.Lerp(0.60f, 0.95f, intensity) : 0.32f;
            Color synCol = new(hindCol.r, hindCol.g, hindCol.b, alpha);
            Vector2 lobTop = new(glandBox.x + glandBox.width * glandBackFrac, glandBox.y + glandBox.height * 0.22f);
            Vector2 lobBot = new(glandBox.x + glandBox.width * glandBackFrac, glandBox.y + glandBox.height * 0.78f);
            Vector2 poolMid = new(glandBox.center.x, glandBox.yMax - glandBox.height * Mathf.Max(0.18f, stretchFill01 * 0.65f));
            DrawFlowStream(lobTop, Vector2.Lerp(lobTop, poolMid, 0.4f), poolMid, 2, spd, synCol, 5.5f, reverse: false, withImpactRipple: flowDir > 0);
            DrawFlowStream(lobBot, Vector2.Lerp(lobBot, poolMid, 0.4f), poolMid, 2, spd * 0.9f, synCol, 5.5f, reverse: false, withImpactRipple: false);
        }

        // 2) 流出（挤奶/吸乳泵/亲喂/溢奶）：导管向乳头汇流 + 乳头出口外流液滴与波纹
        bool outflow = flowDir < 0 || pumpingActive || overflowLeak > 0.0005f || milkingJob;
        if (outflow)
        {
            float spd = pumpingActive ? 1.55f : (flowDir < 0 ? Mathf.Lerp(1.0f, 1.8f, intensity) : 0.88f);
            if (letdownMult <= 1.05f)
            {
                Vector2 pMid = new(glandBox.x + glandBox.width * (facesRight ? 0.22f : 0.78f), glandBox.y + glandBox.height * 0.52f);
                DrawFlowStream(pMid, Vector2.Lerp(pMid, apex, 0.5f), apex, 2, spd * 0.9f, foreCol, 6f, reverse: false, withImpactRipple: false);
            }
            if (pumpingActive)
            {
                Vector2 p1 = new(apex.x + outSign * 18f, apex.y + 1f);
                Vector2 p2 = new(apex.x + outSign * 28f, apex.y + 22f);
                DrawFlowStream(apex, p1, p2, 4, spd, foreCol, 7.5f, reverse: false, withImpactRipple: true);
            }
            else if (overflowLeak > 0.0005f)
            {
                Vector2 d1 = new(apex.x + outSign * 6f, apex.y + 10f);
                Vector2 d2 = new(apex.x + outSign * 8f, apex.y + 34f);
                DrawFlowStream(apex, d1, d2, 2, 0.85f, foreCol, 6.5f, reverse: false, withImpactRipple: true);
            }
            else
            {
                Vector2 e1 = new(apex.x + outSign * 14f, apex.y + 4f);
                Vector2 e2 = new(apex.x + outSign * 26f, apex.y + 24f);
                DrawFlowStream(apex, e1, e2, 3, spd, foreCol, 7f, reverse: false, withImpactRipple: true);
            }
        }
    }

    static void DrawMammaryDevices(Rect artRect, Vector2 apex, bool isLeft, Pawn pawn, bool pumpingActive, float overflowLeak, bool skipPumpCup = false)
    {
        if (pawn?.apparel?.WornApparel == null) return;
        float t = Time.realtimeSinceStartup;
        bool facesRight = apex.x >= artRect.center.x;
        bool hasPump = false;
        bool hasPad = false;
        float padFill = 0f;
        bool hasRing = false;
        bool hasVibrator = false;

        var worn = pawn.apparel.WornApparel;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            if (ap == null) continue;
            if (ap.TryGetComp<Comp_PortableBreastPump>() != null) hasPump = true;
            if (ap.TryGetComp<Comp_NanoBodysuit>() is { } nano && nano.BreastPumpMode != NanoPumpMode.Off && !nano.OpenBreasts) hasPump = true;
            if (ap.TryGetComp<Comp_ApparelFluidAbsorb>() is { AbsorbsMilk: true } absorb)
            {
                hasPad = true;
                padFill = Mathf.Max(padFill, isLeft ? absorb.FillRatioLeft : absorb.FillRatioRight);
            }
            if (ap.TryGetComp<Comp_ApparelNippleRing>() is { } ring && (isLeft ? ring.CoversLeft : ring.CoversRight)) hasRing = true;
            if (ap.TryGetComp<Comp_ApparelNippleVibrator>() != null) hasVibrator = true;
            if (ap.TryGetComp<Comp_VibratorPhysiology>() is { props: CompProperties_VibratorPhysiology vpp } && vpp.mammaryBoost > 0f) hasVibrator = true;
        }

        // 1) 乳垫（吸满渐染乳白）
        if (hasPad && AnatomyXRayTextures.DeviceNursingPad != null)
        {
            float pw = 22f, ph = 34f;
            float px = facesRight ? apex.x - 4f : apex.x - pw + 4f;
            Color padCol = Color.Lerp(new Color(0.92f, 0.94f, 0.96f, 0.65f), new Color(1f, 0.96f, 0.76f, 0.92f), Mathf.Clamp01(padFill));
            GUI.color = padCol;
            GUI.DrawTexture(new Rect(px, apex.y - ph * 0.5f, pw, ph), AnatomyXRayTextures.DeviceNursingPad);
        }

        // 2) 金属乳环 / 乳夹
        if (hasRing && AnatomyXRayTextures.DeviceNippleRing != null)
        {
            GUI.color = new Color(0.90f, 0.94f, 1.00f, 0.95f);
            GUI.DrawTexture(new Rect(apex.x - 8f, apex.y - 3f, 16f, 16f), AnatomyXRayTextures.DeviceNippleRing);
        }

        // 3) 乳头震动器（高频微振 + 波纹环）
        if (hasVibrator && AnatomyXRayTextures.RippleRing != null)
        {
            float jx = Mathf.Sin(t * 42f) * 1.1f;
            float jy = Mathf.Cos(t * 38f) * 0.8f;
            float rp = Mathf.Repeat(t * 2.2f, 1f);
            float rs = Mathf.Lerp(14f, 34f, rp);
            GUI.color = new Color(1.00f, 0.56f, 0.86f, (1f - rp) * 0.65f);
            GUI.DrawTexture(new Rect(apex.x + jx - rs * 0.5f, apex.y + jy - rs * 0.5f, rs, rs), AnatomyXRayTextures.RippleRing);
            GUI.color = new Color(0.96f, 0.62f, 0.88f, 0.92f);
            Widgets.DrawBoxSolid(new Rect(apex.x + jx - 4f, apex.y + jy - 6f, 8f, 12f), GUI.color);
        }

        // 4) 吸乳泵半透明喇叭罩（抽吸脉动；若已由 3D BreastPump_L 序列内绘则跳过避免重影）
        Texture2D cupTex = facesRight ? AnatomyXRayTextures.DeviceBreastPumpCupL : AnatomyXRayTextures.DeviceBreastPumpCupR;
        if (hasPump && !skipPumpCup && cupTex != null)
        {
            float vac = pumpingActive ? (1f + 0.05f * Mathf.Sin(t * 6.0f)) : 1f;
            float cw = Mathf.Clamp(artRect.width * 0.24f, 30f, 52f) * vac;
            float ch = cw;
            float cx = facesRight ? apex.x - cw * 0.14f : apex.x - cw * 0.86f;
            GUI.color = pumpingActive ? new Color(0.84f, 0.96f, 1.00f, 0.96f) : new Color(0.76f, 0.86f, 0.94f, 0.62f);
            GUI.DrawTexture(new Rect(cx, apex.y - ch * 0.5f, cw, ch), cupTex);
            if (pumpingActive && AnatomyXRayTextures.RippleRing != null)
            {
                float rp = Mathf.Repeat(t * 1.4f, 1f);
                float rs = Mathf.Lerp(16f, 36f, rp);
                GUI.color = new Color(0.45f, 0.88f, 1.00f, (1f - rp) * 0.45f);
                GUI.DrawTexture(new Rect(apex.x - rs * 0.5f, apex.y - rs * 0.5f, rs, rs), AnatomyXRayTextures.RippleRing);
            }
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

        MenstruationCompat.MenstruationVisualSnapshot mSnap = hasVagina
            ? MenstruationCompat.ReadVisualSnapshot(pawn)
            : default;

        var prevColor = GUI.color;
        var prevFont = Text.Font;
        var prevAnchor = Text.Anchor;
        try
        {
            UiFlowLayout.DrawBox(artCard, AnatomyXRayTextures.ColCardBg, ColCardBorder);

            // 方向引导 & 互联双人 / 双性视角切换按钮
            Pawn linkPartner = null;
            bool hasLink = XRayV2Renderer.IsAvailable && CatheterLinkUtility.TryGetActiveLink(pawn, out linkPartner) && linkPartner != null;
            float btnRx = artCard.xMax - 8f;

            if (hasVagina && hasPenis)
            {
                bool showingFuta = _pelvisPreferFuta && XRayV2Renderer.HasFutaPelvisAsset;
                string toggleLab = (showingFuta
                    ? "MilkCum.XRayPelvicViewFuta"
                    : (showMale ? "MilkCum.XRayPelvicViewMale" : "MilkCum.XRayPelvicViewFemale")).Translate();
                btnRx -= 90f;
                if (UiFlowLayout.DrawButton(new Rect(btnRx, artCard.y + 3f, 90f, 20f), toggleLab, UiBtnTone.Purple))
                {
                    if (XRayV2Renderer.HasFutaPelvisAsset)
                    {
                        if (_pelvisPreferFuta) { _pelvisPreferFuta = false; _pelvisPreferMale = false; }
                        else if (!_pelvisPreferMale) { _pelvisPreferMale = true; }
                        else { _pelvisPreferFuta = true; _pelvisPreferMale = false; }
                    }
                    else
                    {
                        _pelvisPreferMale = !_pelvisPreferMale;
                    }
                }
                btnRx -= 4f;
            }
            if (hasLink)
            {
                string linkBtn = _pelvisShowLinked ? "单人透视" : "互联双人";
                btnRx -= 68f;
                if (UiFlowLayout.DrawButton(new Rect(btnRx, artCard.y + 3f, 68f, 20f), linkBtn, _pelvisShowLinked ? UiBtnTone.Active : UiBtnTone.Base))
                    _pelvisShowLinked = !_pelvisShowLinked;
                btnRx -= 4f;
            }

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = UiFlowLayout.DetailKey;
            Widgets.Label(new Rect(artCard.x + 8f, artCard.y + 4f, Mathf.Max(60f, btnRx - (artCard.x + 8f)), 18f),
                (hasLink && _pelvisShowLinked)
                    ? $"互联导尿 · {pawn.LabelShort} ⇄ {linkPartner.LabelShort}"
                    : "MilkCum.XRayPelvicOrientation".Translate().ToString());

            Rect artArea = new(artCard.x + 6f, artCard.y + 24f, artCard.width - 12f, artCard.height - 28f);

            Rect renderedPelvisRect = artArea;
            bool renderedV2 = false;
            if (hasLink && _pelvisShowLinked && TryDrawLinkedTransferArtwork(artArea, pawn, snap, linkPartner, compact: false))
            {
                // 双人互联实时输液 X-Ray 已完成绘制
            }
            else
            {
                DrawRealPelvicArtwork(artArea, pawn, snap, mSnap, showMale, compact: false, out renderedPelvisRect, out renderedV2);
            }

            // 右侧三腔室数值侧栏
            DrawPelvicSidebar(sideCard, pawn, actor, snap, mSnap, showMale);

            // 基于 *_Mask.png 的像素级热区反查（悬停 Tooltip + 右键直达端口控制菜单）
            Event ev = Event.current;
            if (Mouse.IsOver(renderedPelvisRect))
            {
                Vector2 mp = ev != null ? ev.mousePosition : Vector2.zero;
                float u = Mathf.Clamp01((mp.x - renderedPelvisRect.x) / Mathf.Max(1f, renderedPelvisRect.width));
                float v = Mathf.Clamp01((mp.y - renderedPelvisRect.y) / Mathf.Max(1f, renderedPelvisRect.height));
                XRayMaskHitKind maskHit = renderedV2
                    ? XRayV2Renderer.HitTestPelvis(pawn, showMale, u, v)
                    : XRayMaskHitKind.None;

                if (maskHit != XRayMaskHitKind.None)
                {
                    string hTip = maskHit switch
                    {
                        XRayMaskHitKind.Bladder => $"{"MilkCum.XRayHotspotBladder".Translate()} · {snap?.BladderChamber?.OccupiedMl ?? 0f:0}/{snap?.BladderChamber?.CapacityMl ?? 0f:0} mL",
                        XRayMaskHitKind.Womb => $"{"MilkCum.XRayHotspotWomb".Translate()} · {snap?.WombChamber?.OccupiedMl ?? 0f:0}/{snap?.WombChamber?.CapacityMl ?? 0f:0} mL",
                        XRayMaskHitKind.Rectum => $"{"MilkCum.XRayHotspotRectum".Translate()} · {snap?.RectumChamber?.OccupiedMl ?? 0f:0}/{snap?.RectumChamber?.CapacityMl ?? 0f:0} mL",
                        _ => null,
                    };
                    if (!string.IsNullOrEmpty(hTip))
                        TooltipHandler.TipRegion(renderedPelvisRect, $"{hTip}\n{"MilkCum.XRayRightClickHint".Translate()}");
                }

                if (ev != null && ev.type == EventType.MouseDown && ev.button == 1)
                {
                    ev.Use();
                    UnifiedBodyPort port;
                    if (maskHit == XRayMaskHitKind.Bladder) port = UnifiedBodyPort.Urethra;
                    else if (maskHit == XRayMaskHitKind.Womb) port = UnifiedBodyPort.Genitals;
                    else if (maskHit == XRayMaskHitKind.Rectum) port = UnifiedBodyPort.Anus;
                    else if (showMale)
                        port = u > 0.56f ? UnifiedBodyPort.Anus : (v > 0.54f && u < 0.48f ? UnifiedBodyPort.Genitals : UnifiedBodyPort.Urethra);
                    else
                        port = u < 0.44f ? UnifiedBodyPort.Urethra : (u > 0.58f ? UnifiedBodyPort.Anus : UnifiedBodyPort.Genitals);
                    NiceHealthTabQuickMenu.OpenForPort(pawn, port, actor, fromXRay: true);
                }
            }
            else if (ev != null && ev.type == EventType.MouseDown && ev.button == 1 && Mouse.IsOver(footerRect))
            {
                ev.Use();
                NiceHealthTabQuickMenu.OpenOverview(pawn, actor, fromXRay: true);
            }
        }
        finally
        {
            GUI.color = prevColor;
            Text.Font = prevFont;
            Text.Anchor = prevAnchor;
        }

        DrawPelvicFooter(footerRect, pawn, actor, snap, mSnap, ref snapDirty);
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

        Rect artArea = new(rect.x, rect.y, rect.width, rect.height - 18f);
        DrawRealPelvicArtwork(artArea, pawn, snap, mSnap, showMale, compact: true, out _, out _);

        Text.Font = GameFont.Tiny;
        Text.Anchor = TextAnchor.MiddleCenter;
        GUI.color = UiFlowLayout.DetailKey;
        string footer = mSnap.Available && !showMale
            ? $"{mSnap.StageLabel} · {mSnap.TotalCumMl:0.#} mL"
            : $"B:{snap.BladderChamber.OccupiedMl:0} · W:{snap.WombChamber.OccupiedMl:0} · R:{snap.RectumChamber.OccupiedMl:0}";
        Widgets.Label(new Rect(rect.x, rect.yMax - 18f, rect.width, 18f), footer);
    }

    static bool TryDrawLinkedTransferArtwork(Rect artArea, Pawn pawn, FluidAccessSnapshot snap, Pawn partner, bool compact)
    {
        if (pawn == null || partner == null) return false;
        FluidAccessSnapshot partnerSnap = GetPartnerSnapshotCached(partner);
        if (partnerSnap == null) return false;

        // 左侧解剖图固定为男性侧，右侧固定为女性侧；按真实性器官排布左右角色
        bool pawnIsMaleSide = (snap.ShowGenitalsSemen && !snap.ShowGenitalsVagina)
            || (!(partnerSnap.ShowGenitalsSemen && !partnerSnap.ShowGenitalsVagina) && pawn.thingIDNumber < partner.thingIDNumber);
        Pawn leftPawn = pawnIsMaleSide ? pawn : partner;
        FluidAccessSnapshot leftSnap = pawnIsMaleSide ? snap : partnerSnap;
        Pawn rightPawn = pawnIsMaleSide ? partner : pawn;
        FluidAccessSnapshot rightSnap = pawnIsMaleSide ? partnerSnap : snap;

        int mode = CatheterLinkUtility.GetFlowModeFor(leftPawn, rightPawn);
        int flowDir = mode == 1 ? 1 : (mode == 2 ? -1 : 0);

        Texture2D tex = XRayV2Renderer.RenderLinkedTransfer(leftPawn, leftSnap, rightPawn, rightSnap, flowDir, compact);
        if (tex == null) return false;

        Rect imgRect = FitAspectRect(artArea, tex.width / (float)Mathf.Max(1, tex.height));
        GUI.color = Color.white;
        GUI.DrawTexture(imgRect, tex);

        if (!compact)
        {
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = new Color(0.86f, 0.94f, 1f, 0.92f);
            Widgets.Label(new Rect(imgRect.x + 6f, imgRect.y + 4f, imgRect.width * 0.45f, 18f),
                $"{leftPawn.LabelShort} ({leftSnap.BladderChamber.OccupiedMl:0} mL)");
            Text.Anchor = TextAnchor.UpperRight;
            Widgets.Label(new Rect(imgRect.x + imgRect.width * 0.55f, imgRect.y + 4f, imgRect.width * 0.45f - 6f, 18f),
                $"{rightPawn.LabelShort} ({rightSnap.BladderChamber.OccupiedMl:0} mL)");
            GUI.color = Color.white;
        }
        return true;
    }

    enum FemalePelvisState : byte
    {
        Base,
        Ovulation1, Ovulation2,
        Catheter,
        BladderFull1, BladderFull2,
        RectumFull,
        WombInflated1, WombInflated2, WombInflated3,
        PregW1, PregW2, PregW3,
        PregM1, PregM2, PregM3, PregM4, PregM5, PregM6, PregM7, PregM8, PregM9, PregM10,
        SexAnal,
        SexVaginal,
        SexVaginalInflated
    }

    enum MalePelvisState : byte { Base, Catheter, BladderFull1, BladderFull2, BladderFull3, RectumFull, ErectEjac, SexAnal }

    static bool IsPregState(FemalePelvisState s) => s >= FemalePelvisState.PregW1 && s <= FemalePelvisState.PregM10;
    static bool IsPregMonthFetusState(FemalePelvisState s) => s >= FemalePelvisState.PregM2 && s <= FemalePelvisState.PregM10;

    static FemalePelvisState SelectFemalePelvisState(
        bool hasLiveSex,
        in LiveSexXRayState sexSt,
        float pregProg,
        bool isEgg,
        bool hasCatheter,
        bool isOvulating,
        float bladderFill01,
        float wombFill01,
        float wombOccMl,
        float rectumFill01)
    {
        bool wombHeavy = isEgg || wombFill01 >= 0.85f || wombOccMl >= 260f;
        bool wombMid = wombFill01 >= 0.55f || wombOccMl >= 160f;
        bool wombLight = wombFill01 >= 0.25f || wombOccMl >= 70f;
        if (hasLiveSex)
        {
            if (sexSt.IsVaginal && (wombHeavy || wombMid)) return FemalePelvisState.SexVaginalInflated;
            if (sexSt.IsVaginal) return FemalePelvisState.SexVaginal;
            if (sexSt.IsAnal) return FemalePelvisState.SexAnal;
        }
        if (!isEgg && pregProg > 0.005f)
        {
            if (pregProg < 0.03f) return FemalePelvisState.PregW1;
            if (pregProg < 0.06f) return FemalePelvisState.PregW2;
            if (pregProg < 0.09f) return FemalePelvisState.PregW3;
            if (pregProg < 0.14f) return FemalePelvisState.PregM1;
            int month = Mathf.Clamp(2 + Mathf.FloorToInt(((pregProg - 0.14f) / 0.86f) * 9f), 2, 10);
            return (FemalePelvisState)((int)FemalePelvisState.PregM2 + (month - 2));
        }
        if (wombHeavy) return FemalePelvisState.WombInflated3;
        if (wombMid) return FemalePelvisState.WombInflated2;
        if (wombLight) return FemalePelvisState.WombInflated1;
        if (bladderFill01 >= 0.80f) return FemalePelvisState.BladderFull2;
        if (bladderFill01 >= 0.55f) return FemalePelvisState.BladderFull1;
        if (hasCatheter) return FemalePelvisState.Catheter;
        if (isOvulating) return (Time.realtimeSinceStartup % 6f) < 3f ? FemalePelvisState.Ovulation1 : FemalePelvisState.Ovulation2;
        if (rectumFill01 >= 0.65f) return FemalePelvisState.RectumFull;
        return FemalePelvisState.Base;
    }

    static MalePelvisState SelectMalePelvisState(
        bool hasLiveSex,
        in LiveSexXRayState sexSt,
        bool hasCatheter,
        float bladderFill01,
        float rectumFill01)
    {
        if (hasLiveSex)
        {
            if (sexSt.IsAnal) return MalePelvisState.SexAnal;
            if (sexSt.EjacActive || sexSt.IsActive) return MalePelvisState.ErectEjac;
        }
        if (bladderFill01 >= 0.85f) return MalePelvisState.BladderFull3;
        if (bladderFill01 >= 0.65f) return MalePelvisState.BladderFull2;
        if (bladderFill01 >= 0.45f) return MalePelvisState.BladderFull1;
        if (hasCatheter) return MalePelvisState.Catheter;
        if (rectumFill01 >= 0.65f) return MalePelvisState.RectumFull;
        return MalePelvisState.Base;
    }

    static Texture2D ResolveFemalePelvisTexture(FemalePelvisState desired, out FemalePelvisState resolved)
    {
        if (desired == FemalePelvisState.SexVaginalInflated)
        {
            if (AnatomyXRayTextures.RealPelvisFemaleSexVaginalInflated is { } svi) { resolved = desired; return svi; }
            if (AnatomyXRayTextures.RealPelvisFemaleSexVaginal is { } sv) { resolved = FemalePelvisState.SexVaginal; return sv; }
            if (AnatomyXRayTextures.RealPelvisFemaleWombInflated3 is { } wi3) { resolved = FemalePelvisState.WombInflated3; return wi3; }
        }
        else if (desired == FemalePelvisState.SexVaginal)
        {
            Texture2D[] frames = AnatomyXRayTextures.RealPelvisFemaleSexVaginalFrames;
            if (frames != null && frames.Length >= 2)
            {
                resolved = desired;
                return frames[frames.Length - 1];
            }
            if (AnatomyXRayTextures.RealPelvisFemaleSexVaginal is { } sv) { resolved = desired; return sv; }
        }
        else if (desired == FemalePelvisState.SexAnal && AnatomyXRayTextures.RealPelvisFemaleSexAnal is { } sa)
        { resolved = desired; return sa; }
        else if (desired == FemalePelvisState.WombInflated3 && AnatomyXRayTextures.RealPelvisFemaleWombInflated3 is { } wi3)
        { resolved = desired; return wi3; }
        else if (desired == FemalePelvisState.WombInflated2 && AnatomyXRayTextures.RealPelvisFemaleWombInflated2 is { } wi2)
        { resolved = desired; return wi2; }
        else if (desired == FemalePelvisState.WombInflated1 && AnatomyXRayTextures.RealPelvisFemaleWombInflated1 is { } wi1)
        { resolved = desired; return wi1; }
        else if (desired == FemalePelvisState.BladderFull2 && AnatomyXRayTextures.RealPelvisFemaleBladderFull2 is { } bf2)
        { resolved = desired; return bf2; }
        else if (desired == FemalePelvisState.BladderFull1 && AnatomyXRayTextures.RealPelvisFemaleBladderFull1 is { } bf1)
        { resolved = desired; return bf1; }
        else if (desired == FemalePelvisState.Catheter && AnatomyXRayTextures.RealPelvisFemaleCatheter is { } ca)
        { resolved = desired; return ca; }
        else if (desired == FemalePelvisState.Ovulation1 && AnatomyXRayTextures.RealPelvisFemaleOvulation1 is { } o1)
        { resolved = desired; return o1; }
        else if (desired == FemalePelvisState.Ovulation2 && AnatomyXRayTextures.RealPelvisFemaleOvulation2 is { } o2)
        { resolved = desired; return o2; }
        else if (desired == FemalePelvisState.RectumFull && AnatomyXRayTextures.RealPelvisFemaleRectumFull is { } rf)
        { resolved = desired; return rf; }
        else if (desired is >= FemalePelvisState.PregW1 and <= FemalePelvisState.PregW3)
        {
            int w = 1 + (desired - FemalePelvisState.PregW1);
            if (AnatomyXRayTextures.GetRealPelvisFemalePregW(w) is { } wt) { resolved = desired; return wt; }
        }
        else if (desired is >= FemalePelvisState.PregM1 and <= FemalePelvisState.PregM10)
        {
            int m = 1 + (desired - FemalePelvisState.PregM1);
            if (AnatomyXRayTextures.GetRealPelvisFemalePreg(m) is { } mt) { resolved = desired; return mt; }
        }
        resolved = FemalePelvisState.Base;
        return AnatomyXRayTextures.RealPelvisFemaleCutout;
    }

    static Texture2D ResolveMalePelvisTexture(MalePelvisState desired, out MalePelvisState resolved)
    {
        if (desired == MalePelvisState.SexAnal && AnatomyXRayTextures.RealPelvisMaleSexAnal is { } sa)
        { resolved = desired; return sa; }
        if (desired == MalePelvisState.ErectEjac && AnatomyXRayTextures.RealPelvisMaleErectEjac is { } ee)
        { resolved = desired; return ee; }
        if (desired == MalePelvisState.Catheter && AnatomyXRayTextures.RealPelvisMaleCatheter is { } mc)
        { resolved = desired; return mc; }
        if (desired == MalePelvisState.BladderFull3 && AnatomyXRayTextures.RealPelvisMaleBladderFull3 is { } bf3)
        { resolved = desired; return bf3; }
        if (desired == MalePelvisState.BladderFull2 && AnatomyXRayTextures.RealPelvisMaleBladderFull2 is { } bf2)
        { resolved = desired; return bf2; }
        if (desired == MalePelvisState.BladderFull1 && AnatomyXRayTextures.RealPelvisMaleBladderFull1 is { } bf1)
        { resolved = desired; return bf1; }
        if (desired == MalePelvisState.RectumFull && AnatomyXRayTextures.RealPelvisMaleRectumFull is { } rf)
        { resolved = desired; return rf; }
        resolved = MalePelvisState.Base;
        return AnatomyXRayTextures.RealPelvisMaleCutout;
    }

    static void GetFemaleUvBoxes(
        FemalePelvisState state,
        Rect imgRect,
        out Rect bladder,
        out Rect uterus,
        out Rect vagina,
        out Rect rectum)
    {
        // 所有坐标来自 scratch/xray_uv_table.json 与 xray_f6_verify.png 像素实测
        switch (state)
        {
            case FemalePelvisState.SexVaginal:
                bladder = SubRect(imgRect, 0.400f, 0.350f, 0.541f, 0.525f);
                uterus  = SubRect(imgRect, 0.519f, 0.246f, 0.631f, 0.440f);
                vagina  = SubRect(imgRect, 0.525f, 0.408f, 0.667f, 0.621f);
                rectum  = SubRect(imgRect, 0.625f, 0.329f, 0.759f, 0.727f);
                return;
            case FemalePelvisState.Catheter:
                bladder = SubRect(imgRect, 0.344f, 0.515f, 0.497f, 0.629f);
                uterus  = SubRect(imgRect, 0.441f, 0.392f, 0.600f, 0.581f);
                vagina  = SubRect(imgRect, 0.469f, 0.529f, 0.600f, 0.771f);
                rectum  = SubRect(imgRect, 0.570f, 0.379f, 0.706f, 0.752f);
                return;
            case FemalePelvisState.BladderFull1:
                bladder = SubRect(imgRect, 0.291f, 0.379f, 0.509f, 0.742f);
                uterus  = SubRect(imgRect, 0.489f, 0.365f, 0.603f, 0.592f);
                vagina  = SubRect(imgRect, 0.459f, 0.540f, 0.603f, 0.781f);
                rectum  = SubRect(imgRect, 0.570f, 0.379f, 0.705f, 0.760f);
                return;
            case FemalePelvisState.BladderFull2:
                bladder = SubRect(imgRect, 0.252f, 0.271f, 0.509f, 0.742f);
                uterus  = SubRect(imgRect, 0.489f, 0.365f, 0.603f, 0.592f);
                vagina  = SubRect(imgRect, 0.459f, 0.540f, 0.603f, 0.781f);
                rectum  = SubRect(imgRect, 0.570f, 0.379f, 0.705f, 0.760f);
                return;
            case FemalePelvisState.RectumFull:
                bladder = SubRect(imgRect, 0.344f, 0.517f, 0.495f, 0.702f);
                uterus  = SubRect(imgRect, 0.441f, 0.392f, 0.589f, 0.581f);
                vagina  = SubRect(imgRect, 0.459f, 0.529f, 0.589f, 0.781f);
                rectum  = SubRect(imgRect, 0.567f, 0.373f, 0.714f, 0.781f);
                return;
            case FemalePelvisState.WombInflated1:
                bladder = SubRect(imgRect, 0.342f, 0.540f, 0.494f, 0.731f);
                uterus  = SubRect(imgRect, 0.406f, 0.367f, 0.591f, 0.560f);
                vagina  = SubRect(imgRect, 0.453f, 0.550f, 0.591f, 0.792f);
                rectum  = SubRect(imgRect, 0.570f, 0.379f, 0.705f, 0.752f);
                return;
            case FemalePelvisState.WombInflated2:
                bladder = SubRect(imgRect, 0.342f, 0.540f, 0.491f, 0.752f);
                uterus  = SubRect(imgRect, 0.328f, 0.225f, 0.581f, 0.571f);
                vagina  = SubRect(imgRect, 0.453f, 0.569f, 0.581f, 0.798f);
                rectum  = SubRect(imgRect, 0.570f, 0.379f, 0.705f, 0.760f);
                return;
            case FemalePelvisState.WombInflated3:
                bladder = SubRect(imgRect, 0.344f, 0.558f, 0.481f, 0.760f);
                uterus  = SubRect(imgRect, 0.253f, 0.138f, 0.581f, 0.560f);
                vagina  = SubRect(imgRect, 0.453f, 0.590f, 0.572f, 0.798f);
                rectum  = SubRect(imgRect, 0.570f, 0.379f, 0.705f, 0.760f);
                return;
            case FemalePelvisState.PregM2:
                bladder = SubRect(imgRect, 0.344f, 0.515f, 0.497f, 0.710f);
                vagina  = SubRect(imgRect, 0.453f, 0.550f, 0.581f, 0.792f);
                uterus  = vagina;
                rectum  = SubRect(imgRect, 0.570f, 0.379f, 0.706f, 0.752f);
                return;
            case FemalePelvisState.PregM3:
                bladder = SubRect(imgRect, 0.344f, 0.523f, 0.497f, 0.721f);
                vagina  = SubRect(imgRect, 0.453f, 0.558f, 0.581f, 0.796f);
                uterus  = vagina;
                rectum  = SubRect(imgRect, 0.570f, 0.379f, 0.706f, 0.752f);
                return;
            case FemalePelvisState.PregM4:
                bladder = SubRect(imgRect, 0.344f, 0.529f, 0.491f, 0.742f);
                vagina  = SubRect(imgRect, 0.453f, 0.579f, 0.570f, 0.796f);
                uterus  = vagina;
                rectum  = SubRect(imgRect, 0.570f, 0.379f, 0.706f, 0.752f);
                return;
            case FemalePelvisState.PregM5:
            case FemalePelvisState.PregM6:
            case FemalePelvisState.PregM7:
                bladder = SubRect(imgRect, 0.344f, 0.548f, 0.481f, 0.760f);
                vagina  = SubRect(imgRect, 0.453f, 0.590f, 0.561f, 0.798f);
                uterus  = vagina;
                rectum  = SubRect(imgRect, 0.580f, 0.379f, 0.706f, 0.752f);
                return;
            case FemalePelvisState.PregM8:
            case FemalePelvisState.PregM9:
            case FemalePelvisState.PregM10:
                bladder = SubRect(imgRect, 0.345f, 0.562f, 0.481f, 0.760f);
                vagina  = SubRect(imgRect, 0.452f, 0.604f, 0.552f, 0.802f);
                uterus  = vagina;
                rectum  = SubRect(imgRect, 0.570f, 0.379f, 0.706f, 0.752f);
                return;
            default:
                // Base / Ovulation1 / Ovulation2 / PregW1..M1
                bladder = SubRect(imgRect, 0.344f, 0.515f, 0.497f, 0.692f);
                uterus  = SubRect(imgRect, 0.441f, 0.392f, 0.600f, 0.581f);
                vagina  = SubRect(imgRect, 0.469f, 0.529f, 0.600f, 0.771f);
                rectum  = SubRect(imgRect, 0.570f, 0.379f, 0.706f, 0.752f);
                return;
        }
    }

    static void GetMaleUvBoxes(MalePelvisState state, Rect imgRect, out Rect bladder, out Rect rectum)
    {
        switch (state)
        {
            case MalePelvisState.Catheter:
                bladder = SubRect(imgRect, 0.378f, 0.392f, 0.547f, 0.510f);
                rectum = SubRect(imgRect, 0.553f, 0.350f, 0.683f, 0.688f);
                return;
            case MalePelvisState.BladderFull1:
                bladder = SubRect(imgRect, 0.378f, 0.392f, 0.547f, 0.535f);
                rectum = SubRect(imgRect, 0.552f, 0.350f, 0.683f, 0.692f);
                return;
            case MalePelvisState.BladderFull2:
                bladder = SubRect(imgRect, 0.356f, 0.300f, 0.553f, 0.535f);
                rectum = SubRect(imgRect, 0.553f, 0.350f, 0.683f, 0.690f);
                return;
            case MalePelvisState.BladderFull3:
                bladder = SubRect(imgRect, 0.347f, 0.279f, 0.555f, 0.535f);
                rectum = SubRect(imgRect, 0.553f, 0.350f, 0.683f, 0.685f);
                return;
            case MalePelvisState.RectumFull:
                bladder = SubRect(imgRect, 0.378f, 0.392f, 0.542f, 0.527f);
                rectum = SubRect(imgRect, 0.552f, 0.348f, 0.689f, 0.688f);
                return;
            default:
                bladder = SubRect(imgRect, 0.378f, 0.392f, 0.545f, 0.519f);
                rectum = SubRect(imgRect, 0.553f, 0.350f, 0.681f, 0.679f);
                return;
        }
    }

    static bool IsGenitalPumpActive(Pawn pawn, bool showMale, out bool hasCumPump, out bool hasVagPump, out bool isAutoActive)
    {
        hasCumPump = false;
        hasVagPump = false;
        isAutoActive = false;
        var worn = pawn?.apparel?.WornApparel;
        if (worn == null) return false;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            if (ap == null) continue;
            if (ap.TryGetComp<Comp_PortableCumPump>() is { } cp)
            {
                hasCumPump = true;
                if (cp.AutoPump) isAutoActive = true;
            }
            if (ap.TryGetComp<Comp_PortableVaginaPump>() is { } vp)
            {
                hasVagPump = true;
                if (vp.AutoPump) isAutoActive = true;
            }
            if (ap.TryGetComp<Comp_NanoBodysuit>() is { } nano
                && nano.GenitalPumpMode != NanoPumpMode.Off
                && !nano.OpenGenitals)
            {
                if (showMale) hasCumPump = true;
                else hasVagPump = true;
                isAutoActive = true;
            }
        }
        return showMale ? hasCumPump : hasVagPump;
    }

    static void DrawRealPelvicArtwork(
        Rect artArea,
        Pawn pawn,
        FluidAccessSnapshot snap,
        MenstruationCompat.MenstruationVisualSnapshot mSnap,
        bool showMale,
        bool compact,
        out Rect renderedImgRect,
        out bool renderedV2)
    {
        renderedImgRect = artArea;
        renderedV2 = false;
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.realtimeSinceStartup * 3.0f);
        int babyCount = 0;
        bool isEgg = false;
        float pregProg = showMale ? 0f : GetPregnancyInfo(pawn, out babyCount, out isEgg);
        float bOcc = snap?.BladderChamber?.OccupiedMl ?? 0f;
        float bCap = Mathf.Max(1f, snap?.BladderChamber?.CapacityMl ?? 1000f);
        float bFill01 = Mathf.Clamp01(bOcc / bCap);
        float wOcc = snap?.WombChamber?.OccupiedMl ?? 0f;
        float wCap = Mathf.Max(1f, snap?.WombChamber?.CapacityMl ?? 100f);
        float wFill01 = Mathf.Clamp01(wOcc / wCap);
        float rOcc = snap?.RectumChamber?.OccupiedMl ?? 0f;
        float rCap = Mathf.Max(1f, snap?.RectumChamber?.CapacityMl ?? 500f);
        float rFill01 = Mathf.Clamp01(rOcc / rCap);

        bool hasLiveSex = SexXRayStateTracker.TryGetLiveState(pawn, out LiveSexXRayState sexState);
        float liveFillScale = (hasLiveSex && sexState.EjacActive)
            ? Mathf.Lerp(0.68f, 1.0f, sexState.EjacFillBlend01)
            : 1.0f;

        bool hasCath = CatheterUtility.TryGetActiveCatheter(pawn, out bool cathValveOpen, out _, out _, out BagHangPosition cathHang);
        bool cathInfusing = cathHang == BagHangPosition.HighInfuse;

        // 0) 接通 XRayOverlaySlot.PelvisBase：允许第三方种族包直接替换整张骨盆底图
        Texture2D customBaseTex = XRayOverlayRegistry.TryResolveSlotTexture(
            pawn, XRayOverlaySlot.PelvisBase, showMale, pregProg, isEgg, out XRayOverlayDef customBaseDef);
        if (customBaseTex != null && customBaseDef != null && customBaseDef.replaceSlotDefault)
        {
            Rect cbRect = FitAspectRect(artArea, customBaseTex.width / (float)Mathf.Max(1, customBaseTex.height));
            GUI.color = customBaseDef.tint;
            GUI.DrawTexture(cbRect, customBaseTex);
            GUI.color = Color.white;
            if (!showMale)
            {
                XRayOverlayRegistry.DrawSlotOverlays(cbRect, pawn, XRayOverlaySlot.WombOvum, false, mSnap.IsOvulating ? 1f : 0f, false, Mathf.Max(1, mSnap.EggStack));
                XRayOverlayRegistry.DrawSlotOverlays(cbRect, pawn, XRayOverlaySlot.WombDevice, false, HasImplantedIUD(pawn) ? 1f : 0f, false);
                XRayOverlayRegistry.DrawSlotOverlays(cbRect, pawn, XRayOverlaySlot.WombFetus, false, pregProg, isEgg, Mathf.Max(1, babyCount));
                XRayOverlayRegistry.DrawSlotOverlays(cbRect, pawn, XRayOverlaySlot.WombParasite, false, GonadzCompat.CountWombOrGonadParasites(pawn) > 0 ? 1f : 0f, false);
            }
            DrawPelvicDevices(cbRect, pawn, showMale, hasRealCatheterArt: false);
            XRayOverlayRegistry.DrawSlotOverlays(cbRect, pawn, XRayOverlaySlot.BladderDevice, showMale, hasCath ? 1f : 0f, false);
            XRayOverlayRegistry.DrawSlotOverlays(cbRect, pawn, XRayOverlaySlot.RectumDevice, showMale, FluidInfusionUtility.IsChamberSealed(pawn, FluidInfusionChamber.Anus) ? 1f : 0f, false);
            renderedImgRect = cbRect;
            GUI.color = Color.white;
            return;
        }

        // ─── X-Ray 2.0 真实透明黏膜渲染管线（非妊娠/排卵/自定义种族胎儿走 2.0；人类孕期直接回归真实 W1..W3 / M1..M10 医学 PNG 切面，绝不叠丑程序胎儿）───
        bool hasCustomRaceFetus = !showMale && pregProg > 0.005f
            && XRayOverlayRegistry.HasReplacingOverlay(pawn, XRayOverlaySlot.WombFetus, false, pregProg, isEgg, Mathf.Max(1, babyCount));
        bool useAnalCutout = hasLiveSex && sexState.IsAnal
            && (showMale ? AnatomyXRayTextures.RealPelvisMaleSexAnal : AnatomyXRayTextures.RealPelvisFemaleSexAnal) != null;
        bool useRealHumanPregCutout = !showMale && !isEgg && pregProg > 0.005f && !hasCustomRaceFetus;
        if (!useAnalCutout && !useRealHumanPregCutout && XRayV2Renderer.IsAvailable)
        {
            bool isPregOrLargeWomb = !showMale && (pregProg > 0.05f || wFill01 > 0.72f);
            bool useFuta = (snap?.ShowGenitalsVagina == true && snap?.ShowGenitalsSemen == true) && _pelvisPreferFuta && XRayV2Renderer.HasFutaPelvisAsset;
            float pAssim = Mathf.Max(
                LatexAssimilationSystem.GetPortAssimilationProgress(pawn, UnifiedBodyPort.Genitals),
                LatexAssimilationSystem.GetPortAssimilationProgress(pawn, UnifiedBodyPort.Urethra),
                LatexAssimilationSystem.GetPortAssimilationProgress(pawn, UnifiedBodyPort.Anus));
            XRayOrganMaterialKind pMat = ResolveOrganMaterial(pawn, pAssim, false);

            XRayToolAnimDef activeTool = null;
            if (!showMale && !useFuta)
            {
                activeTool = XRayToolAnimRegistry.TryResolveActiveTool(
                    pawn, XRayToolAnimSlot.Uterine, false, in sexState, hasLiveSex, isPregOrLargeWomb);
                if (activeTool == null)
                {
                    activeTool = XRayToolAnimRegistry.TryResolveActiveTool(
                        pawn, XRayToolAnimSlot.Vaginal, false, in sexState, hasLiveSex, isPregOrLargeWomb);
                }
            }
            if (activeTool == null && !useFuta)
            {
                activeTool = XRayToolAnimRegistry.TryResolveActiveTool(
                    pawn, XRayToolAnimSlot.Anal, showMale, in sexState, hasLiveSex, isPregOrLargeWomb);
            }

            Texture2D v2Tex = activeTool != null
                ? XRayV2Renderer.RenderToolAnimation(pawn, snap, activeTool, hasLiveSex && sexState.EjacActive, hasLiveSex && sexState.IsMachine, mSnap.IsBleeding, compact, liveFillScale)
                : XRayV2Renderer.RenderSinglePelvis(pawn, snap, showMale, mSnap.IsBleeding, hasCath, cathValveOpen, cathInfusing, compact, liveFillScale, pregProg, isEgg, null, useFuta, pAssim, pMat);

            if (v2Tex != null)
            {
                Rect v2Rect = FitAspectRect(artArea, v2Tex.width / (float)Mathf.Max(1, v2Tex.height));
                renderedImgRect = v2Rect;
                renderedV2 = true;
                XRayV2Renderer.TryGetActivePelvisCavity(pawn, XRayMaskHitKind.Womb, out XRayV2CavityIndex wombMask);
                XRayV2Renderer.TryGetActivePelvisCavity(pawn, XRayMaskHitKind.Bladder, out XRayV2CavityIndex bladderMask);
                XRayV2Renderer.TryGetActivePelvisCavity(pawn, XRayMaskHitKind.Rectum, out XRayV2CavityIndex rectumMask);

                GUI.color = Color.white;
                GUI.DrawTexture(v2Rect, v2Tex);
                XRayOverlayRegistry.DrawSlotOverlays(v2Rect, pawn, XRayOverlaySlot.PelvisBase, showMale, pregProg, isEgg, Mathf.Max(1, babyCount));

                // 轻量化生理状态与特殊叠加（绝不叠加旧版蓝线假导尿管或程序几何假图形！）
                if (!showMale)
                {
                    var anatV2 = pawn.GetAnatomyComp();
                    if (anatV2?.HasIntactHymen() == true && activeTool == null)
                    {
                        Vector2 hy = Pt(v2Rect, 0.495f, 0.675f);
                        if (AnatomyXRayTextures.DetailHymen != null)
                        {
                            GUI.color = new Color(1f, 1f, 1f, 0.90f);
                            GUI.DrawTexture(new Rect(hy.x - 10f, hy.y - 5f, 20f, 10f), AnatomyXRayTextures.DetailHymen);
                        }
                    }

                    // 排卵 / 受精 3 帧动画 / 分裂 / 着床 / 经期出血 / 虫卵寄生 + 自定义 XRayOverlayDef（支持 clipToChamberMask）
                    bool eggReplaced = isEgg && XRayOverlayRegistry.HasReplacingOverlay(pawn, XRayOverlaySlot.WombFetus, false, pregProg, true, Mathf.Max(1, babyCount));
                    XRayOverlayRegistry.DrawSlotOverlays(
                        v2Rect, pawn, XRayOverlaySlot.WombOvum, false, mSnap.IsOvulating ? 1f : 0f, false, Mathf.Max(1, mSnap.EggStack), wombMask);
                    DrawMenstruationCycleOverlays(v2Rect, pawn, mSnap, isEgg && !eggReplaced, babyCount, pregProg, pulse);

                    XRayOverlayRegistry.DrawSlotOverlays(
                        v2Rect, pawn, XRayOverlaySlot.WombDevice, false, HasImplantedIUD(pawn) ? 1f : 0f, false, 1, wombMask);

                    bool fetusReplaced = XRayOverlayRegistry.DrawSlotOverlays(
                        v2Rect, pawn, XRayOverlaySlot.WombFetus, false, pregProg, isEgg, Mathf.Max(1, babyCount), wombMask);
                    if (!fetusReplaced && isEgg == false && pregProg > 0.005f)
                    {
                        GetPregnancyDetails(pawn, out _, out _, out string spLbl, out _);
                        Texture2D nhFetus = ResolveNonHumanFetusTexture(pawn, isEgg, spLbl);
                        if (nhFetus != null)
                        {
                            float breath = 1f + 0.03f * pulse;
                            float sz = Mathf.Lerp(26f, 68f, Mathf.Clamp01(pregProg)) * breath;
                            Vector2 fc = Pt(v2Rect, 0.495f, 0.415f);
                            GUI.color = Color.white;
                            GUI.DrawTexture(new Rect(fc.x - sz * 0.5f, fc.y - sz * 0.5f, sz, sz), nhFetus, ScaleMode.ScaleToFit);
                        }
                    }

                    int parasitesV2 = GonadzCompat.CountWombOrGonadParasites(pawn);
                    bool parReplaced = XRayOverlayRegistry.DrawSlotOverlays(
                        v2Rect, pawn, XRayOverlaySlot.WombParasite, false, parasitesV2 > 0 ? 1f : 0f, false, Mathf.Max(1, parasitesV2), wombMask);
                    if (!parReplaced && parasitesV2 > 0)
                    {
                        float pp = 0.72f + 0.28f * Mathf.Sin(Time.realtimeSinceStartup * 4.5f);
                        int dots = Mathf.Min(4, parasitesV2);
                        for (int i = 0; i < dots; i++)
                        {
                            Vector2 sp = Pt(v2Rect, 0.495f + (i - (dots - 1) * 0.5f) * 0.03f, 0.43f + (i % 2 == 0 ? -0.02f : 0.02f));
                            GUI.color = new Color(1f, 1f, 1f, pp);
                            GUI.DrawTexture(new Rect(sp.x - 9f, sp.y - 9f, 18f, 18f), AnatomyXRayTextures.DetailParasite ?? AnatomyXRayTextures.SoftGlow);
                        }
                    }
                    if (hasLiveSex && sexState.IsVaginal && sexState.EjacActive)
                    {
                        Rect v2Uterus = SubRect(v2Rect, 0.43f, 0.36f, 0.60f, 0.54f);
                        Rect v2Vagina = SubRect(v2Rect, 0.45f, 0.52f, 0.60f, 0.72f);
                        DrawLiveIntercourseAndEjaculation(v2Rect, v2Uterus, v2Vagina, pawn, sexState, showMale: false, compact);
                    }
                }
                else
                {
                    if (GenitalStateSync.IsVasectomized(pawn) && AnatomyXRayTextures.ClampRing != null)
                    {
                        Vector2 vc = Pt(v2Rect, 0.275f, 0.575f);
                        GUI.color = Color.white;
                        GUI.DrawTexture(new Rect(vc.x - 10f, vc.y - 10f, 20f, 20f), AnatomyXRayTextures.ClampRing);
                    }
                    if (hasLiveSex && sexState.EjacActive)
                        DrawLiveIntercourseAndEjaculation(v2Rect, default, default, pawn, sexState, showMale: true, compact);
                }

                // 在 X-Ray 2.0 上补画塞具/震动棒/吸精吸阴泵（跳过已由工具动画内绘的导尿管与阴道震动棒）
                DrawPelvicDevices(v2Rect, pawn, showMale, hasRealCatheterArt: true,
                    skipVaginalVibrator: activeTool?.suppressesVaginalVibratorOverlay == true, skipCatheterDroplets: true);
                XRayOverlayRegistry.DrawSlotOverlays(v2Rect, pawn, XRayOverlaySlot.BladderDevice, showMale, hasCath ? 1f : 0f, false, 1, bladderMask);
                XRayOverlayRegistry.DrawSlotOverlays(v2Rect, pawn, XRayOverlaySlot.RectumDevice, showMale, FluidInfusionUtility.IsChamberSealed(pawn, FluidInfusionChamber.Anus) ? 1f : 0f, false, 1, rectumMask);

                // 乳胶同化微光 + 大窗 LOD 神经丛敏感脉冲 + 双生共振光桥
                float uAssimV2 = LatexAssimilationSystem.GetPortAssimilationProgress(pawn, UnifiedBodyPort.Urethra);
                float gAssimV2 = LatexAssimilationSystem.GetPortAssimilationProgress(pawn, UnifiedBodyPort.Genitals);
                float aAssimV2 = LatexAssimilationSystem.GetPortAssimilationProgress(pawn, UnifiedBodyPort.Anus);
                if (uAssimV2 > 0.05f) { GUI.color = new Color(ColLatexGlow.r, ColLatexGlow.g, ColLatexGlow.b, uAssimV2 * 0.20f); GUI.DrawTexture(SubRect(v2Rect, 0.28f, 0.44f, 0.56f, 0.60f), AnatomyXRayTextures.SoftGlow); }
                if (!showMale && gAssimV2 > 0.05f) { GUI.color = new Color(ColLatexGlow.r, ColLatexGlow.g, ColLatexGlow.b, gAssimV2 * 0.20f); GUI.DrawTexture(SubRect(v2Rect, 0.42f, 0.36f, 0.62f, 0.56f), AnatomyXRayTextures.SoftGlow); }
                if (aAssimV2 > 0.05f) { GUI.color = new Color(ColLatexGlow.r, ColLatexGlow.g, ColLatexGlow.b, aAssimV2 * 0.20f); GUI.DrawTexture(SubRect(v2Rect, 0.58f, 0.40f, 0.74f, 0.68f), AnatomyXRayTextures.SoftGlow); }
                if (!compact)
                {
                    if (hasLiveSex || pAssim > 0.25f)
                    {
                        Texture2D pPlex = XRayV2Renderer.GetLosslessAssetTexture("FX/Neural_Plexus_Pelvis.png");
                        if (pPlex != null)
                        {
                            GUI.color = new Color(0.72f, 0.94f, 1f, (hasLiveSex ? 0.38f : 0.22f) * (0.6f + 0.4f * pulse));
                            GUI.DrawTexture(v2Rect, pPlex);
                        }
                    }
                    DrawTwinResonanceBridgeOverlay(v2Rect, snap);
                }
                GUI.color = Color.white;
                return;
            }
        }

        Rect imgRect = FitAspectRect(artArea, 4f / 3f);
        FemalePelvisState fDesired = FemalePelvisState.Base;
        FemalePelvisState fResolved = FemalePelvisState.Base;
        MalePelvisState mResolved = MalePelvisState.Base;
        Texture2D cutout;
        if (showMale)
        {
            MalePelvisState mDesired = SelectMalePelvisState(hasLiveSex, sexState, hasCath, bFill01, rFill01);
            cutout = ResolveMalePelvisTexture(mDesired, out mResolved);
        }
        else
        {
            fDesired = SelectFemalePelvisState(hasLiveSex, sexState, pregProg, isEgg, hasCath, mSnap.IsOvulating, bFill01, wFill01, wOcc, rFill01);
            cutout = ResolveFemalePelvisTexture(fDesired, out fResolved);
            // 多胞胎 (≥2) / 临产入盆 (≥95%) 切换至专属医学图谱切面
            if (!isEgg && IsPregState(fResolved))
            {
                if (pregProg >= 0.95f && AnatomyXRayTextures.FetusLaborEngaged != null)
                    cutout = AnatomyXRayTextures.FetusLaborEngaged;
                else if (babyCount >= 2)
                {
                    Texture2D tw = pregProg < 0.38f ? AnatomyXRayTextures.FetusTwinsEarly
                        : (pregProg < 0.72f ? AnatomyXRayTextures.FetusTwinsMid : AnatomyXRayTextures.FetusTwinsLate);
                    if (tw != null) cutout = tw;
                }
            }
            // 实时序列帧播放（Frames/SexVaginal_F00..F02）：零穿模、零黑洞，按抽插节拍或射精微搏动选帧
            if (fResolved == FemalePelvisState.SexVaginal)
            {
                Texture2D[] frames = AnatomyXRayTextures.RealPelvisFemaleSexVaginalFrames;
                if (frames != null && frames.Length >= 2)
                {
                    float speed = sexState.IsMachine ? 3.8f : (sexState.EjacActive ? 3.2f : 2.1f);
                    float raw = 0.5f + 0.5f * Mathf.Sin(Time.realtimeSinceStartup * speed);
                    int idx;
                    if (sexState.EjacActive)
                        idx = raw >= 0.45f ? frames.Length - 1 : Mathf.Max(0, frames.Length - 2);
                    else
                        idx = Mathf.Clamp(Mathf.RoundToInt(raw * (frames.Length - 1)), 0, frames.Length - 1);
                    if (frames[idx] != null) cutout = frames[idx];
                }
            }
        }

        // 1) 根据“实际解析到的真实底图”使用对应像素校准 UV 盒，确保液体绝不溢出腔室
        Rect bladderBox, uterusBox, vaginaCanalBox, rectumBox;
        if (showMale)
        {
            GetMaleUvBoxes(mResolved, imgRect, out bladderBox, out rectumBox);
            uterusBox = default;
            vaginaCanalBox = default;
        }
        else
        {
            GetFemaleUvBoxes(fResolved, imgRect, out bladderBox, out uterusBox, out vaginaCanalBox, out rectumBox);
        }

        // 2) 底层腔室暗底 + 统一按物理密度与来源排布的动态波形多液种填充（射精爆发期液位平滑上涌）
        DrawChamberLumen(bladderBox, snap?.BladderChamber, 0.4f);
        DrawChamberLumen(rectumBox, snap?.RectumChamber, 2.2f);
        if (!showMale)
        {
            if (IsPregMonthFetusState(fResolved))
            {
                DrawChamberLumen(vaginaCanalBox, snap?.WombChamber, 1.1f, liveFillScale);
            }
            else
            {
                DrawChamberLumen(uterusBox, snap?.WombChamber, 1.1f, liveFillScale);
                DrawChamberLumen(vaginaCanalBox, snap?.WombChamber, 1.5f, liveFillScale);
            }
        }

        // 3) 真实骨盆矢状 PNG 镂空图（务必 Color.white 确保无缝）
        GUI.color = Color.white;
        if (cutout != null)
            GUI.DrawTexture(imgRect, cutout);

        // 4) 女性专属叠加：子宫内膜充血光晕 / 排卵卵泡 / 真实妊娠胎心脉冲 / 处女膜 / 寄生虫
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

                if (mSnap.IsOvulating && fResolved == FemalePelvisState.Base)
                {
                    Vector2 ov = Pt(imgRect, 0.475f, 0.275f);
                    GUI.color = new Color(1.00f, 0.92f, 0.58f, 0.65f + 0.35f * pulse);
                    GUI.DrawTexture(new Rect(ov.x - 6f, ov.y - 6f, 12f, 12f), AnatomyXRayTextures.SoftGlow);
                }
            }

            // 真实妊娠胎心搏动脉冲 + 月经周期叠加（卵巢3态/受精3帧/经期出血/虫卵4档）
            DrawMenstruationCycleOverlays(imgRect, pawn, mSnap, isEgg, babyCount, pregProg, pulse);
            if (IsPregState(fResolved))
            {
                float heartPulse = 0.5f + 0.5f * Mathf.Sin(Time.realtimeSinceStartup * 5.2f);
                Vector2 heartPos = Pt(imgRect, 0.370f, 0.375f);
                GUI.color = new Color(1.00f, 0.86f, 0.46f, 0.16f + 0.20f * heartPulse);
                GUI.DrawTexture(new Rect(heartPos.x - 24f, heartPos.y - 24f, 48f, 48f), AnatomyXRayTextures.SoftGlow);
                if (!compact && babyCount > 1)
                    UiFlowLayout.DrawPill(new Rect(imgRect.x + imgRect.width * 0.46f, imgRect.y + imgRect.height * 0.14f, 30f, 15f), $"×{babyCount}", UiFlowLayout.DetailGold);
            }
            else if (pregProg > 0.005f && !isEgg)
            {
                // 极早期胚胎 (<14%) 仍使用微光胚点
                float fSize = Mathf.Lerp(10f, 20f, Mathf.Clamp01(pregProg / 0.14f)) * (1f + 0.04f * pulse);
                Vector2 fCenter = Pt(imgRect, 0.472f, 0.445f);
                GUI.color = new Color(1.0f, 0.86f, 0.50f, 0.30f + 0.20f * pulse);
                GUI.DrawTexture(new Rect(fCenter.x - fSize * 0.8f, fCenter.y - fSize * 0.8f, fSize * 1.6f, fSize * 1.6f), AnatomyXRayTextures.SoftGlow);
                if (!compact && babyCount > 1)
                    UiFlowLayout.DrawPill(new Rect(fCenter.x + fSize * 0.5f, fCenter.y - fSize * 0.5f, 30f, 15f), $"×{babyCount}", UiFlowLayout.DetailGold);
            }

            // 处女膜指示条（优先使用真实 Overlay_Hymen.png，同步 rjw-sexperience）
            var anat = pawn.GetAnatomyComp();
            if (anat?.HasIntactHymen() == true)
            {
                Vector2 hy = Pt(imgRect, 0.515f, 0.708f);
                if (AnatomyXRayTextures.DetailHymen != null)
                {
                    GUI.color = new Color(1f, 1f, 1f, 0.92f);
                    GUI.DrawTexture(new Rect(hy.x - 10f, hy.y - 5f, 20f, 10f), AnatomyXRayTextures.DetailHymen);
                }
                else
                {
                    Widgets.DrawBoxSolid(new Rect(hy.x - 8f, hy.y - 1.5f, 16f, 3f), ColHymen);
                }
            }

            // 寄生虫孢子（优先使用真实 Overlay_Parasite.png，Gonadz）
            XRayOverlayRegistry.DrawSlotOverlays(
                imgRect, pawn, XRayOverlaySlot.WombOvum, false, mSnap.IsOvulating ? 1f : 0f, false, Mathf.Max(1, mSnap.EggStack));
            XRayOverlayRegistry.DrawSlotOverlays(
                imgRect, pawn, XRayOverlaySlot.WombDevice, false, HasImplantedIUD(pawn) ? 1f : 0f, false);

            int parasites = GonadzCompat.CountWombOrGonadParasites(pawn);
            bool parLegReplaced = XRayOverlayRegistry.DrawSlotOverlays(
                imgRect, pawn, XRayOverlaySlot.WombParasite, false, parasites > 0 ? 1f : 0f, false, Mathf.Max(1, parasites));
            if (!parLegReplaced && parasites > 0)
            {
                float pp = 0.72f + 0.28f * Mathf.Sin(Time.realtimeSinceStartup * 4.5f);
                int dots = Mathf.Min(4, parasites);
                for (int i = 0; i < dots; i++)
                {
                    Vector2 sp = Pt(imgRect, 0.475f + (i - (dots - 1) * 0.5f) * 0.025f, 0.44f + (i % 2 == 0 ? -0.02f : 0.02f));
                    if (AnatomyXRayTextures.DetailParasite != null)
                    {
                        GUI.color = new Color(1f, 1f, 1f, pp);
                        GUI.DrawTexture(new Rect(sp.x - 9f, sp.y - 9f, 18f, 18f), AnatomyXRayTextures.DetailParasite);
                    }
                    else
                    {
                        GUI.color = new Color(0.92f, 0.14f, 0.18f, pp);
                        GUI.DrawTexture(new Rect(sp.x - 5f, sp.y - 5f, 10f, 10f), AnatomyXRayTextures.SoftGlow);
                    }
                }
            }
        }
        else
        {
            // 男性结扎夹（精确定位输精管中段）
            if (GenitalStateSync.IsVasectomized(pawn) && AnatomyXRayTextures.ClampRing != null)
            {
                Vector2 vc = Pt(imgRect, 0.335f, 0.565f);
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(vc.x - 10f, vc.y - 10f, 20f, 20f), AnatomyXRayTextures.ClampRing);
            }
        }

        // 5) 全套骨盆设备轮廓（导尿管管壁+Foley球囊 / 肛塞与肛门震动棒 / 阴道塞与阴道震动棒 / 吸精泵与吸阴泵 + 导尿共存分流）
        DrawPelvicDevices(imgRect, pawn, showMale, hasRealCatheterArt: (!showMale && fResolved == FemalePelvisState.Catheter) || (showMale && mResolved == MalePelvisState.Catheter));
        XRayOverlayRegistry.DrawSlotOverlays(imgRect, pawn, XRayOverlaySlot.BladderDevice, showMale, hasCath ? 1f : 0f, false);
        XRayOverlayRegistry.DrawSlotOverlays(imgRect, pawn, XRayOverlaySlot.RectumDevice, showMale, FluidInfusionUtility.IsChamberSealed(pawn, FluidInfusionChamber.Anus) ? 1f : 0f, false);

        // 6) 三腔室动态液体流入/流出特效（输尿管滴尿、导尿双向流、阴道/肛门灌入与排空、经期出血、吸精/吸阴泵抽流）
        DrawPelvicFlowEffects(imgRect, bladderBox, uterusBox, rectumBox, pawn, snap, mSnap, showMale);

        // 7) 实时性交射精束叠加（序列帧底图已完成零穿模抽插；此处仅叠加射精光流与宫颈喷射）
        if (hasLiveSex)
            DrawLiveIntercourseAndEjaculation(imgRect, uterusBox, vaginaCanalBox, pawn, sexState, showMale, compact);

        // 8) 乳胶同化腔壁微光
        float uAssim = LatexAssimilationSystem.GetPortAssimilationProgress(pawn, UnifiedBodyPort.Urethra);
        float gAssim = LatexAssimilationSystem.GetPortAssimilationProgress(pawn, UnifiedBodyPort.Genitals);
        float aAssim = LatexAssimilationSystem.GetPortAssimilationProgress(pawn, UnifiedBodyPort.Anus);
        if (uAssim > 0.05f) { GUI.color = new Color(ColLatexGlow.r, ColLatexGlow.g, ColLatexGlow.b, uAssim * 0.24f); GUI.DrawTexture(bladderBox, AnatomyXRayTextures.SoftGlow); }
        if (!showMale && gAssim > 0.05f) { GUI.color = new Color(ColLatexGlow.r, ColLatexGlow.g, ColLatexGlow.b, gAssim * 0.24f); GUI.DrawTexture(uterusBox, AnatomyXRayTextures.SoftGlow); }
        if (aAssim > 0.05f) { GUI.color = new Color(ColLatexGlow.r, ColLatexGlow.g, ColLatexGlow.b, aAssim * 0.24f); GUI.DrawTexture(rectumBox, AnatomyXRayTextures.SoftGlow); }
        GUI.color = Color.white;
    }

    static void DrawPelvicDevices(Rect imgRect, Pawn pawn, bool showMale, bool hasRealCatheterArt = false, bool skipVaginalVibrator = false, bool skipCatheterDroplets = false)
    {
        float t = Time.realtimeSinceStartup;
        bool hasAnalVib = false, hasVagVib = false;
        var worn = pawn?.apparel?.WornApparel;
        if (worn != null)
        {
            for (int i = 0; i < worn.Count; i++)
            {
                Apparel ap = worn[i];
                if (ap == null) continue;
                if (ap.TryGetComp<Comp_VibratorPhysiology>() is { props: CompProperties_VibratorPhysiology vpp })
                {
                    if (vpp.plugAnus) hasAnalVib = true;
                    if (vpp.lubricationBoost > 0f && !vpp.plugAnus) hasVagVib = true;
                }
            }
        }

        IsGenitalPumpActive(pawn, showMale, out bool hasCumPump, out bool hasVagPump, out bool pumpAutoActive);
        bool hasCatheter = CatheterUtility.TryGetActiveCatheter(pawn, out bool vOpen, out bool cLocked, out _, out BagHangPosition activeHang);

        // A) 阴道塞 / 阴道震动棒（沿真实阴道 26° 倾角贴合）
        if (!showMale)
        {
            bool hasVagPlug = FluidInfusionUtility.HasVaginalPlug(pawn);
            if (!skipVaginalVibrator && hasVagVib && AnatomyXRayTextures.DeviceVibrator != null)
            {
                Vector2 vp = Pt(imgRect, 0.528f, 0.678f);
                float jx = Mathf.Sin(t * 42f) * 1.1f;
                float jy = Mathf.Cos(t * 36f) * 0.8f;
                Vector2 piv = new(vp.x + jx, vp.y + jy);
                float vw = imgRect.width * 0.044f, vh = imgRect.height * 0.145f;
                DrawRotatedTexture(new Rect(piv.x - vw * 0.5f, piv.y - vh * 0.55f, vw, vh), piv, 26f, AnatomyXRayTextures.DeviceVibrator, Color.white);
                DrawVibRipple(piv, t, new Color(1f, 0.55f, 0.85f, 0.65f));
            }
            else if (hasVagPlug && (AnatomyXRayTextures.DeviceVaginalPlug ?? AnatomyXRayTextures.DeviceAnalPlug) is { } vpTex)
            {
                Vector2 vp = Pt(imgRect, 0.530f, 0.688f);
                float vw = imgRect.width * 0.046f, vh = imgRect.height * 0.095f;
                DrawRotatedTexture(new Rect(vp.x - vw * 0.5f, vp.y - vh * 0.62f, vw, vh), vp, 26f, vpTex, Color.white);
            }
        }

        // B) 肛塞 / 肛门震动棒（沿真实肛管 14° 倾角贴合）
        bool analPlugged = FluidInfusionUtility.IsChamberSealed(pawn, FluidInfusionChamber.Anus)
            || (PluggedHediffUtil.Def != null && pawn.health?.hediffSet?.HasHediff(PluggedHediffUtil.Def) == true);
        if (hasAnalVib && AnatomyXRayTextures.DeviceVibrator != null)
        {
            Vector2 ap = showMale ? Pt(imgRect, 0.578f, 0.652f) : Pt(imgRect, 0.595f, 0.686f);
            float jx = Mathf.Sin(t * 40f + 1.2f) * 1.1f;
            float jy = Mathf.Cos(t * 34f + 0.7f) * 0.8f;
            Vector2 piv = new(ap.x + jx, ap.y + jy);
            float aw = imgRect.width * 0.042f, ah = imgRect.height * 0.135f;
            DrawRotatedTexture(new Rect(piv.x - aw * 0.5f, piv.y - ah * 0.58f, aw, ah), piv, 14f, AnatomyXRayTextures.DeviceVibrator, new Color(0.92f, 0.80f, 1.00f, 0.96f));
            DrawVibRipple(piv, t + 0.4f, new Color(0.76f, 0.52f, 1.00f, 0.65f));
        }
        else if (analPlugged && AnatomyXRayTextures.DeviceAnalPlug != null)
        {
            Vector2 ap = showMale ? Pt(imgRect, 0.578f, 0.660f) : Pt(imgRect, 0.595f, 0.695f);
            float aw = imgRect.width * 0.048f, ah = imgRect.height * 0.098f;
            DrawRotatedTexture(new Rect(ap.x - aw * 0.5f, ap.y - ah * 0.62f, aw, ah), ap, 14f, AnatomyXRayTextures.DeviceAnalPlug, Color.white);
        }

        // C) 吸精泵（男性套筒）& 吸阴泵（女性负压钟罩），与导尿管自动共存分流
        if (showMale && hasCumPump)
        {
            Rect sleeveRect = SubRect(imgRect, 0.210f, 0.560f, 0.370f, 0.720f);
            float vac = pumpAutoActive ? (1f + 0.03f * Mathf.Sin(t * 5.8f)) : 1f;
            if (vac != 1f) sleeveRect = sleeveRect.ExpandedBy(sleeveRect.height * (vac - 1f) * 0.4f);
            GUI.color = pumpAutoActive ? new Color(0.84f, 0.96f, 1.00f, 0.96f) : new Color(0.76f, 0.86f, 0.94f, 0.68f);
            Texture2D sTex = AnatomyXRayTextures.DeviceCumPumpSleeve;
            if (sTex != null) GUI.DrawTexture(sleeveRect, sTex);
            if (pumpAutoActive)
                DrawVibRipple(Pt(imgRect, 0.285f, 0.640f), t * 0.8f, new Color(0.45f, 0.88f, 1.00f, 0.48f));
        }
        else if (!showMale && hasVagPump)
        {
            float cupShiftU = hasCatheter ? 0.018f : 0f;
            Vector2 vp = Pt(imgRect, 0.502f + cupShiftU, 0.785f);
            float cw = imgRect.width * 0.115f, ch = imgRect.height * 0.135f;
            float vac = pumpAutoActive ? (1f + 0.04f * Mathf.Sin(t * 5.6f)) : 1f;
            Texture2D vTex = AnatomyXRayTextures.DeviceVaginaPumpCup;
            Color col = pumpAutoActive ? new Color(0.84f, 0.96f, 1.00f, 0.96f) : new Color(0.76f, 0.86f, 0.94f, 0.68f);
            DrawRotatedTexture(new Rect(vp.x - cw * 0.5f * vac, vp.y - ch * 0.5f * vac, cw * vac, ch * vac), vp, 15f, vTex, col);
            if (pumpAutoActive)
                DrawVibRipple(vp, t * 0.8f, new Color(0.45f, 0.88f, 1.00f, 0.48f));
            // 导尿管共存时绘制前侧密封旁路环
            if (hasCatheter && AnatomyXRayTextures.ClampRing != null)
            {
                Vector2 bp = Pt(imgRect, 0.405f, 0.775f);
                GUI.color = new Color(0.32f, 0.90f, 1.00f, 0.92f);
                GUI.DrawTexture(new Rect(bp.x - 6f, bp.y - 6f, 12f, 12f), AnatomyXRayTextures.ClampRing);
            }
        }

        // D) 导尿管管壁 + 膀胱颈 Foley 固定水囊 + 流动液滴（与吸精泵/吸阴泵同轴穿行或前侧旁路）
        if (hasCatheter)
        {
            Vector2 p0 = showMale ? Pt(imgRect, 0.475f, 0.495f) : Pt(imgRect, 0.435f, 0.645f);
            Vector2 p1 = showMale ? Pt(imgRect, 0.455f, 0.640f) : Pt(imgRect, 0.425f, 0.715f);
            Vector2 p2 = showMale
                ? Pt(imgRect, hasCumPump ? 0.200f : 0.280f, 0.640f)
                : Pt(imgRect, 0.405f, 0.775f);
            if (!hasRealCatheterArt)
            {
                Color tubeCol = cLocked ? new Color(0.98f, 0.36f, 0.36f, 0.78f) : new Color(0.32f, 0.90f, 1.00f, 0.76f);
                DrawCatheterTubePath(p0, p1, p2, tubeCol, 12);

                if (showMale && hasCumPump)
                {
                    // 同轴穿过吸精泵远端密封垫向外延伸一小段
                    Vector2 extEnd = Pt(imgRect, 0.145f, 0.640f);
                    DrawCatheterTubePath(p2, Vector2.Lerp(p2, extEnd, 0.5f), extEnd, tubeCol, 6);
                    if (AnatomyXRayTextures.ClampRing != null)
                    {
                        GUI.color = new Color(0.32f, 0.90f, 1.00f, 0.92f);
                        GUI.DrawTexture(new Rect(p2.x - 6f, p2.y - 6f, 12f, 12f), AnatomyXRayTextures.ClampRing);
                    }
                }
                else if (!showMale && hasVagPump)
                {
                    // 女性前侧尿道旁路避让吸阴泵杯口
                    Vector2 extEnd = Pt(imgRect, 0.372f, 0.855f);
                    DrawCatheterTubePath(p2, Vector2.Lerp(p2, extEnd, 0.5f), extEnd, tubeCol, 6);
                }

                if (AnatomyXRayTextures.DeviceFoleyBalloon != null)
                {
                    float bs = Mathf.Clamp(imgRect.width * 0.036f, 12f, 20f);
                    GUI.color = cLocked ? new Color(1.00f, 0.55f, 0.55f, 0.92f) : Color.white;
                    GUI.DrawTexture(new Rect(p0.x - bs * 0.5f, p0.y - bs * 0.5f, bs, bs), AnatomyXRayTextures.DeviceFoleyBalloon);
                }
            }
            if (!skipCatheterDroplets && vOpen && activeHang != BagHangPosition.None)
            {
                bool reverse = activeHang == BagHangPosition.HighInfuse;
                DrawAnimatedDropletsAlongPath(p0, p1, p2, showMale ? 4 : 3, 1.15f, ColCatheter, reverse);
            }
        }
        GUI.color = Color.white;
    }

    static void DrawCatheterTubePath(Vector2 p0, Vector2 p1, Vector2 p2, Color col, int segs)
    {
        Color old = GUI.color;
        GUI.color = col;
        Vector2 prev = p0;
        for (int i = 1; i <= segs; i++)
        {
            float u = i / (float)segs;
            float inv = 1f - u;
            Vector2 cur = inv * inv * p0 + 2f * inv * u * p1 + u * u * p2;
            Widgets.DrawLine(prev, cur, col, 3.2f);
            prev = cur;
        }
        GUI.color = old;
    }

    static void DrawVibRipple(Vector2 center, float t, Color col)
    {
        if (AnatomyXRayTextures.RippleRing == null) return;
        float rp = Mathf.Repeat(t * 2.1f, 1f);
        float rs = Mathf.Lerp(14f, 34f, rp);
        GUI.color = new Color(col.r, col.g, col.b, (1f - rp) * col.a);
        GUI.DrawTexture(new Rect(center.x - rs * 0.5f, center.y - rs * 0.5f, rs, rs), AnatomyXRayTextures.RippleRing);
    }

    static void DrawRotatedTexture(Rect dst, Vector2 pivot, float angleDeg, Texture2D tex, Color col)
    {
        if (tex == null) return;
        Matrix4x4 prevMatrix = GUI.matrix;
        Color prevColor = GUI.color;
        try
        {
            GUI.matrix = prevMatrix
                * Matrix4x4.Translate(new Vector3(pivot.x, pivot.y, 0f))
                * Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, angleDeg))
                * Matrix4x4.Translate(new Vector3(-pivot.x, -pivot.y, 0f));
            GUI.color = col;
            GUI.DrawTexture(dst, tex);
        }
        finally
        {
            GUI.matrix = prevMatrix;
            GUI.color = prevColor;
        }
    }

    static void DrawLiveIntercourseAndEjaculation(
        Rect imgRect,
        Rect uterusBox,
        Rect vaginaCanalBox,
        Pawn pawn,
        LiveSexXRayState st,
        bool showMale,
        bool compact)
    {
        float t = Time.realtimeSinceStartup;
        Color ejacCol = new(0.98f, 0.99f, 0.95f, 0.95f);

        // 男性视角：射精时沿前列腺→尿道球部→阴茎海绵体尿道→尿道口喷射脉冲精液
        if (showMale)
        {
            if (!st.EjacActive) return;
            Vector2 p0 = Pt(imgRect, 0.490f, 0.525f);
            Vector2 p1 = Pt(imgRect, 0.450f, 0.640f);
            Vector2 p2 = Pt(imgRect, 0.250f, 0.640f);
            float spd = 1.6f + st.EjacSpurtPulse01 * 1.4f;
            int count = Mathf.Clamp(3 + Mathf.RoundToInt(st.LastEjacMl / 25f), 3, 7);
            DrawFlowStream(p0, p1, p2, count, spd, ejacCol, 6.5f + st.EjacSpurtPulse01 * 2.5f, reverse: false, withImpactRipple: true);
            // 尿道口外喷射扇形精液束
            Vector2 out1 = Pt(imgRect, 0.165f, 0.625f);
            Vector2 out2 = Pt(imgRect, 0.110f, 0.655f);
            DrawFlowStream(p2, out1, out2, count, spd * 1.2f, ejacCol, 6.0f + st.EjacSpurtPulse01 * 2.0f, reverse: false, withImpactRipple: false);
            return;
        }

        // 女性视角：绝不硬贴几何假阴茎造成穿模；当 F6/F7/F8 真实底图就绪时底图本身即含张开阴道+阴茎，此处仅叠加内部射精束与宫颈喷射
        if (!st.IsVaginal || !st.EjacActive) return;

        Vector2 tip = Pt(imgRect, 0.545f, 0.565f);
        if (st.UsedCondom)
        {
            float bulbS = Mathf.Lerp(14f, 24f, st.EjacFillBlend01) * (1f + 0.14f * st.EjacSpurtPulse01);
            GUI.color = new Color(0.88f, 0.96f, 1.00f, 0.55f);
            GUI.DrawTexture(new Rect(tip.x - bulbS * 0.5f, tip.y - bulbS * 0.5f, bulbS, bulbS), AnatomyXRayTextures.DeviceFoleyBalloon ?? AnatomyXRayTextures.SoftGlow);
            GUI.color = new Color(1.00f, 1.00f, 0.96f, 0.72f);
            GUI.DrawTexture(new Rect(tip.x - bulbS * 0.34f, tip.y - bulbS * 0.34f, bulbS * 0.68f, bulbS * 0.68f), AnatomyXRayTextures.SoftGlow);
            GUI.color = Color.white;
            return;
        }

        // 无避孕套：宫颈口扇形射精束 + 子宫/穹窿液面冲击波纹（零穿模）
        float spdU = 1.8f + st.EjacSpurtPulse01 * 1.6f;
        int droplets = Mathf.Clamp(3 + Mathf.RoundToInt(st.LastEjacMl / 22f), 3, 8);
        Vector2 cervix = Pt(imgRect, 0.515f, 0.525f);
        Vector2 uterusTop = new(uterusBox.center.x, Mathf.Lerp(uterusBox.yMax - 6f, uterusBox.y + 10f, Mathf.Clamp01(0.45f + st.LastEjacMl / 120f)));
        float dropSz = Mathf.Lerp(5.5f, 8.8f, Mathf.Clamp01(st.LastEjacMl / 100f)) + st.EjacSpurtPulse01 * 2.0f;
        DrawFlowStream(tip, cervix, uterusTop, droplets, spdU * 1.05f, ejacCol, dropSz, reverse: false, withImpactRipple: true);

        if (AnatomyXRayTextures.SoftGlow != null)
        {
            float gs = 26f + 22f * st.EjacSpurtPulse01;
            GUI.color = new Color(1f, 0.99f, 0.92f, 0.28f + 0.32f * st.EjacSpurtPulse01);
            GUI.DrawTexture(new Rect(tip.x - gs * 0.5f, tip.y - gs * 0.5f, gs, gs), AnatomyXRayTextures.SoftGlow);
        }
        GUI.color = Color.white;
    }

    static void DrawPelvicFlowEffects(
        Rect imgRect,
        Rect bladderBox,
        Rect uterusBox,
        Rect rectumBox,
        Pawn pawn,
        FluidAccessSnapshot snap,
        MenstruationCompat.MenstruationVisualSnapshot mSnap,
        bool showMale)
    {
        if (pawn == null) return;
        string jobName = pawn.CurJobDef?.defName ?? "";
        bool isToiletJob = jobName.IndexOf("Toilet", StringComparison.OrdinalIgnoreCase) >= 0
            || jobName.IndexOf("Urinat", StringComparison.OrdinalIgnoreCase) >= 0
            || jobName.IndexOf("Deflat", StringComparison.OrdinalIgnoreCase) >= 0
            || jobName.IndexOf("UseLatrine", StringComparison.OrdinalIgnoreCase) >= 0;
        bool isSexJob = jobName.IndexOf("Sex", StringComparison.OrdinalIgnoreCase) >= 0
            || jobName.IndexOf("Lovin", StringComparison.OrdinalIgnoreCase) >= 0
            || jobName.IndexOf("FuckMachine", StringComparison.OrdinalIgnoreCase) >= 0;
        bool isAnalJob = isSexJob && jobName.IndexOf("Anal", StringComparison.OrdinalIgnoreCase) >= 0;
        bool isExtractJob = jobName.IndexOf("Extract", StringComparison.OrdinalIgnoreCase) >= 0
            || jobName.IndexOf("Pump", StringComparison.OrdinalIgnoreCase) >= 0;

        bool hasCath = CatheterUtility.TryGetActiveCatheter(pawn, out bool vOpen, out _, out _, out BagHangPosition hang);
        bool cathHigh = hasCath && vOpen && hang == BagHangPosition.HighInfuse;
        bool cathLow = hasCath && vOpen && hang == BagHangPosition.LowDrain;

        // 1) 膀胱：输尿管自然滴尿流入 + 尿道双向流
        float bOcc = snap?.BladderChamber?.OccupiedMl ?? 0f;
        float bCap = Mathf.Max(1f, snap?.BladderChamber?.CapacityMl ?? 1000f);
        sbyte bDir = SampleFlow(pawn, 2, bOcc, out float bInt);
        float dbhNeed = DubsBadHygieneCompat.GetBladderNeed01(pawn);
        Color bCol = ResolveTopChamberColor(snap?.BladderChamber, UiFlowLayout.FluidUrineColor);

        if ((bDir > 0 && !cathHigh) || (dbhNeed > 0.005f && dbhNeed < 0.995f && !cathLow && !isToiletJob))
        {
            Vector2 uStart = showMale ? Pt(imgRect, 0.490f, 0.402f) : Pt(imgRect, 0.445f, 0.522f);
            float surfY = Mathf.Clamp(bladderBox.yMax - bladderBox.height * Mathf.Clamp01(bOcc / bCap), bladderBox.y + 4f, bladderBox.yMax - 4f);
            Vector2 uEnd = new(uStart.x - 4f, surfY);
            float spd = bDir > 0 ? Mathf.Lerp(0.9f, 1.6f, bInt) : 0.48f;
            float a = bDir > 0 ? 0.92f : 0.48f;
            DrawFlowStream(uStart, Vector2.Lerp(uStart, uEnd, 0.5f), uEnd, 2, spd, new Color(UiFlowLayout.FluidUrineColor.r, UiFlowLayout.FluidUrineColor.g, UiFlowLayout.FluidUrineColor.b, a), 5.5f, reverse: false, withImpactRipple: bDir > 0);
        }
        if (cathHigh || (bDir > 0 && !cathLow))
        {
            Vector2 p0 = showMale ? Pt(imgRect, 0.475f, 0.495f) : Pt(imgRect, 0.435f, 0.645f);
            Vector2 p1 = showMale ? Pt(imgRect, 0.455f, 0.640f) : Pt(imgRect, 0.425f, 0.715f);
            Vector2 p2 = showMale ? Pt(imgRect, 0.280f, 0.640f) : Pt(imgRect, 0.405f, 0.775f);
            if (cathHigh) DrawFlowStream(p0, p1, p2, 3, 1.35f, bCol, 6.5f, reverse: true, withImpactRipple: true);
        }
        else if (cathLow || bDir < 0 || isToiletJob)
        {
            Vector2 p0 = showMale ? Pt(imgRect, 0.475f, 0.495f) : Pt(imgRect, 0.435f, 0.645f);
            Vector2 p1 = showMale ? Pt(imgRect, 0.455f, 0.640f) : Pt(imgRect, 0.425f, 0.715f);
            Vector2 p2 = showMale ? Pt(imgRect, 0.280f, 0.640f) : Pt(imgRect, 0.405f, 0.775f);
            DrawFlowStream(p0, p1, p2, 3, bDir < 0 ? 1.45f : 1.05f, bCol, 6.5f, reverse: false, withImpactRipple: true);
        }

        // 2) 子宫 + 阴道（女性）：灌入上行 / 经血与排空下行
        if (!showMale)
        {
            float wOcc = snap?.WombChamber?.OccupiedMl ?? 0f;
            float wCap = Mathf.Max(1f, snap?.WombChamber?.CapacityMl ?? 100f);
            sbyte wDir = SampleFlow(pawn, 3, wOcc, out float wInt);
            Color wCol = ResolveTopChamberColor(snap?.WombChamber, mSnap.IsBleeding ? ColMenstrualBlood : UiFlowLayout.FluidCumColor);
            Vector2 vEntry = Pt(imgRect, 0.505f, 0.785f);
            Vector2 vMid = Pt(imgRect, 0.522f, 0.585f);
            Vector2 vTop = Pt(imgRect, 0.478f, 0.460f);

            bool vagPlug = FluidInfusionUtility.HasVaginalPlug(pawn);
            bool vagPumpOn = IsGenitalPumpActive(pawn, showMale: false, out _, out bool hasVagPumpActive, out bool vAuto) && hasVagPumpActive && vAuto;
            if (wDir > 0 || (isSexJob && !isAnalJob))
            {
                float spd = wDir > 0 ? Mathf.Lerp(1.0f, 1.75f, wInt) : 1.25f;
                DrawFlowStream(vEntry, vMid, vTop, 3, spd, wCol, 7f, reverse: false, withImpactRipple: true);
            }
            else if (wDir < 0 || mSnap.IsBleeding || vagPumpOn || isExtractJob || (wOcc / wCap > 0.30f && !vagPlug))
            {
                Color outCol = mSnap.IsBleeding ? ColMenstrualBlood : wCol;
                float spd = wDir < 0 ? Mathf.Lerp(0.95f, 1.65f, wInt) : (mSnap.IsBleeding ? 0.65f : 0.85f);
                DrawFlowStream(vTop, vMid, vEntry, mSnap.IsBleeding ? 2 : 3, spd, outCol, 6.5f, reverse: false, withImpactRipple: true);
                if (vagPumpOn)
                {
                    bool hasCathF = CatheterUtility.TryGetActiveCatheter(pawn, out _, out _, out _, out _);
                    Vector2 cupOut = Pt(imgRect, 0.502f + (hasCathF ? 0.018f : 0f), 0.785f);
                    Vector2 stemEnd = Pt(imgRect, 0.530f + (hasCathF ? 0.018f : 0f), 0.865f);
                    DrawFlowStream(cupOut, Vector2.Lerp(cupOut, stemEnd, 0.5f), stemEnd, 3, 1.35f, wCol, 6.0f, reverse: false, withImpactRipple: true);
                }
            }
        }
        else
        {
            // 男性吸精泵抽吸精液至腹侧排液管
            if (IsGenitalPumpActive(pawn, showMale: true, out bool hasCumPumpActive, out _, out bool cAuto) && hasCumPumpActive && cAuto)
            {
                Vector2 glans = Pt(imgRect, 0.255f, 0.640f);
                Vector2 ventDrain = Pt(imgRect, 0.285f, 0.735f);
                DrawFlowStream(glans, new Vector2(glans.x - 10f, ventDrain.y - 12f), ventDrain, 3, 1.45f, UiFlowLayout.FluidCumColor, 6.5f, reverse: false, withImpactRipple: true);
            }
        }

        // 3) 直肠 + 肛门：灌入上行 / 泄精排空下行
        float rOcc = snap?.RectumChamber?.OccupiedMl ?? 0f;
        float rCap = Mathf.Max(1f, snap?.RectumChamber?.CapacityMl ?? 500f);
        sbyte rDir = SampleFlow(pawn, 4, rOcc, out float rInt);
        Color rCol = ResolveTopChamberColor(snap?.RectumChamber, UiFlowLayout.FluidCumColor);
        Vector2 aEntry = showMale ? Pt(imgRect, 0.578f, 0.700f) : Pt(imgRect, 0.598f, 0.745f);
        Vector2 aMid = showMale ? Pt(imgRect, 0.605f, 0.550f) : Pt(imgRect, 0.618f, 0.595f);
        Vector2 aTop = showMale ? Pt(imgRect, 0.618f, 0.425f) : Pt(imgRect, 0.635f, 0.460f);
        bool analPlugged = FluidInfusionUtility.IsChamberSealed(pawn, FluidInfusionChamber.Anus)
            || (PluggedHediffUtil.Def != null && pawn.health?.hediffSet?.HasHediff(PluggedHediffUtil.Def) == true);

        if (rDir > 0 || isAnalJob)
        {
            float spd = rDir > 0 ? Mathf.Lerp(1.0f, 1.75f, rInt) : 1.25f;
            DrawFlowStream(aEntry, aMid, aTop, 3, spd, rCol, 7f, reverse: false, withImpactRipple: true);
        }
        else if (rDir < 0 || isToiletJob || (rOcc / rCap > 0.30f && !analPlugged))
        {
            float spd = rDir < 0 ? Mathf.Lerp(0.95f, 1.65f, rInt) : 0.85f;
            DrawFlowStream(aTop, aMid, aEntry, 3, spd, rCol, 6.5f, reverse: false, withImpactRipple: true);
        }
    }

    static Color ResolveTopChamberColor(ChamberVm vm, Color fallback)
    {
        if (vm?.Segments != null && vm.Segments.Count > 0)
            return vm.Segments[vm.Segments.Count - 1].Color;
        return fallback;
    }

    static void DrawFlowStream(Vector2 p0, Vector2 p1, Vector2 p2, int count, float speed, Color col, float dropletSize, bool reverse, bool withImpactRipple)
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
            GUI.DrawTexture(new Rect(pos.x - dropletSize * 0.5f, pos.y - dropletSize * 0.6f, dropletSize, dropletSize * 1.2f), AnatomyXRayTextures.Droplet);
        }
        if (withImpactRipple && AnatomyXRayTextures.RippleRing != null)
        {
            Vector2 dst = reverse ? p0 : p2;
            float rp = Mathf.Repeat(now * 0.9f, 1f);
            float rs = Mathf.Lerp(8f, 22f, rp);
            GUI.color = new Color(col.r, col.g, col.b, (1f - rp) * 0.52f);
            GUI.DrawTexture(new Rect(dst.x - rs * 0.5f, dst.y - rs * 0.5f, rs, rs), AnatomyXRayTextures.RippleRing);
        }
        GUI.color = old;
    }

    static void DrawPelvicSidebar(
        Rect card,
        Pawn pawn,
        Pawn actor,
        FluidAccessSnapshot snap,
        MenstruationCompat.MenstruationVisualSnapshot mSnap,
        bool showMale)
    {
        UiFlowLayout.DrawBox(card, UiFlowLayout.ColPanelBg, ColCardBorder);
        float x = card.x + 8f;
        float w = card.width - 16f;
        float y = card.y + 8f;
        float maxY = card.yMax - 6f;

        // 膀胱
        float bStartY = y;
        var bVm = snap?.BladderChamber;
        float bOcc = bVm?.OccupiedMl ?? 0f;
        float bCap = Mathf.Max(1f, bVm?.CapacityMl ?? 1000f);
        Rect bBarRect = new(x, y, w, 18f);
        DrawChamberSidebarBar(bBarRect, bVm, "MilkCum.FluidAccessChamberBladder".Translate(), bOcc, bCap, UiFlowLayout.FluidUrineColor, PeekFlowDirection(pawn, 2));
        y += 20f;
        DrawChamberDonorBreakdown(ref y, x, w, maxY, bVm);
        Text.Font = GameFont.Tiny;
        GUI.color = UiFlowLayout.DetailKey;
        var anat = pawn.GetAnatomyComp();
        float uCoeff = (anat != null && anat.HasActiveNodes && anat.GetActiveUrethraFlowCoeff() > 0.01f) ? anat.GetActiveUrethraFlowCoeff() : 1f;
        if (y + 16f <= maxY)
            Widgets.Label(new Rect(x, y, w, 16f), (showMale ? "MilkCum.XRayUrethraMale" : "MilkCum.XRayUrethraFemale").Translate(uCoeff.ToString("0.0#")));
        y += 20f;
        if (Event.current != null && Event.current.type == EventType.MouseDown && Event.current.button == 1
            && Mouse.IsOver(new Rect(card.x, bStartY, card.width, y - bStartY)))
        {
            Event.current.Use();
            NiceHealthTabQuickMenu.OpenForPort(pawn, UnifiedBodyPort.Urethra, actor, fromXRay: true);
        }

        // 子宫 / 月经 / 妊娠
        float wStartY = y;
        float preg = 0f;
        bool isEgg = false;
        if (!showMale && snap?.ShowGenitalsVagina == true)
        {
            var wVm = snap.WombChamber;
            float wOcc = wVm?.OccupiedMl ?? 0f;
            float wCap = Mathf.Max(1f, wVm?.CapacityMl ?? 100f);
            DrawChamberSidebarBar(new Rect(x, y, w, 18f), wVm, "MilkCum.FluidAccessChamberWomb".Translate(), wOcc, wCap, UiFlowLayout.FluidGirlCumColor, PeekFlowDirection(pawn, 3));
            y += 20f;
            DrawChamberDonorBreakdown(ref y, x, w, maxY, wVm);

            if (mSnap.Available && y + 16f <= maxY)
            {
                GUI.color = mSnap.IsBleeding ? UiFlowLayout.DetailRed : (mSnap.IsOvulating ? UiFlowLayout.DetailGold : UiFlowLayout.DetailText);
                string ovSuffix = (mSnap.IsOvulating || mSnap.EggStack > 0) ? $" · ×{Mathf.Max(1, mSnap.EggStack)}" : "";
                Widgets.Label(new Rect(x, y, w, 16f), $"{mSnap.StageLabel}{ovSuffix} · {mSnap.TotalCumMl:0.#}/{mSnap.CumCapacityMl:0} mL");
                y += 17f;

                if (y + 12f <= maxY)
                {
                    Rect bar = new(x, y, w, 9f);
                    Widgets.DrawBoxSolid(bar, new Color(0.10f, 0.12f, 0.16f, 0.92f));
                    Widgets.DrawBoxSolid(new Rect(bar.x, bar.y, bar.width * 0.18f, bar.height), new Color(0.76f, 0.18f, 0.24f, 0.85f));
                    Widgets.DrawBoxSolid(new Rect(bar.x + bar.width * 0.18f, bar.y, bar.width * 0.32f, bar.height), new Color(0.92f, 0.56f, 0.68f, 0.72f));
                    Widgets.DrawBoxSolid(new Rect(bar.x + bar.width * 0.50f, bar.y, bar.width * 0.12f, bar.height), new Color(0.98f, 0.82f, 0.30f, 0.92f));
                    Widgets.DrawBoxSolid(new Rect(bar.x + bar.width * 0.62f, bar.y, bar.width * 0.38f, bar.height), new Color(0.62f, 0.50f, 0.84f, 0.78f));
                    float cursor01 = XRayOverlayMatchMath.ComputeCycleTimelinePos01(mSnap.StageName, mSnap.StageProgress01);
                    float cx = bar.x + Mathf.Clamp(bar.width * cursor01, 1f, bar.width - 1f);
                    Widgets.DrawBoxSolid(new Rect(cx - 1f, bar.y - 1f, 2f, bar.height + 2f), Color.white);
                    if (Mouse.IsOver(bar))
                    {
                        TipSb.Clear();
                        TipSb.Append($"{mSnap.StageLabel} · {mSnap.StageProgress01:P0}");
                        if (mSnap.CurStageIntervalTicks > 0 && mSnap.CurStageIntervalTicks > mSnap.CurStageTicks)
                        {
                            float remDays = (mSnap.CurStageIntervalTicks - mSnap.CurStageTicks) / 60000f;
                            TipSb.Append($" ({remDays:0.0}d)");
                        }
                        if (!string.IsNullOrEmpty(mSnap.StageDesc)) TipSb.AppendLine().Append(mSnap.StageDesc);
                        if (mSnap.OvulationChance > 0f) TipSb.AppendLine().Append($"排卵率: {mSnap.OvulationChance:P0}");
                        if (mSnap.ImplantChance > 0f) TipSb.AppendLine().Append($"着床率: {mSnap.ImplantChance:P0}");
                        if (mSnap.FertilityChance > 0f) TipSb.AppendLine().Append($"受孕率: {mSnap.FertilityChance:P0}");
                        if (mSnap.FertileCumMl > 0.05f) TipSb.AppendLine().Append($"活性精液: {mSnap.FertileCumMl:0.#} mL");
                        if (mSnap.EggStack > 0) TipSb.AppendLine().Append($"卵子数: {mSnap.EggStack} · 活性 {mSnap.EggHealth:P0}");
                        TooltipHandler.TipRegion(bar, TipSb.ToString());
                    }
                    y += 12f;
                }

                if (y + 16f <= maxY)
                {
                    float px = x;
                    if (mSnap.IsDangerDay && px + 44f <= x + w)
                    {
                        UiFlowLayout.DrawPill(new Rect(px, y, 42f, 14f), "易孕期", UiFlowLayout.DetailGold);
                        px += 45f;
                    }
                    if (mSnap.IsEggFertilizing && px + 44f <= x + w)
                    {
                        UiFlowLayout.DrawPill(new Rect(px, y, 42f, 14f), "受精中", UiFlowLayout.DetailGreen);
                        px += 45f;
                    }
                    if (mSnap.DoCleanWomb && px + 44f <= x + w)
                    {
                        UiFlowLayout.DrawPill(new Rect(px, y, 42f, 14f), "待清洗", UiFlowLayout.DetailBlue);
                        px += 45f;
                    }
                    if (mSnap.FertileCumMl > 0.1f && px + 56f <= x + w)
                    {
                        UiFlowLayout.DrawPill(new Rect(px, y, Mathf.Min(x + w - px, 66f), 14f), $"活精{mSnap.FertileCumMl:0.#}", UiFlowLayout.FluidCumColor);
                        px += 69f;
                    }
                    if (px > x) y += 16f;
                }
                if (!string.IsNullOrEmpty(mSnap.FertilizingInfo) && y + 15f <= maxY)
                {
                    GUI.color = UiFlowLayout.DetailGold;
                    Widgets.Label(new Rect(x, y, w, 15f), mSnap.FertilizingInfo);
                    y += 15f;
                }
                if (mSnap.CumsInfoLines != null)
                {
                    for (int i = 0; i < mSnap.CumsInfoLines.Count && i < 3 && y + 14f <= maxY; i++)
                    {
                        GUI.color = UiFlowLayout.DetailKey;
                        Widgets.Label(new Rect(x, y, w, 14f), mSnap.CumsInfoLines[i]);
                        y += 14f;
                    }
                }
            }
            if (HasImplantedIUD(pawn) && y + 17f <= maxY)
            {
                UiFlowLayout.DrawPill(new Rect(x, y, Mathf.Min(w, 96f), 15f), GetIudDef().LabelCap.ToString(), UiFlowLayout.DetailBlue);
                y += 18f;
            }
            preg = GetPregnancyDetails(pawn, out int babies, out isEgg, out string speciesLbl, out string fatherLbl);
            bool isWombInf = isEgg || (wCap > 0.01f && wOcc / wCap >= 0.35f) || wOcc >= 120f;
            if (preg > 0.005f && y + 16f <= maxY)
            {
                string pregLbl;
                if (isEgg)
                    pregLbl = $"Egg {preg:P0}";
                else if (preg < 0.03f)
                    pregLbl = $"孕第 1 周 · {preg:P0}";
                else if (preg < 0.06f)
                    pregLbl = $"孕第 2 周 · {preg:P0}";
                else if (preg < 0.09f)
                    pregLbl = $"孕第 3 周 · {preg:P0}";
                else if (preg < 0.14f)
                    pregLbl = $"孕第 1 个月 · {preg:P0}";
                else
                {
                    int month = Mathf.Clamp(2 + Mathf.FloorToInt(((preg - 0.14f) / 0.86f) * 9f), 2, 10);
                    pregLbl = $"第 {month} 个月 · {preg:P0}";
                }
                GUI.color = isEgg ? UiFlowLayout.DetailGreen : UiFlowLayout.DetailGold;
                Widgets.Label(new Rect(x, y, w, 16f), pregLbl + (babies > 1 ? $" ×{babies}" : ""));
                y += 16f;
                if (!string.IsNullOrEmpty(fatherLbl) && y + 15f <= maxY)
                {
                    GUI.color = UiFlowLayout.DetailKey;
                    string meta = string.IsNullOrEmpty(speciesLbl) ? $"父:{fatherLbl}" : $"{speciesLbl} · 父:{fatherLbl}";
                    Widgets.Label(new Rect(x, y, w, 15f), meta);
                    y += 15f;
                }
                else if (!string.IsNullOrEmpty(speciesLbl) && y + 15f <= maxY)
                {
                    GUI.color = UiFlowLayout.DetailKey;
                    Widgets.Label(new Rect(x, y, w, 15f), speciesLbl);
                    y += 15f;
                }
            }
            if (mSnap.Available && (mSnap.BirthHumanCount > 0 || mSnap.BirthAnimalCount > 0 || mSnap.BirthEggCount > 0) && y + 15f <= maxY)
            {
                GUI.color = UiFlowLayout.DetailKey;
                Widgets.Label(new Rect(x, y, w, 15f), "MilkCum.XRayBirthHistory".Translate(mSnap.BirthHumanCount, mSnap.BirthAnimalCount, mSnap.BirthEggCount));
                y += 15f;
            }
            if (isWombInf && y + 18f <= maxY)
            {
                UiFlowLayout.DrawPill(new Rect(x, y, 64f, 15f), "子宫撑大", UiFlowLayout.DetailOrange);
                y += 18f;
            }
            if (SexXRayStateTracker.TryGetLiveState(pawn, out LiveSexXRayState sexSide) && y + 16f <= maxY)
            {
                string actLbl = sexSide.IsMachine ? "榨精机运行中" : (sexSide.IsAnal ? "肛交中" : (sexSide.IsVaginal ? "阴道性交中" : null));
                if (!string.IsNullOrEmpty(actLbl))
                {
                    UiFlowLayout.DrawPill(new Rect(x, y, w, 15f), actLbl + (sexSide.UsedCondom ? " · 套" : ""), UiFlowLayout.DetailPurple);
                    y += 17f;
                }
                if (sexSide.EjacActive && y + 17f <= maxY)
                {
                    UiFlowLayout.DrawPill(new Rect(x, y, w, 16f), $"射精中 +{sexSide.LastEjacMl:0.#} mL", UiFlowLayout.DetailGold);
                    y += 18f;
                }
                else if (sexSide.SessionCumMl > 0.1f && y + 16f <= maxY)
                {
                    GUI.color = UiFlowLayout.DetailGold;
                    Widgets.Label(new Rect(x, y, w, 16f), $"累计 +{sexSide.SessionCumMl:0.#} mL");
                    y += 17f;
                }
            }
            if (anat?.HasIntactHymen() == true && y + 16f <= maxY)
            {
                GUI.color = ColHymen;
                Widgets.Label(new Rect(x, y, w, 16f), "MilkCum.XRayHymenIntact".Translate());
                y += 17f;
            }
            int par = GonadzCompat.CountWombOrGonadParasites(pawn);
            if (par > 0 && y + 16f <= maxY)
            {
                GUI.color = UiFlowLayout.DetailRed;
                Widgets.Label(new Rect(x, y, w, 16f), "MilkCum.XRayParasiteCount".Translate(par));
                y += 17f;
            }
            y += 4f;
        }

        // 男性睾丸活力 / 结扎
        if ((showMale || snap?.ShowGenitalsSemen == true) && y + 20f <= maxY)
        {
            bool vas = GenitalStateSync.IsVasectomized(pawn);
            float vit = Mathf.Clamp01(GenitalStateSync.ComputeSpermVitality(pawn));
            UiFlowLayout.DrawMiniBar(new Rect(x, y, w, 18f), vit, vas ? UiFlowLayout.DetailRed : UiFlowLayout.DetailBlue,
                "", vas ? "MilkCum.XRayVasectomized".Translate().ToString() : "MilkCum.XRaySpermVitality".Translate(vit.ToStringPercent()).ToString());
            y += 22f;
        }
        if (y > wStartY + 1f && Event.current != null && Event.current.type == EventType.MouseDown && Event.current.button == 1
            && Mouse.IsOver(new Rect(card.x, wStartY, card.width, y - wStartY)))
        {
            Event.current.Use();
            NiceHealthTabQuickMenu.OpenForPort(pawn, UnifiedBodyPort.Genitals, actor, fromXRay: true);
        }

        // 直肠（吸收原 NHT-RJW-Genitalia 肛门窗口读数）
        float rStartY = y;
        var rVm = snap?.RectumChamber;
        float rOcc = rVm?.OccupiedMl ?? 0f;
        float rCap = Mathf.Max(1f, rVm?.CapacityMl ?? 500f);
        if (y + 18f <= maxY)
        {
            DrawChamberSidebarBar(new Rect(x, y, w, 18f), rVm, "MilkCum.FluidAccessChamberAnusCum".Translate(), rOcc, rCap, UiFlowLayout.DetailPurple, PeekFlowDirection(pawn, 4));
            y += 20f;
            DrawChamberDonorBreakdown(ref y, x, w, maxY, rVm);
        }

        if (y + 15f <= maxY)
        {
            string anusLbl = TryGetAnusPartSummary(pawn);
            if (!string.IsNullOrEmpty(anusLbl))
            {
                GUI.color = UiFlowLayout.DetailKey;
                Widgets.Label(new Rect(x, y, w, 15f), anusLbl);
                y += 15f;
            }
        }

        if (FluidInfusionUtility.IsChamberSealed(pawn, FluidInfusionChamber.Anus) && y + 16f <= maxY)
        {
            GUI.color = UiFlowLayout.DetailGold;
            Widgets.Label(new Rect(x, y, w, 16f), "MilkCum.XRayAnalPlugged".Translate());
            y += 17f;
        }
        if (y > rStartY + 1f && Event.current != null && Event.current.type == EventType.MouseDown && Event.current.button == 1
            && Mouse.IsOver(new Rect(card.x, rStartY, card.width, y - rStartY)))
        {
            Event.current.Use();
            NiceHealthTabQuickMenu.OpenForPort(pawn, UnifiedBodyPort.Anus, actor, fromXRay: true);
        }

        XRayOverlayRegistry.CollectSidebarBadges(pawn, showMale, preg, isEgg, CustomBadgeScratch);
        for (int i = 0; i < CustomBadgeScratch.Count && y + 18f <= maxY; i++)
        {
            UiFlowLayout.DrawPill(new Rect(x, y, w, 15f), CustomBadgeScratch[i].label, CustomBadgeScratch[i].color);
            y += 18f;
        }
        GUI.color = Color.white;
    }

    static void DrawChamberLumen(Rect box, ChamberVm vm, float phase, float fillScale = 1f)
    {
        Widgets.DrawBoxSolid(box, AnatomyXRayTextures.ColCavityVoid);
        if (vm != null && vm.CapacityMl > 0.01f && vm.OccupiedMl > 0.05f)
            DrawMultiFluidWaveFill(box, vm.Segments, Mathf.Clamp01(vm.OccupiedMl / vm.CapacityMl) * Mathf.Clamp01(fillScale), phase);
        if (AnatomyXRayTextures.CavityInnerAo != null)
        {
            Color prev = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTexture(box, AnatomyXRayTextures.CavityInnerAo);
            GUI.color = prev;
        }
    }

    static float GetPregnancyDetails(Pawn pawn, out int babyCount, out bool isEgg, out string speciesLabel, out string fatherLabel)
    {
        babyCount = 0;
        isEgg = false;
        speciesLabel = null;
        fatherLabel = null;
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
                speciesLabel = hp.Mother?.def?.label ?? pawn.def?.label;
                fatherLabel = hp.Father?.LabelShort;
            }
            else if (h is Hediff_BasePregnancy bp && bp.Severity > max)
            {
                max = bp.Severity;
                babyCount = Mathf.Max(1, bp.babies?.Count ?? 1);
                isEgg = false;
                speciesLabel = bp.babies != null && bp.babies.Count > 0 ? bp.babies[0]?.def?.label : pawn.def?.label;
                fatherLabel = bp.is_parent_known ? bp.father?.LabelShort : null;
            }
            else if (h is Hediff_InsectEgg egg)
            {
                float p = Mathf.Clamp01(egg.GestationProgress);
                if (p > max) { max = p; babyCount = Mathf.Max(1, babyCount + 1); isEgg = true; speciesLabel = egg.LabelCap; }
            }
        }
        return Mathf.Clamp01(max);
    }

    static float GetPregnancyInfo(Pawn pawn, out int babyCount, out bool isEgg)
        => GetPregnancyDetails(pawn, out babyCount, out isEgg, out _, out _);

    static string TryGetAnusPartSummary(Pawn pawn)
    {
        var list = pawn?.health?.hediffSet?.hediffs;
        if (list == null) return null;
        for (int i = 0; i < list.Count; i++)
        {
            Hediff h = list[i];
            if (h?.def == null) continue;
            bool isAnus = false;
            try { isAnus = Genital_Helper.is_anus(h); } catch { }
            if (isAnus)
                return h.LabelCap.ToString();
        }
        return null;
    }

    static bool IsBreastPumpActive(Pawn pawn, bool missingBreast, bool missingNipple, bool lactating)
    {
        if (missingBreast || missingNipple || !lactating) return false;
        var portable = Comp_PortableBreastPump.GetWornBreastPump(pawn)?.TryGetComp<Comp_PortableBreastPump>();
        if (portable != null && portable.AutoPump) return true;
        var nano = NanoBodysuitUtility.GetWornComp(pawn);
        return nano != null && nano.BreastPumpMode != NanoPumpMode.Off && !nano.OpenBreasts;
    }

    static bool DrawLockAwareFooterButton(
        Rect rect,
        Pawn pawn,
        UnifiedBodyPort port,
        string label,
        UiBtnTone unlockedTone,
        Action onUnlockedClick)
    {
        bool locked = BodyPortResolver.IsPortLocked(pawn, port);
        if (locked)
        {
            string holders = BodyPortResolver.ResolveLockKeyholderDisplay(pawn, port);
            string tip = "MilkCum.XRayMenuLockedNeedUnlock".Translate(holders);
            TooltipHandler.TipRegion(rect, tip);
            if (UiFlowLayout.DrawButton(rect, "🔒 " + label, UiBtnTone.Base))
            {
                Messages.Message(tip, pawn, MessageTypeDefOf.RejectInput, false);
            }
            return false;
        }
        if (UiFlowLayout.DrawButton(rect, label, unlockedTone))
        {
            onUnlockedClick?.Invoke();
            return true;
        }
        return false;
    }

    static void DrawMammaryFooter(Rect footer, Pawn pawn, Pawn actor, FluidAccessSnapshot snap, ref bool snapDirty)
    {
        _ = actor;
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
                float pw = Mathf.Max(88f, Text.CalcSize(pumpBtn).x + 22f);
                rx -= pw;
                if (DrawLockAwareFooterButton(
                        new Rect(rx, rowY, pw, 22f),
                        pawn,
                        UnifiedBodyPort.Breasts,
                        pumpBtn,
                        nano.BreastPumpMode != NanoPumpMode.Off ? UiBtnTone.Active : UiBtnTone.Base,
                        () =>
                        {
                            nano.SetBreastPumpMode(nextMode, byKeyholder: true);
                            Window_ProducerRestrictions.NotifyStateChanged(pawn);
                        }))
                {
                    snapDirty = true;
                }
                rx -= 6f;

                bool nextOpen = !nano.OpenBreasts;
                string openBtn = (nextOpen ? "MilkCum.NhtMenuOpenBreasts" : "MilkCum.NhtMenuCloseBreasts").Translate();
                float ow = Mathf.Max(74f, Text.CalcSize(openBtn).x + 22f);
                rx -= ow;
                if (DrawLockAwareFooterButton(
                        new Rect(rx, rowY, ow, 22f),
                        pawn,
                        UnifiedBodyPort.Breasts,
                        openBtn,
                        nano.OpenBreasts ? UiBtnTone.Active : UiBtnTone.Base,
                        () =>
                        {
                            nano.SetOpening(breasts: nextOpen, byKeyholder: true);
                            Window_ProducerRestrictions.NotifyStateChanged(pawn);
                        }))
                {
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
                    float w = Mathf.Max(80f, Text.CalcSize(lbl).x + 22f);
                    rx -= w;
                    if (DrawLockAwareFooterButton(
                            new Rect(rx, rowY, w, 22f),
                            pawn,
                            UnifiedBodyPort.Breasts,
                            lbl,
                            pc.AutoPump ? UiBtnTone.Active : UiBtnTone.Base,
                            () =>
                            {
                                pc.SetAutoPump(nextOn, byKeyholder: true);
                                Window_ProducerRestrictions.NotifyStateChanged(pawn);
                            }))
                    {
                        snapDirty = true;
                    }
                }
            }
        }
        finally { GUI.color = prevColor; Text.Font = prevFont; Text.Anchor = prevAnchor; }
    }

    static void DrawPelvicFooter(Rect footer, Pawn pawn, Pawn actor, FluidAccessSnapshot snap, MenstruationCompat.MenstruationVisualSnapshot mSnap, ref bool snapDirty)
    {
        _ = actor;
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
            Widgets.Label(new Rect(footer.x + 8f, footer.y + 4f, footer.width - 16f, 20f), line + " · " + "MilkCum.XRayRightClickHint".Translate());

            float rowY = footer.y + 27f;
            float rx = footer.xMax - 8f;
            if (mSnap.Available)
            {
                string winLbl = "MilkCum.XRayMenstruationWindowBtn".Translate();
                float ww = Mathf.Max(54f, Text.CalcSize(winLbl).x + 14f);
                rx -= ww;
                if (UiFlowLayout.DrawButton(new Rect(rx, rowY, ww, 22f), winLbl, UiBtnTone.Purple))
                    MenstruationCompat.TryToggleWombWindow(pawn);
                rx -= 6f;

                string washLbl = (mSnap.DoCleanWomb ? "MilkCum.XRayCleanWombOff" : "MilkCum.XRayCleanWombOn").Translate();
                float sw = Mathf.Max(54f, Text.CalcSize(washLbl).x + 22f);
                rx -= sw;
                if (DrawLockAwareFooterButton(
                        new Rect(rx, rowY, sw, 22f),
                        pawn,
                        UnifiedBodyPort.Genitals,
                        washLbl,
                        mSnap.DoCleanWomb ? UiBtnTone.Active : UiBtnTone.Base,
                        () =>
                        {
                            MenstruationCompat.TryToggleCleanWomb(pawn);
                            Window_ProducerRestrictions.NotifyStateChanged(pawn);
                        }))
                {
                    snapDirty = true;
                }
                rx -= 6f;
            }
            if (CatheterLinkUtility.TryGetActiveLink(pawn, out Pawn footerLinkPartner) && footerLinkPartner != null)
            {
                string fmLbl = CatheterLinkUtility.FlowModeLabel(pawn, footerLinkPartner);
                float fw = Mathf.Max(88f, Text.CalcSize(fmLbl).x + 22f);
                rx -= fw;
                if (DrawLockAwareFooterButton(
                        new Rect(rx, rowY, fw, 22f),
                        pawn,
                        UnifiedBodyPort.Urethra,
                        fmLbl,
                        UiBtnTone.Purple,
                        () =>
                        {
                            CatheterLinkUtility.CycleFlowMode(pawn, footerLinkPartner);
                            Window_ProducerRestrictions.NotifyStateChanged(pawn);
                        }))
                {
                    snapDirty = true;
                }
                rx -= 6f;
            }
            if (CatheterUtility.TryGetActiveCatheter(pawn, out bool vOpen, out _, out Thing bag, out BagHangPosition hang))
            {
                if (bag != null)
                {
                    BagHangPosition nextHang = hang == BagHangPosition.HighInfuse ? BagHangPosition.LowDrain : BagHangPosition.HighInfuse;
                    string hLab = "MilkCum.NhtMenuCatheterHang".Translate(Comp_Catheter.HangLabel(nextHang));
                    float hw = Mathf.Max(82f, Text.CalcSize(hLab).x + 22f);
                    rx -= hw;
                    if (DrawLockAwareFooterButton(
                            new Rect(rx, rowY, hw, 22f),
                            pawn,
                            UnifiedBodyPort.Urethra,
                            hLab,
                            UiBtnTone.Active,
                            () =>
                            {
                                CatheterUtility.TrySetHang(pawn, nextHang, byKeyholder: true);
                                Window_ProducerRestrictions.NotifyStateChanged(pawn);
                            }))
                    {
                        snapDirty = true;
                    }
                    rx -= 6f;
                }
                bool nextValve = !vOpen;
                string vLab = (nextValve ? "MilkCum.NhtMenuCatheterOpen" : "MilkCum.NhtMenuCatheterClose").Translate();
                float vw = Mathf.Max(78f, Text.CalcSize(vLab).x + 22f);
                rx -= vw;
                if (DrawLockAwareFooterButton(
                        new Rect(rx, rowY, vw, 22f),
                        pawn,
                        UnifiedBodyPort.Urethra,
                        vLab,
                        vOpen ? UiBtnTone.Active : UiBtnTone.Base,
                        () =>
                        {
                            CatheterUtility.TrySetValve(pawn, nextValve, byKeyholder: true);
                            Window_ProducerRestrictions.NotifyStateChanged(pawn);
                        }))
                {
                    snapDirty = true;
                }
                rx -= 6f;
            }
            Comp_NanoBodysuit nano = snap?.Nano;
            if (nano != null && nano.BodyForm != NanoBodyForm.None)
            {
                rx = TryAddOpeningButton(rx, rowY, pawn, nano, NanoOpeningFlags.Anus, nano.OpenAnus, UnifiedBodyPort.Anus, "MilkCum.NhtMenuOpenAnus", "MilkCum.NhtMenuCloseAnus", ref snapDirty);
                rx = TryAddOpeningButton(rx, rowY, pawn, nano, NanoOpeningFlags.Genitals, nano.OpenGenitals, UnifiedBodyPort.Genitals, "MilkCum.NhtMenuOpenGenitals", "MilkCum.NhtMenuCloseGenitals", ref snapDirty);
                TryAddOpeningButton(rx, rowY, pawn, nano, NanoOpeningFlags.Urethra, nano.OpenUrethra, UnifiedBodyPort.Urethra, "MilkCum.NhtMenuOpenUrethra", "MilkCum.NhtMenuCloseUrethra", ref snapDirty);
            }
        }
        finally { GUI.color = prevColor; Text.Font = prevFont; Text.Anchor = prevAnchor; }
    }

    static float TryAddOpeningButton(float rx, float rowY, Pawn pawn, Comp_NanoBodysuit nano, NanoOpeningFlags flag, bool isOpen, UnifiedBodyPort port, string openKey, string closeKey, ref bool snapDirty)
    {
        if (!nano.HasOpeningCapability(flag)) return rx;
        bool nextOpen = !isOpen;
        string lbl = (nextOpen ? openKey : closeKey).Translate();
        float w = Mathf.Max(70f, Text.CalcSize(lbl).x + 22f);
        rx -= w;
        if (DrawLockAwareFooterButton(
                new Rect(rx, rowY, w, 22f),
                pawn,
                port,
                lbl,
                isOpen ? UiBtnTone.Active : UiBtnTone.Base,
                () =>
                {
                    if (flag == NanoOpeningFlags.Anus) nano.SetOpening(anus: nextOpen, byKeyholder: true);
                    else if (flag == NanoOpeningFlags.Genitals) nano.SetOpening(genitals: nextOpen, byKeyholder: true);
                    else if (flag == NanoOpeningFlags.Urethra) nano.SetOpening(urethra: nextOpen, byKeyholder: true);
                    Window_ProducerRestrictions.NotifyStateChanged(pawn);
                }))
        {
            snapDirty = true;
        }
        return rx - 6f;
    }

    static Rect SubRect(Rect r, float u0, float v0, float u1, float v1)
        => new(r.x + r.width * u0, r.y + r.height * v0, r.width * (u1 - u0), r.height * (v1 - v0));

    static Vector2 Pt(Rect r, float u, float v)
        => new(r.x + r.width * u, r.y + r.height * v);

    static void DrawChamberSidebarBar(Rect r, ChamberVm vm, string title, float occMl, float capMl, Color fallbackCol, sbyte flowDir = 0)
    {
        string arrow = flowDir > 0 ? " ▲" : (flowDir < 0 ? " ▼" : "");
        string center = $"{title} {occMl:0}/{capMl:0}{arrow}";
        if (vm?.Segments != null && vm.Segments.Count > 0)
            UiFlowLayout.DrawSegmentedBar(r, vm.Segments, center);
        else
            UiFlowLayout.DrawMiniBar(r, capMl > 0.01f ? occMl / capMl : 0f, fallbackCol, title, $"{occMl:0}/{capMl:0}");

        if (vm?.Segments != null && vm.Segments.Count > 0 && Mouse.IsOver(r))
        {
            TipSb.Clear();
            TipSb.Append(title).Append($": {occMl:0.#} / {capMl:0} mL");
            for (int i = vm.Segments.Count - 1; i >= 0; i--)
            {
                FluidSegmentVm seg = vm.Segments[i];
                string kindLbl = FluidSegmentKindLabel(seg);
                string who = FluidSegmentDonorLabel(seg);
                float ml = Mathf.Clamp01(seg.Fraction) * capMl;
                TipSb.AppendLine().Append($"• {kindLbl} ({who}) · {ml:0.#} mL · {seg.DensityGPerMl:0.000} g/mL");
            }
            TooltipHandler.TipRegion(r, TipSb.ToString());
        }
    }

    static string FluidSegmentKindLabel(FluidSegmentVm seg)
    {
        return seg.IsBlood ? "经血" : seg.Kind switch
        {
            InfusedFluidKind.Urine => "尿液",
            InfusedFluidKind.Milk => "乳汁",
            InfusedFluidKind.Cum => "精液",
            InfusedFluidKind.GirlCum => "潮吹液",
            InfusedFluidKind.LivingLatex => "活性乳胶",
            _ => seg.Kind.ToString(),
        };
    }

    static string FluidSegmentDonorLabel(FluidSegmentVm seg)
        => seg.IsSelf ? "自己" : (string.IsNullOrEmpty(seg.SourceLabel) ? "他人" : seg.SourceLabel);

    static void DrawChamberDonorBreakdown(ref float y, float x, float w, float maxY, ChamberVm vm)
    {
        if (vm?.Segments == null || vm.Segments.Count == 0 || vm.OccupiedMl <= 0.5f || y + 14f > maxY)
            return;

        float capMl = Mathf.Max(1f, vm.CapacityMl);
        DonorBreakdownScratch.Clear();
        for (int i = 0; i < vm.Segments.Count; i++)
        {
            FluidSegmentVm seg = vm.Segments[i];
            float ml = Mathf.Clamp01(seg.Fraction) * capMl;
            if (ml < 0.05f) continue;
            string lbl = $"{FluidSegmentDonorLabel(seg)}·{FluidSegmentKindLabel(seg)}";
            int found = -1;
            for (int j = 0; j < DonorBreakdownScratch.Count; j++)
            {
                if (string.Equals(DonorBreakdownScratch[j].label, lbl, StringComparison.Ordinal))
                {
                    found = j;
                    break;
                }
            }
            if (found >= 0)
            {
                var cur = DonorBreakdownScratch[found];
                DonorBreakdownScratch[found] = (cur.color, cur.label, cur.ml + ml);
            }
            else
            {
                DonorBreakdownScratch.Add((seg.Color, lbl, ml));
            }
        }
        if (DonorBreakdownScratch.Count == 0) return;

        DonorBreakdownScratch.Sort(static (a, b) => b.ml.CompareTo(a.ml));
        int showCount = Mathf.Min(3, DonorBreakdownScratch.Count);
        Text.Font = GameFont.Tiny;
        Text.Anchor = TextAnchor.MiddleLeft;
        for (int i = 0; i < showCount && y + 14f <= maxY; i++)
        {
            var entry = DonorBreakdownScratch[i];
            Widgets.DrawBoxSolid(new Rect(x + 2f, y + 4f, 6f, 6f), entry.color);
            GUI.color = UiFlowLayout.DetailText;
            Widgets.Label(new Rect(x + 11f, y, w - 11f, 14f), $"{entry.label} {entry.ml:0.#}mL");
            y += 14f;
        }
        if (DonorBreakdownScratch.Count > showCount && y + 13f <= maxY)
        {
            GUI.color = UiFlowLayout.DetailKey;
            Widgets.Label(new Rect(x + 11f, y, w - 11f, 13f), $"… +{DonorBreakdownScratch.Count - showCount}");
            y += 13f;
        }
        GUI.color = Color.white;
    }

    static void DrawMammaryRealisticMilk(Rect glandBox, bool isLeft, float stretchFill01, float hindmilkRatio, Color milkTint)
    {
        if (stretchFill01 <= 0.002f) return;
        float visFill = Mathf.Max(stretchFill01, 0.025f);
        bool customTint = Mathf.Abs(milkTint.r - 1f) + Mathf.Abs(milkTint.g - 1f) + Mathf.Abs(milkTint.b - 1f) > 0.15f;
        Color hindTint = customTint ? Color.Lerp(ColHindmilk, milkTint, 0.35f) : new Color(0.92f, 0.80f, 0.50f, 0.88f);
        Color foreTint = customTint ? Color.Lerp(ColForemilk, milkTint, 0.45f) : new Color(0.95f, 0.96f, 0.94f, 0.84f);

        // 1) 腺泡与输乳管整体温润奶油体积弥散光（充盈时从腺泡中心向乳头自然渗透）
        if (AnatomyXRayTextures.SoftGlow != null)
        {
            Color old = GUI.color;
            GUI.color = new Color(hindTint.r, hindTint.g, hindTint.b, Mathf.Lerp(0.10f, 0.34f, visFill));
            GUI.DrawTexture(glandBox.ExpandedBy(4f), AnatomyXRayTextures.SoftGlow);
            float tipX = isLeft ? glandBox.xMax - glandBox.width * 0.14f : glandBox.x + glandBox.width * 0.14f;
            float tipY = glandBox.y + glandBox.height * 0.54f;
            GUI.color = new Color(0.98f, 0.96f, 0.88f, Mathf.Lerp(0.08f, 0.38f, visFill));
            GUI.DrawTexture(new Rect(tipX - 28f, tipY - 26f, 56f, 52f), AnatomyXRayTextures.SoftGlow);
            GUI.color = old;
        }

        // 2) 体积感前后奶柔雾分层（底部暖金浓后奶 + 上层珍珠白前奶，交界处软羽化无硬线）
        float totalH = glandBox.height * Mathf.Clamp01(visFill);
        float yTop = glandBox.yMax - totalH;
        float hindFrac = Mathf.Clamp(hindmilkRatio, 0f, 1f);
        float hindH = totalH * hindFrac;
        float ySplit = glandBox.yMax - hindH;

        if (hindH > 0.6f)
        {
            DrawTexturedFluidBand(glandBox, glandBox.yMax, ySplit, InfusedFluidKind.Milk, hindTint,
                phaseOffset: isLeft ? 1.7f : 0f, isTopSurface: (totalH - hindH) <= 0.6f, isInterface: false, isBlood: false, isSelf: false);
        }
        if (totalH - hindH > 0.6f)
        {
            DrawTexturedFluidBand(glandBox, ySplit, yTop, InfusedFluidKind.Milk, foreTint,
                phaseOffset: (isLeft ? 1.7f : 0f) + 1.3f, isTopSurface: true, isInterface: hindH > 0.6f, isBlood: false, isSelf: true);
        }

        // 前后奶交界柔雾过渡带（消除水平硬分界）
        if (hindH > 3f && (totalH - hindH) > 3f && AnatomyXRayTextures.SoftGlow != null)
        {
            Color old = GUI.color;
            Color blend = Color.Lerp(hindTint, foreTint, 0.52f);
            blend.a = 0.42f;
            GUI.color = blend;
            GUI.DrawTexture(new Rect(glandBox.x - 4f, ySplit - 9f, glandBox.width + 8f, 18f), AnatomyXRayTextures.SoftGlow);
            GUI.color = old;
        }

        if (AnatomyXRayTextures.CavityInnerAo != null)
        {
            Color old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.72f);
            GUI.DrawTexture(glandBox, AnatomyXRayTextures.CavityInnerAo);
            GUI.color = old;
        }
    }

    static void DrawMultiFluidWaveFill(Rect cavity, IReadOnlyList<FluidSegmentVm> segments, float totalFill01, float phaseOffset)
    {
        if (segments == null || segments.Count == 0) return;

        float sumFrac = 0f;
        for (int s = 0; s < segments.Count; s++) sumFrac += Mathf.Max(0f, segments[s].Fraction);
        if (sumFrac <= 1e-4f) return;

        // 严格按物理容量比例缩放（0% 空，50% 半满，100% 满额，溢出按比例归一化），并支持射精爆发期平滑上涌
        float fill01 = Mathf.Clamp01(totalFill01 >= 0f ? totalFill01 : sumFrac);
        float scale = fill01 / sumFrac;
        float curBottom = cavity.yMax;
        for (int s = 0; s < segments.Count; s++)
        {
            FluidSegmentVm seg = segments[s];
            float h = Mathf.Max(0f, seg.Fraction) * scale * cavity.height;
            if (h <= 0.5f) continue;
            float segTop = s == segments.Count - 1
                ? Mathf.Max(cavity.y, cavity.yMax - fill01 * cavity.height)
                : Mathf.Max(cavity.y, curBottom - h);
            bool isTop = (s == segments.Count - 1);
            bool isInterface = (s > 0);
            DrawTexturedFluidBand(cavity, curBottom, segTop, seg.Kind, seg.Color,
                phaseOffset + s * 1.15f, isTopSurface: isTop, isInterface: isInterface, isBlood: seg.IsBlood, isSelf: seg.IsSelf);
            curBottom = segTop;
            if (curBottom <= cavity.y + 0.5f) break;
        }
    }

    static void DrawTexturedFluidBand(
        Rect cavity,
        float yBottom,
        float yTop,
        InfusedFluidKind kind,
        Color baseTint,
        float phaseOffset,
        bool isTopSurface,
        bool isInterface,
        bool isBlood,
        bool isSelf)
    {
        float bandH = yBottom - yTop;
        if (bandH <= 0.4f) return;

        Texture2D tex;
        float speed, waveAmp, scrollU, scrollV, uvTileX, uvTileY;
        Color tint;
        Color meniscusCol;
        if (isBlood)
        {
            tex = AnatomyXRayTextures.FluidTexBlood;
            speed = 1.15f; waveAmp = 1.7f; scrollU = 0.03f; scrollV = -0.04f; uvTileX = 1.10f; uvTileY = 1.10f;
            tint = new Color(1f, 0.96f, 0.96f, 0.92f);
            meniscusCol = new Color(0.95f, 0.42f, 0.44f, 0.78f);
        }
        else switch (kind)
        {
            case InfusedFluidKind.Urine:
                tex = AnatomyXRayTextures.FluidTexUrine;
                speed = 2.4f; waveAmp = 2.5f; scrollU = 0.07f; scrollV = -0.09f; uvTileX = 1.20f; uvTileY = 1.20f;
                tint = isSelf ? new Color(1f, 0.98f, 0.92f, 0.88f) : Color.Lerp(new Color(1f, 0.98f, 0.92f, 0.88f), baseTint, 0.36f);
                meniscusCol = new Color(0.98f, 0.94f, 0.74f, 0.82f);
                break;
            case InfusedFluidKind.Milk:
                tex = AnatomyXRayTextures.FluidTexMilk;
                speed = 1.65f; waveAmp = 2.0f; scrollU = 0.04f; scrollV = -0.035f; uvTileX = 1.08f; uvTileY = 1.08f;
                tint = isSelf ? baseTint : Color.Lerp(Color.white, baseTint, 0.38f);
                meniscusCol = new Color(0.98f, 0.97f, 0.92f, 0.84f);
                break;
            case InfusedFluidKind.Cum:
                tex = AnatomyXRayTextures.FluidTexCum;
                speed = 1.10f; waveAmp = 1.9f; scrollU = 0.025f; scrollV = -0.030f; uvTileX = 1.05f; uvTileY = 1.15f;
                tint = Color.Lerp(new Color(0.98f, 0.99f, 1.00f, 0.90f), baseTint, isSelf ? 0.16f : 0.30f);
                meniscusCol = new Color(0.96f, 0.98f, 0.98f, 0.88f);
                break;
            case InfusedFluidKind.GirlCum:
                tex = AnatomyXRayTextures.FluidTexGirlCum;
                speed = 2.65f; waveAmp = 2.3f; scrollU = 0.09f; scrollV = -0.08f; uvTileX = 1.25f; uvTileY = 1.25f;
                tint = new Color(1f, 0.98f, 1f, 0.76f);
                meniscusCol = new Color(0.96f, 0.92f, 0.99f, 0.78f);
                break;
            case InfusedFluidKind.LivingLatex:
                tex = AnatomyXRayTextures.FluidTexLatex;
                speed = 0.88f; waveAmp = 1.5f; scrollU = 0.035f; scrollV = -0.025f; uvTileX = 1.00f; uvTileY = 1.00f;
                tint = new Color(1f, 1f, 1f, 0.94f);
                meniscusCol = new Color(0.90f, 0.80f, 0.99f, 0.90f);
                break;
            default:
                tex = AnatomyXRayTextures.FluidTexMilk;
                speed = 1.6f; waveAmp = 2.0f; scrollU = 0.04f; scrollV = -0.035f; uvTileX = 1.08f; uvTileY = 1.08f;
                tint = baseTint;
                meniscusCol = new Color(0.96f, 0.96f, 0.98f, 0.82f);
                break;
        }

        const int cols = 40;
        float colW = cavity.width / cols;
        float t = Time.realtimeSinceStartup;
        float amp = Mathf.Min(waveAmp, cavity.height * 0.026f);
        float capillaryMax = Mathf.Min(4.5f, cavity.height * 0.045f);
        float shadowH = Mathf.Clamp(cavity.height * 0.085f, 7f, 11f);
        float sheenH = Mathf.Clamp(cavity.height * 0.070f, 6f, 10f);

        Color old = GUI.color;
        for (int i = 0; i < cols; i++)
        {
            float normX = (i + 0.5f) / cols;
            float x = cavity.x + i * colW;
            float w = colW + 0.65f;
            float dualWave = (isTopSurface || isInterface)
                ? (0.68f * Mathf.Sin(t * speed + i * 0.26f + phaseOffset)
                   + 0.32f * Mathf.Sin(t * speed * 1.67f - i * 0.43f + phaseOffset * 1.4f))
                    * (isTopSurface ? amp : amp * 0.48f)
                : 0f;
            // 毛细作用：贴近左右器官内壁液面微微上翘，呈现真实 3D 弯月面弧度
            float capillary = isTopSurface ? Mathf.Pow(Mathf.Abs(normX * 2f - 1f), 3.2f) * capillaryMax : 0f;
            float top = Mathf.Clamp(yTop + dualWave - capillary, cavity.y, yBottom);
            float h = yBottom - top;
            if (h <= 0.4f) continue;

            Rect dst = new(x, top, w, h + 0.4f);
            if (tex != null)
            {
                float u0 = (i / (float)cols) * uvTileX + t * scrollU;
                float uW = (1f / cols) * uvTileX;
                float vFrac = h / Mathf.Max(1f, cavity.height);
                float v0 = t * scrollV;
                float vH = vFrac * uvTileY;
                GUI.color = tint;
                GUI.DrawTextureWithTexCoords(dst, tex, new Rect(u0, v0, uW, vH));

                // 反向缓慢视差暗流层，营造丝绸般流动的体积液体内部层次
                Color swirlCol = new(tint.r, tint.g, tint.b, tint.a * 0.34f);
                GUI.color = swirlCol;
                float u1 = (i / (float)cols) * (uvTileX * 0.85f) - t * scrollU * 0.65f + 0.37f;
                float uW1 = (1f / cols) * (uvTileX * 0.85f);
                float v1 = t * scrollV * 0.55f + 0.23f;
                float vH1 = vFrac * (uvTileY * 0.85f);
                GUI.DrawTextureWithTexCoords(dst, tex, new Rect(u1, v1, uW1, vH1));
            }
            else
            {
                GUI.color = baseTint;
                Widgets.DrawBoxSolid(dst, baseTint);
            }

            // 弯月面正下方暗阴影过渡（液体表面景深厚度）
            if (isTopSurface && AnatomyXRayTextures.MeniscusSubShadow != null && h > 3f)
            {
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(x, top, w, Mathf.Min(shadowH, h)), AnatomyXRayTextures.MeniscusSubShadow);
            }

            // 3D 弯月液面反光 / 多液种柔和光学过渡界面
            if ((isTopSurface || isInterface) && AnatomyXRayTextures.MeniscusSheen != null)
            {
                GUI.color = isTopSurface ? meniscusCol : new Color(meniscusCol.r, meniscusCol.g, meniscusCol.b, 0.32f);
                float sh = isTopSurface ? sheenH : 5.0f;
                GUI.DrawTexture(new Rect(x, top - sh * 0.42f, w, sh), AnatomyXRayTextures.MeniscusSheen);
            }
        }

        // 精液粘壁挂珠 / 尿液上升微气泡（低饱和度贴合冰蓝透视风）
        if (isTopSurface && AnatomyXRayTextures.Droplet != null)
        {
            if (!isBlood && kind == InfusedFluidKind.Cum)
            {
                GUI.color = new Color(0.92f, 0.95f, 0.96f, 0.46f);
                for (int d = 0; d < 2; d++)
                {
                    float dx = cavity.x + cavity.width * (0.28f + d * 0.42f);
                    float dy = Mathf.Max(cavity.y + 4f, yTop - 6f - (d * 5f));
                    GUI.DrawTexture(new Rect(dx - 2.2f, dy, 4.4f, 7f), AnatomyXRayTextures.Droplet);
                }
            }
            else if (!isBlood && kind == InfusedFluidKind.Urine && bandH > 14f)
            {
                GUI.color = new Color(0.98f, 0.95f, 0.72f, 0.42f);
                for (int b = 0; b < 3; b++)
                {
                    float prog = Mathf.Repeat(t * (0.38f + b * 0.11f) + b * 0.37f, 1f);
                    float bx = cavity.x + cavity.width * (0.26f + b * 0.24f) + Mathf.Sin(t * 2.4f + b) * 2f;
                    float by = Mathf.Lerp(yBottom - 3f, yTop + 3f, prog);
                    GUI.DrawTexture(new Rect(bx - 1.8f, by - 1.8f, 3.6f, 3.6f), AnatomyXRayTextures.SoftGlow);
                }
            }
        }
        GUI.color = old;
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
