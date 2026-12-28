using System.Collections.Generic;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Data;
using MilkCum.Milk.Helpers;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.UI;

public enum AnatomyXRayTab : byte
{
    Mammary = 0,
    Pelvic = 1,
    HeadOral = 2,
    Bladder = 3,
    UterusVagina = 4,
    PenisProstate = 5,
    Rectum = 6,
    Stomach = 7,
}

/// <summary>
/// 独立非阻塞式高清动态 X 光透视窗（可拖动、不锁定镜头、支持跟随当前选中殖民者）。
/// 支持乳房/骨盆/头部三视图、三套医学滤镜切换、全局成年门控、非人形仪表条回退及 Dev 热重载。
/// </summary>
public class Window_AnatomyXRay : Window
{
    const float HeaderH = 50f;
    const float FooterH = 56f;
    const int SnapshotIntervalTicks = 15;

    Pawn pawn;
    Pawn actor;
    CompMilkCumMilkable comp;
    AnatomyXRayTab activeTab;
    bool followSelected = true;

    FluidAccessSnapshot snap;
    int snapBuiltTick = -99999;
    bool snapDirty = true;

    public override Vector2 InitialSize => new(
        Mathf.Min(680f, Verse.UI.screenWidth - 40f),
        Mathf.Min(560f, Verse.UI.screenHeight - 40f));

    public Window_AnatomyXRay(Pawn target, AnatomyXRayTab initialTab = AnatomyXRayTab.Mammary, Pawn operatorPawn = null)
    {
        pawn = target;
        actor = operatorPawn ?? (Find.Selector?.SingleSelectedThing as Pawn) ?? target;
        comp = target?.CompMilkCumMilkable();
        activeTab = initialTab;

        draggable = true;
        doCloseX = true;
        preventCameraMotion = false;
        focusWhenOpened = false;
        closeOnClickedOutside = false;
    }

    /// <summary>打开或复用现有 X 光透视窗口，统一接入成年门控。</summary>
    public static void Open(Pawn target, AnatomyXRayTab initialTab = AnatomyXRayTab.Mammary, Pawn operatorPawn = null)
    {
        if (target == null || target.Destroyed || !target.IsAdult() || Find.WindowStack == null) return;
        IList<Window> windows = Find.WindowStack.Windows;
        if (windows != null)
        {
            for (int i = 0; i < windows.Count; i++)
            {
                if (windows[i] is Window_AnatomyXRay existing)
                {
                    existing.pawn = target;
                    existing.comp = target.CompMilkCumMilkable();
                    existing.activeTab = initialTab;
                    if (operatorPawn != null) existing.actor = operatorPawn;
                    existing.snapDirty = true;
                    return;
                }
            }
        }
        Find.WindowStack.Add(new Window_AnatomyXRay(target, initialTab, operatorPawn));
    }

    internal static void NotifyStateChanged(Pawn target)
    {
        if (target == null || Find.WindowStack?.Windows == null) return;
        IList<Window> windows = Find.WindowStack.Windows;
        for (int i = 0; i < windows.Count; i++)
        {
            if (windows[i] is Window_AnatomyXRay w && w.pawn == target)
                w.snapDirty = true;
        }
    }

    FluidAccessSnapshot GetSnapshot()
    {
        int now = Find.TickManager?.TicksGame ?? 0;
        if (snap == null || snapDirty || now - snapBuiltTick >= SnapshotIntervalTicks)
        {
            snap = FluidAccessSnapshot.Build(pawn, comp);
            snapBuiltTick = now;
            snapDirty = false;
        }
        return snap;
    }

