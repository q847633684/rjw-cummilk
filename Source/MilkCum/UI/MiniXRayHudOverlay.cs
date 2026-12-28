using System;
using System.Collections.Generic;
using HarmonyLib;
using MilkCum.Compat;
using MilkCum.Core;
using MilkCum.Milk.Buildings;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Data;
using MilkCum.Milk.Fluids;
using MilkCum.Milk.Helpers;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.UI;

/// <summary>
/// 场景右下角自动浮现的迷你 2D X 光片（仅在选中正在挤奶/亲喂/上机/导尿/泵吸/培养仓中的人形角色时显示，空闲时完全隐身）。
/// 点击浮窗任意区域即可直接打开完整可拖动 <see cref="Window_AnatomyXRay"/>。
/// </summary>
public static class MiniXRayHudOverlay
{
    const float HudW = 228f;
    const float HudH = 128f;

    static readonly Color ColHindmilk = new(0.96f, 0.80f, 0.36f, 0.94f);
    static readonly Color ColForemilk = new(0.95f, 0.96f, 1.00f, 0.93f);
    static readonly List<BreastPoolEntry> Scratch = new(8);

    static bool _applied;

    public static void ApplyPatches(Harmony harmony)
    {
        if (_applied || harmony == null) return;
        _applied = true;
        try
        {
            var mi = AccessTools.Method(typeof(MapInterface), nameof(MapInterface.MapInterfaceOnGUI_BeforeMainTabs));
            if (mi != null)
            {
                harmony.Patch(mi, postfix: new HarmonyMethod(typeof(MiniXRayHudOverlay), nameof(DrawHud_Postfix)));
                Log.Message("[MilkCum] Mini X-Ray HUD overlay active.");
            }
        }
        catch (Exception ex)
        {
            Log.Warning($"[MilkCum] Mini X-Ray HUD skipped: {ex.Message}");
        }
    }

    static void DrawHud_Postfix()
    {
        if (!MilkCumSettings.enableMiniXRayHud) return;
        if (Event.current == null) return;
        if (Current.ProgramState != ProgramState.Playing || Find.CurrentMap == null) return;
        if (Find.ScreenshotModeHandler?.Active == true) return;
        if (Find.Selector == null || Find.WindowStack == null) return;

        IList<Window> windows = Find.WindowStack.Windows;
        if (windows != null)
        {
            for (int i = 0; i < windows.Count; i++)
            {
                if (windows[i] is Window_AnatomyXRay)
                    return;
            }
        }

        object selected = Find.Selector.SingleSelectedThing;
        Pawn pawn = null;
        bool inTube = false;
        if (selected is Pawn selPawn && selPawn.RaceProps?.Humanlike == true && !selPawn.Destroyed && !selPawn.Dead)
        {
            pawn = selPawn;
        }
        else if (selected is Building_LivingLatexTube tube && tube.Occupant != null && tube.Occupant.RaceProps?.Humanlike == true)
        {
            pawn = tube.Occupant;
            inTube = true;
        }

        if (pawn == null || !pawn.IsAdult()) return;
        if (!ResolveActiveBadge(pawn, inTube, out string badgeKey, out AnatomyXRayTab defaultTab))
            return;

        Rect card = new(
            Verse.UI.screenWidth - HudW - 12f,
            Verse.UI.screenHeight - HudH - 118f,
            HudW,
            HudH);

        var prevColor = GUI.color;
        var prevFont = Text.Font;
        var prevAnchor = Text.Anchor;
        try
        {
            Color border = Mouse.IsOver(card) ? UiFlowLayout.ColActiveBorder : new Color(0.28f, 0.42f, 0.56f, 0.92f);
            UiFlowLayout.DrawBox(card, new Color(0.06f, 0.075f, 0.10f, 0.92f), border);

            // 标题栏
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = Color.white;
            Widgets.Label(new Rect(card.x + 8f, card.y + 3f, 108f, 18f), pawn.LabelShort);
            UiFlowLayout.DrawPill(new Rect(card.x + 116f, card.y + 4f, 84f, 16f), badgeKey.Translate(), UiFlowLayout.DetailGold);
            Text.Anchor = TextAnchor.MiddleRight;
            GUI.color = UiFlowLayout.DetailKey;
            Widgets.Label(new Rect(card.xMax - 22f, card.y + 3f, 16f, 18f), "↗");

            Widgets.DrawBoxSolid(new Rect(card.x + 6f, card.y + 23f, card.width - 12f, 1f), UiFlowLayout.ColDivider);

            // 左半：左右乳双色迷你液位管
            DrawMiniBreastBars(new Rect(card.x + 8f, card.y + 28f, 100f, card.height - 36f), pawn);

            // 右半：膀胱 / 子宫 / 直肠三腔室迷你条
            DrawMiniPelvicBars(new Rect(card.x + 118f, card.y + 28f, 102f, card.height - 36f), pawn);

            if (Widgets.ButtonInvisible(card))
                Window_AnatomyXRay.Open(pawn, defaultTab);

            TooltipHandler.TipRegion(card, "MilkCum.MiniXRayClickTip".Translate());
        }
        finally
        {
            GUI.color = prevColor;
            Text.Font = prevFont;
            Text.Anchor = prevAnchor;
        }
    }

