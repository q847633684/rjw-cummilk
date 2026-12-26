using System.Collections.Generic;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using UnityEngine;
using Verse;

namespace MilkCum.UI;

public enum AnatomyXRayTab : byte
{
    Mammary = 0,
    Pelvic = 1,
}

/// <summary>
/// 独立非阻塞式高清动态 2D X 光四腔室透视窗（可拖动、不锁定镜头、支持跟随当前选中殖民者）。
/// </summary>
public class Window_AnatomyXRay : Window
{
    const float HeaderH = 50f;
    const float TabH = 26f;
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
        Mathf.Min(650f, Verse.UI.screenWidth - 40f),
        Mathf.Min(540f, Verse.UI.screenHeight - 40f));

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

    /// <summary>打开或复用现有 X 光透视窗口，避免多窗堆叠。</summary>
    public static void Open(Pawn target, AnatomyXRayTab initialTab = AnatomyXRayTab.Mammary, Pawn operatorPawn = null)
    {
        if (target == null || target.Destroyed || Find.WindowStack == null) return;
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
            && sel.RaceProps?.Humanlike == true)
        {
            pawn = sel;
            comp = sel.CompMilkCumMilkable();
            snapDirty = true;
        }

        if (pawn == null || pawn.Destroyed)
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

            Rect tabs = new(inRect.x + 6f, header.yMax + 6f, inRect.width - 12f, TabH);
            DrawTabs(tabs);

            float footerY = inRect.yMax - FooterH - 6f;
            Rect canvas = new(inRect.x + 6f, tabs.yMax + 6f, inRect.width - 12f, Mathf.Max(120f, footerY - (tabs.yMax + 12f)));
            Rect footer = new(inRect.x + 6f, footerY, inRect.width - 12f, FooterH);

            if (activeTab == AnatomyXRayTab.Mammary)
                AnatomyXRayCanvas.DrawMammaryXRay(canvas, footer, pawn, actor, comp, s, ref snapDirty);
            else
                AnatomyXRayCanvas.DrawPelvicXRay(canvas, footer, pawn, actor, s, ref snapDirty);
        }
        finally
        {
            GUI.color = prevColor;
            Text.Font = prevFont;
            Text.Anchor = prevAnchor;
        }
    }

    void DrawHeader(Rect r)
    {
        UiFlowLayout.DrawBox(r, UiFlowLayout.ColPanelBg, UiFlowLayout.ColCardBorder);

        Rect portrait = new(r.x + 6f, r.y + 5f, 40f, 40f);
        Widgets.ThingIcon(portrait, pawn);

        float rx = r.xMax - 8f;
        string consoleBtn = "MilkCum.NhtOpenWhitelistBtn".Translate();
        Text.Font = GameFont.Tiny;
        float cw = Mathf.Max(68f, Text.CalcSize(consoleBtn).x + 14f);
        rx -= cw;
        if (UiFlowLayout.DrawButton(new Rect(rx, r.y + 13f, cw, 24f), consoleBtn, UiBtnTone.Purple))
        {
            FluidAccessPartFocus focus = activeTab == AnatomyXRayTab.Mammary
                ? FluidAccessPartFocus.Breasts
                : FluidAccessPartFocus.Bladder;
            Window_ProducerRestrictions.OpenFocused(pawn, focus, actor);
        }
        rx -= 10f;

        string followLbl = "MilkCum.XRayFollowSelected".Translate();
        float fw = Mathf.Max(82f, Text.CalcSize(followLbl).x + 28f);
        rx -= fw;
        Widgets.CheckboxLabeled(new Rect(rx, r.y + 14f, fw, 22f), followLbl, ref followSelected);
        rx -= 8f;

        float leftX = portrait.xMax + 8f;
        float leftW = Mathf.Max(100f, rx - leftX);
        Text.Font = GameFont.Medium;
        Text.Anchor = TextAnchor.MiddleLeft;
        GUI.color = Color.white;
        Widgets.Label(new Rect(leftX, r.y + 4f, leftW, 24f), pawn.LabelCap);

        Text.Font = GameFont.Tiny;
        GUI.color = UiFlowLayout.DetailKey;
        Widgets.Label(new Rect(leftX, r.y + 27f, leftW, 18f), "MilkCum.XRaySubtitle".Translate());
    }

    void DrawTabs(Rect r)
    {
        float gap = 6f;
        float tw = (r.width - gap) * 0.5f;
        if (UiFlowLayout.DrawButton(
                new Rect(r.x, r.y, tw, r.height),
                "MilkCum.XRayTabMammary".Translate(),
                activeTab == AnatomyXRayTab.Mammary ? UiBtnTone.Active : UiBtnTone.Base))
        {
            activeTab = AnatomyXRayTab.Mammary;
        }
        if (UiFlowLayout.DrawButton(
                new Rect(r.x + tw + gap, r.y, tw, r.height),
                "MilkCum.XRayTabPelvic".Translate(),
                activeTab == AnatomyXRayTab.Pelvic ? UiBtnTone.Active : UiBtnTone.Base))
        {
            activeTab = AnatomyXRayTab.Pelvic;
        }
    }
}