    public override void DoWindowContents(Rect inRect)
    {
        if (followSelected
            && Find.Selector?.SingleSelectedThing is Pawn sel
            && sel != pawn
            && !sel.Destroyed
            && sel.IsAdult())
        {
            pawn = sel;
            comp = sel.CompMilkCumMilkable();
            snapDirty = true;
        }

        if (pawn == null || pawn.Destroyed || !pawn.IsAdult())
        {
            Close();
            return;
        }

        FluidAccessSnapshot s = GetSnapshot();
        var prevColor = GUI.color;
        var prevFont = Text.Font;
        var prevAnchor = Text.Anchor;
        try
        {
            UiFlowLayout.DrawBox(inRect, UiFlowLayout.ColModalBg, UiFlowLayout.ColModalBorder);

            Rect header = new(inRect.x + 6f, inRect.y + 6f, inRect.width - 12f, HeaderH);
            DrawHeader(header);

            float footerY = inRect.yMax - FooterH - 6f;
            Rect canvas = new(inRect.x + 6f, header.yMax + 6f, inRect.width - 12f, Mathf.Max(120f, footerY - (header.yMax + 12f)));
            Rect footer = new(inRect.x + 6f, footerY, inRect.width - 12f, FooterH);

            if (pawn.RaceProps?.Humanlike != true)
            {
                DrawNonHumanFallback(canvas, footer, s);
                return;
            }

            switch (activeTab)
            {
                case AnatomyXRayTab.Mammary:
                    AnatomyXRayCanvas.DrawMammaryXRay(canvas, footer, pawn, actor, comp, s, ref snapDirty);
                    break;
                case AnatomyXRayTab.Pelvic:
                    AnatomyXRayCanvas.DrawPelvicXRay(canvas, footer, pawn, actor, s, ref snapDirty);
                    break;
                case AnatomyXRayTab.Bladder:
                    AnatomyXRayCanvas.DrawSingleOrganXRay(canvas, footer, pawn, s, "Organ_Bladder", 0, "MilkCum.XRayTabBladder".Translate());
                    break;
                case AnatomyXRayTab.UterusVagina:
                    AnatomyXRayCanvas.DrawSingleOrganXRay(canvas, footer, pawn, s, "Organ_UterusVagina", 1, "MilkCum.XRayTabUterus".Translate());
                    break;
                case AnatomyXRayTab.PenisProstate:
                    AnatomyXRayCanvas.DrawSingleOrganXRay(canvas, footer, pawn, s, "Organ_PenisProstate", 0, "MilkCum.XRayTabPenis".Translate());
                    break;
                case AnatomyXRayTab.Rectum:
                    AnatomyXRayCanvas.DrawSingleOrganXRay(canvas, footer, pawn, s, "Organ_Rectum", 2, "MilkCum.XRayTabRectum".Translate());
                    break;
                case AnatomyXRayTab.Stomach:
                    AnatomyXRayCanvas.DrawSingleOrganXRay(canvas, footer, pawn, s, "Organ_Stomach", 0, "MilkCum.XRayTabStomach".Translate());
                    break;
                default:
                    AnatomyXRayCanvas.DrawHeadOralXRay(canvas, footer, pawn, actor, s, ref snapDirty);
                    break;
            }
        }
        finally
        {
            GUI.color = prevColor;
            Text.Font = prevFont;
            Text.Anchor = prevAnchor;
        }
    }