    static bool ResolveActiveBadge(Pawn p, bool inTube, out string badgeKey, out AnatomyXRayTab defaultTab)
    {
        if (inTube)
        {
            badgeKey = "MilkCum.MiniXRayTube";
            defaultTab = p.IsLactating() ? AnatomyXRayTab.Mammary : AnatomyXRayTab.Pelvic;
            return true;
        }

        string jobName = p.CurJobDef?.defName ?? "";
        if (jobName.IndexOf("Milk", StringComparison.OrdinalIgnoreCase) >= 0
            || jobName.IndexOf("Suckle", StringComparison.OrdinalIgnoreCase) >= 0
            || jobName.IndexOf("Breastfeed", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            badgeKey = "MilkCum.MiniXRayMilking";
            defaultTab = AnatomyXRayTab.Mammary;
            return true;
        }

        if (jobName.IndexOf("FuckMachine", StringComparison.OrdinalIgnoreCase) >= 0
            || jobName.IndexOf("Sex", StringComparison.OrdinalIgnoreCase) >= 0
            || jobName.IndexOf("Lovin", StringComparison.OrdinalIgnoreCase) >= 0
            || RimworldAnimationsCompat.IsPawnAnimating(p))
        {
            badgeKey = "MilkCum.MiniXRayIntimate";
            defaultTab = AnatomyXRayTab.Pelvic;
            return true;
        }

        if (CatheterUtility.IsFlowPathActive(p, out _))
        {
            badgeKey = "MilkCum.MiniXRayCatheter";
            defaultTab = AnatomyXRayTab.Pelvic;
            return true;
        }

        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(p);
        if (nano != null && nano.BodyForm != NanoBodyForm.None)
        {
            if (nano.BreastPumpMode != NanoPumpMode.Off && !nano.OpenBreasts)
            {
                badgeKey = "MilkCum.MiniXRayPumping";
                defaultTab = AnatomyXRayTab.Mammary;
                return true;
            }
            if (nano.GenitalPumpMode != NanoPumpMode.Off && !nano.OpenGenitals)
            {
                badgeKey = "MilkCum.MiniXRayPumping";
                defaultTab = AnatomyXRayTab.Pelvic;
                return true;
            }
        }

        var portable = Comp_PortableBreastPump.GetWornBreastPump(p)?.TryGetComp<Comp_PortableBreastPump>();
        if (portable != null && portable.AutoPump)
        {
            badgeKey = "MilkCum.MiniXRayPumping";
            defaultTab = AnatomyXRayTab.Mammary;
            return true;
        }

        badgeKey = null;
        defaultTab = AnatomyXRayTab.Mammary;
        return false;
    }

    static void DrawMiniBreastBars(Rect area, Pawn pawn)
    {
        float gap = 8f;
        float barW = (area.width - gap) * 0.5f;
        Rect rBox = new(area.x, area.y, barW, area.height - 16f);
        Rect lBox = new(area.x + barW + gap, area.y, barW, area.height - 16f);

        DrawSingleMiniBreast(rBox, pawn, isLeft: false, "R");
        DrawSingleMiniBreast(lBox, pawn, isLeft: true, "L");
    }

    static void DrawSingleMiniBreast(Rect r, Pawn pawn, bool isLeft, string sideTag)
    {
        bool realLeaf = pawn.HasRealBreastLeafParts();
        bool missing = realLeaf && pawn.IsBreastSideMissing(isLeft);
        bool missingNipple = !missing && realLeaf && pawn.IsNippleSideMissing(isLeft);
        var milk = pawn.CompMilkCumMilkable();

        float full = 0f;
        float cap = 0f;
        bool mastitis = false;
        if (milk != null && pawn.IsLactating())
        {
            pawn.GetBreastPoolEntries(Scratch);
            for (int i = 0; i < Scratch.Count; i++)
            {
                var e = Scratch[i];
                if (e.IsLeft != isLeft) continue;
                full += milk.GetFullnessForKey(e.Key);
                cap += e.Capacity;
                if (milk.MastitisInflamedSides != null && milk.MastitisInflamedSides.Contains(e.Key))
                    mastitis = true;
            }
        }

        float fill01 = (!missing && cap > 0.01f) ? Mathf.Clamp01(full / cap) : 0f;
        Color border = mastitis ? UiFlowLayout.DetailRed : (missing ? Color.gray : UiFlowLayout.ColCardBorder);
        UiFlowLayout.DrawBox(r, new Color(0.03f, 0.04f, 0.06f, 0.9f), border);

        if (fill01 > 0.01f)
        {
            float fh = (r.height - 2f) * fill01;
            float hindH = fh * 0.45f;
            float foreH = fh - hindH;
            Widgets.DrawBoxSolid(new Rect(r.x + 1f, r.yMax - 1f - hindH, r.width - 2f, hindH), ColHindmilk);
            if (foreH > 0.5f)
                Widgets.DrawBoxSolid(new Rect(r.x + 1f, r.yMax - 1f - fh, r.width - 2f, foreH), ColForemilk);
        }

        if (missingNipple)
            Widgets.DrawBoxSolid(new Rect(r.x, r.y, r.width, 2.5f), UiFlowLayout.DetailRed);

        Text.Font = GameFont.Tiny;
        Text.Anchor = TextAnchor.MiddleCenter;
        GUI.color = missing ? Color.gray : UiFlowLayout.DetailKey;
        string lbl = missing ? $"{sideTag}:×" : $"{sideTag}:{BreastVolumeMath.PoolUnitsToMl(full):0}";
        Widgets.Label(new Rect(r.x - 2f, r.yMax + 1f, r.width + 4f, 15f), lbl);
    }

    static void DrawMiniPelvicBars(Rect area, Pawn pawn)
    {
        float gap = 5f;
        float barW = (area.width - gap * 2f) / 3f;
        float h = area.height - 16f;

        DrawMiniChamber(new Rect(area.x, area.y, barW, h), pawn, FluidInfusionChamber.Bladder, "MilkCum.MiniXRayBladder");
        DrawMiniChamber(new Rect(area.x + barW + gap, area.y, barW, h), pawn, FluidInfusionChamber.Womb, "MilkCum.MiniXRayWomb");
        DrawMiniChamber(new Rect(area.x + (barW + gap) * 2f, area.y, barW, h), pawn, FluidInfusionChamber.Anus, "MilkCum.MiniXRayAnus");
    }

    static void DrawMiniChamber(Rect r, Pawn pawn, FluidInfusionChamber chamber, string shortKey)
    {
        var comp = FluidInfusionUtility.TryGet(pawn, chamber);
        int parasites = chamber == FluidInfusionChamber.Womb ? GonadzCompat.CountWombOrGonadParasites(pawn) : 0;
        bool ejacPulse = chamber == FluidInfusionChamber.Womb && SexXRayStateTracker.IsEjaculating(pawn);
        Color border = ejacPulse
            ? Color.Lerp(UiFlowLayout.DetailGold, Color.white, 0.5f + 0.5f * Mathf.Sin(Time.realtimeSinceStartup * 10f))
            : (parasites > 0 ? UiFlowLayout.DetailRed : UiFlowLayout.ColCardBorder);
        UiFlowLayout.DrawBox(r, new Color(0.03f, 0.04f, 0.06f, 0.9f), border);

        float y = r.yMax - 1f;
        float avail = r.height - 2f;
        var layers = new List<(float frac, Color col, float density, bool isSelf, int srcId)>(8);
        if (chamber == FluidInfusionChamber.Bladder)
        {
            float dbhUrine01 = DubsBadHygieneCompat.GetBladderNeed01(pawn);
            if (dbhUrine01 > 0.005f)
                layers.Add((dbhUrine01, UiFlowLayout.FluidUrineColor, FluidStratificationMath.GetDensityGPerMl(FluidStratumKind.Urine), true, pawn.thingIDNumber));
        }
        if (comp?.entries != null)
        {
            for (int i = 0; i < comp.entries.Count; i++)
            {
                var e = comp.entries[i];
                if (e == null || e.amount <= 0.0001f) continue;
                bool isSelf = e.sourceProducer == null || e.sourceProducer == pawn;
                int srcId = e.sourceProducer != null ? e.sourceProducer.thingIDNumber : pawn.thingIDNumber;
                Color col = FluidAccessSnapshot.FluidColor(e.kind, e.sourceProducer);
                if (!isSelf) col = FluidAccessSnapshot.ApplyDonorColorShift(col, srcId);
                layers.Add((e.amount, col, FluidStratificationMath.GetDensityGPerMl(FluidAccessSnapshot.ToStratumKind(e.kind, false)), isSelf, srcId));
            }
        }
        layers.Sort((a, b) => FluidStratificationMath.CompareBottomToTop(a.density, a.isSelf, a.srcId, b.density, b.isSelf, b.srcId));
        for (int i = 0; i < layers.Count; i++)
        {
            var layer = layers[i];
            float segH = Mathf.Clamp01(layer.frac) * avail;
            y -= segH;
            if (y < r.y + 1f) { segH -= (r.y + 1f) - y; y = r.y + 1f; }
            if (segH > 0.4f)
                Widgets.DrawBoxSolid(new Rect(r.x + 1f, y, r.width - 2f, segH), layer.col);
        }

        if (parasites > 0)
            Widgets.DrawBoxSolid(new Rect(r.center.x - 3f, r.y + 4f, 6f, 6f), UiFlowLayout.DetailRed);

        Text.Font = GameFont.Tiny;
        Text.Anchor = TextAnchor.MiddleCenter;
        GUI.color = UiFlowLayout.DetailKey;
        Widgets.Label(new Rect(r.x - 4f, r.yMax + 1f, r.width + 8f, 15f), shortKey.Translate());
    }
}