    void DrawNonHumanFallback(Rect canvas, Rect footer, FluidAccessSnapshot s)
    {
        UiFlowLayout.DrawBox(canvas, AnatomyXRayTextures.ColCardBg, UiFlowLayout.ColCardBorder);
        Text.Font = GameFont.Small;
        Text.Anchor = TextAnchor.MiddleCenter;
        GUI.color = UiFlowLayout.DetailKey;
        Widgets.Label(new Rect(canvas.x + 12f, canvas.y + 12f, canvas.width - 24f, 24f),
            "MilkCum.XRayNonHumanFallback".Translate());

        float y = canvas.y + 52f;
        float barW = canvas.width - 48f;
        float x = canvas.x + 24f;
        DrawFallbackBar(ref y, x, barW, "MilkCum.MiniXRayBladder".Translate(), s?.BladderChamber?.OccupiedMl ?? 0f, s?.BladderChamber?.CapacityMl ?? 0f, UiFlowLayout.FluidUrineColor);
        DrawFallbackBar(ref y, x, barW, "MilkCum.MiniXRayWomb".Translate(), s?.WombChamber?.OccupiedMl ?? 0f, s?.WombChamber?.CapacityMl ?? 0f, UiFlowLayout.DetailPurple);
        DrawFallbackBar(ref y, x, barW, "MilkCum.MiniXRayAnus".Translate(), s?.RectumChamber?.OccupiedMl ?? 0f, s?.RectumChamber?.CapacityMl ?? 0f, UiFlowLayout.DetailOrange);

        UiFlowLayout.DrawBox(footer, UiFlowLayout.ColPanelBg, UiFlowLayout.ColCardBorder);
        Text.Font = GameFont.Tiny;
        Text.Anchor = TextAnchor.MiddleCenter;
        GUI.color = UiFlowLayout.DetailText;
        Widgets.Label(footer, pawn.LabelCap);
    }

    static void DrawFallbackBar(ref float y, float x, float w, string label, float occ, float cap, Color col)
    {
        float fill = cap > 0.01f ? Mathf.Clamp01(occ / cap) : 0f;
        UiFlowLayout.DrawMiniBar(new Rect(x, y, w, 24f), fill, col, label, $"{occ:0}/{cap:0} mL");
        y += 38f;
    }

    static string FilterLabel(XRayColorFilterPreset preset) => preset switch
    {
        XRayColorFilterPreset.DarkBioScan => "MilkCum.XRayFilterBioScan".Translate(),
        XRayColorFilterPreset.WarmPinkSoft => "MilkCum.XRayFilterWarmPink".Translate(),
        _ => "MilkCum.XRayFilterColdCyan".Translate(),
    };

    void DrawHeader(Rect r)
    {
        UiFlowLayout.DrawBox(r, UiFlowLayout.ColPanelBg, UiFlowLayout.ColCardBorder);

        Rect portrait = new(r.x + 6f, r.y + 5f, 40f, 40f);
        Widgets.ThingIcon(portrait, pawn);

        float rx = r.xMax - 8f;
        Text.Font = GameFont.Tiny;
        string followLbl = "MilkCum.XRayFollowSelected".Translate();
        float fw = Mathf.Max(68f, Text.CalcSize(followLbl).x + 26f);
        rx -= fw;
        Widgets.CheckboxLabeled(new Rect(rx, r.y + 14f, fw, 22f), followLbl, ref followSelected);
        rx -= 6f;

        if (XRayV2Renderer.HasHeadOralAsset)
        {
            string headLbl = "MilkCum.XRayTabHeadOral".Translate();
            float hw = Mathf.Max(52f, Text.CalcSize(headLbl).x + 12f);
            rx -= hw;
            if (UiFlowLayout.DrawButton(
                    new Rect(rx, r.y + 13f, hw, 24f),
                    headLbl,
                    activeTab == AnatomyXRayTab.HeadOral ? UiBtnTone.Active : UiBtnTone.Base)
                && activeTab != AnatomyXRayTab.HeadOral)
            {
                activeTab = AnatomyXRayTab.HeadOral;
                snapDirty = true;
            }
            rx -= 5f;
        }

        string pelvicLbl = "MilkCum.XRayTabPelvic".Translate();
        float pelW = Mathf.Max(62f, Text.CalcSize(pelvicLbl).x + 12f);
        rx -= pelW;
        if (UiFlowLayout.DrawButton(
                new Rect(rx, r.y + 13f, pelW, 24f),
                pelvicLbl,
                activeTab == AnatomyXRayTab.Pelvic ? UiBtnTone.Active : UiBtnTone.Base)
            && activeTab != AnatomyXRayTab.Pelvic)
        {
            activeTab = AnatomyXRayTab.Pelvic;
            snapDirty = true;
        }
        rx -= 5f;

        string mamLbl = "MilkCum.XRayTabMammary".Translate();
        float mamW = Mathf.Max(62f, Text.CalcSize(mamLbl).x + 12f);
        rx -= mamW;
        if (UiFlowLayout.DrawButton(
                new Rect(rx, r.y + 13f, mamW, 24f),
                mamLbl,
                activeTab == AnatomyXRayTab.Mammary ? UiBtnTone.Active : UiBtnTone.Base)
            && activeTab != AnatomyXRayTab.Mammary)
        {
            activeTab = AnatomyXRayTab.Mammary;
            snapDirty = true;
        }
        rx -= 5f;

        // 一键三套滤镜切换按钮（冷青医学 / 暗黑生物扫描 / 暖粉柔光）
        string filterLbl = FilterLabel(MilkCumSettings.xrayColorFilter);
        float flw = Mathf.Max(54f, Text.CalcSize(filterLbl).x + 12f);
        rx -= flw;
        Rect filterRect = new(rx, r.y + 13f, flw, 24f);
        TooltipHandler.TipRegion(filterRect, "MilkCum.XRayFilterCycleTip".Translate());
        if (UiFlowLayout.DrawButton(filterRect, filterLbl, UiBtnTone.Base))
        {
            MilkCumSettings.xrayColorFilter = (XRayColorFilterPreset)(((int)MilkCumSettings.xrayColorFilter + 1) % 3);
            LoadedModManager.GetMod<MilkCumMod>()?.WriteSettings();
            snapDirty = true;
        }
        rx -= 5f;

        if (Prefs.DevMode)
        {
            string reloadLbl = "MilkCum.XRayDevReloadBtn".Translate();
            float rw = Mathf.Max(58f, Text.CalcSize(reloadLbl).x + 12f);
            rx -= rw;
            Rect reloadRect = new(rx, r.y + 13f, rw, 24f);
            TooltipHandler.TipRegion(reloadRect, "MilkCum.XRayDevReloadTip".Translate());
            if (UiFlowLayout.DrawButton(reloadRect, reloadLbl, UiBtnTone.Purple))
            {
                XRayV2Renderer.ReloadAllAssets();
                snapDirty = true;
                Messages.Message("MilkCum.XRayDevReloadDone".Translate(), MessageTypeDefOf.TaskCompletion, false);
            }
            rx -= 6f;
        }

        float leftX = portrait.xMax + 8f;
        float leftW = Mathf.Max(80f, rx - leftX);
        Text.Font = GameFont.Medium;
        Text.Anchor = TextAnchor.MiddleLeft;
        GUI.color = Color.white;
        Widgets.Label(new Rect(leftX, r.y + 4f, leftW, 24f), pawn.LabelCap);

        Text.Font = GameFont.Tiny;
        GUI.color = UiFlowLayout.DetailKey;
        string sub = activeTab switch
        {
            AnatomyXRayTab.Mammary => "MilkCum.XRayTabMammary".Translate().ToString(),
            AnatomyXRayTab.Pelvic => "MilkCum.XRayTabPelvic".Translate().ToString(),
            AnatomyXRayTab.Bladder => "MilkCum.XRayTabBladder".Translate().ToString(),
            AnatomyXRayTab.UterusVagina => "MilkCum.XRayTabUterus".Translate().ToString(),
            AnatomyXRayTab.PenisProstate => "MilkCum.XRayTabPenis".Translate().ToString(),
            AnatomyXRayTab.Rectum => "MilkCum.XRayTabRectum".Translate().ToString(),
            AnatomyXRayTab.Stomach => "MilkCum.XRayTabStomach".Translate().ToString(),
            _ => "MilkCum.XRayTabHeadOral".Translate().ToString(),
        };
        Widgets.Label(new Rect(leftX, r.y + 27f, leftW, 18f), sub);
    }
}
