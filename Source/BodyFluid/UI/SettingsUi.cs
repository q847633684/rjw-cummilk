using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace BodyFluid.UI;

/// <summary>
/// 设置窗共用绘制：图标主 Tab、芯片子导航、Listing 行。风格对齐 RJW（一行一项 + Tooltip）。
/// 见 记忆库/要点.md。
/// </summary>
public static class SettingsUi
{
    public const float TabHeight = 34f;
    public const float ChipHeight = 26f;
    public const float Row = 28f;
    public const float PanePad = 6f;
    const float TabIcon = 18f;
    const float NarrowTabW = 88f;

    /// <summary>等宽图标 Tab。窄宽度时仅图标 + 悬停显示文字，避免 LabelFit 挤成省略号墙。</summary>
    public static void DrawIconTabs(Rect inRect, IReadOnlyList<SettingsTabSpec> tabs, ref int selected)
    {
        if (tabs == null || tabs.Count == 0)
            return;
        float spacing = 4f;
        float available = inRect.width - 8f;
        float tabW = (available - (tabs.Count - 1) * spacing) / tabs.Count;
        float x = inRect.x + 4f;
        float y = inRect.y + 1f;
        bool iconOnly = tabW < NarrowTabW;
        for (int i = 0; i < tabs.Count; i++)
        {
            SettingsTabSpec tab = tabs[i];
            Rect tabRect = new(x + i * (tabW + spacing), y, tabW, TabHeight);
            bool isSelected = selected == i;
            Widgets.DrawOptionBackground(tabRect, isSelected);
            if (isSelected)
            {
                Rect accent = new(tabRect.x + 2f, tabRect.yMax - 3f, tabRect.width - 4f, 2f);
                Widgets.DrawBoxSolid(accent, new Color(0.85f, 0.7f, 0.35f, 0.95f));
            }
            if (Widgets.ButtonInvisible(tabRect))
            {
                selected = i;
                SoundDefOf.Click.PlayOneShotOnCamera();
            }
            Texture2D icon = tab.Icon;
            if (iconOnly)
            {
                Rect iconR = new(tabRect.center.x - TabIcon / 2f, tabRect.y + (tabRect.height - TabIcon) / 2f, TabIcon, TabIcon);
                if (icon != null)
                    GUI.DrawTexture(iconR, icon);
                TooltipHandler.TipRegion(tabRect, tab.Label);
            }
            else
            {
                Rect iconR = new(tabRect.x + 6f, tabRect.y + (tabRect.height - TabIcon) / 2f, TabIcon, TabIcon);
                if (icon != null)
                    GUI.DrawTexture(iconR, icon);
                Rect labelR = new(iconR.xMax + 6f, tabRect.y, tabRect.xMax - iconR.xMax - 8f, tabRect.height);
                Text.Anchor = TextAnchor.MiddleLeft;
                Text.Font = GameFont.Small;
                Widgets.LabelFit(labelR, tab.Label);
                Text.Anchor = TextAnchor.UpperLeft;
                TooltipHandler.TipRegion(tabRect, tab.Label);
            }
        }
    }

    /// <summary>扁芯片子导航（替代第二层 TabDrawer）。</summary>
    public static void DrawChips(Rect inRect, IReadOnlyList<string> labels, ref int selected)
    {
        if (labels == null || labels.Count == 0)
            return;
        float gap = 4f;
        float x = inRect.x;
        float y = inRect.y;
        float maxX = inRect.xMax;
        GameFont oldFont = Text.Font;
        Text.Font = GameFont.Tiny;
        for (int i = 0; i < labels.Count; i++)
        {
            string label = labels[i];
            Vector2 size = Text.CalcSize(label);
            float w = Mathf.Max(size.x + 14f, 52f);
            if (x + w > maxX && x > inRect.x)
            {
                x = inRect.x;
                y += ChipHeight + 2f;
            }
            Rect r = new(x, y, w, ChipHeight);
            bool on = selected == i;
            Widgets.DrawOptionBackground(r, on);
            if (on)
            {
                Rect accent = new(r.x + 2f, r.yMax - 2f, r.width - 4f, 2f);
                Widgets.DrawBoxSolid(accent, new Color(0.85f, 0.7f, 0.35f, 0.85f));
            }
            if (Widgets.ButtonInvisible(r))
            {
                selected = i;
                SoundDefOf.Click.PlayOneShotOnCamera();
            }
            Text.Anchor = TextAnchor.MiddleCenter;
            Widgets.Label(r, label);
            Text.Anchor = TextAnchor.UpperLeft;
            x += w + gap;
        }
        Text.Font = oldFont;
    }

    public static float ChipsHeight(IReadOnlyList<string> labels, float width)
    {
        if (labels == null || labels.Count == 0)
            return 0f;
        float gap = 4f;
        float x = 0f;
        int rows = 1;
        GameFont oldFont = Text.Font;
        Text.Font = GameFont.Tiny;
        for (int i = 0; i < labels.Count; i++)
        {
            float w = Mathf.Max(Text.CalcSize(labels[i]).x + 14f, 52f);
            if (x + w > width && x > 0f)
            {
                rows++;
                x = 0f;
            }
            x += w + gap;
        }
        Text.Font = oldFont;
        return rows * (ChipHeight + 2f);
    }

    /// <summary>
    /// 短标题；desc 默认仅悬停。单行以内的短说明才内联灰字，避免长文撑爆滚动区。
    /// </summary>
    public static void SectionHeader(Listing_Standard list, string titleKey, string descKey = null)
    {
        list.GapLine(4f);
        list.Gap(2f);
        Rect r = list.GetRect(22f);
        GUI.color = new Color(0.92f, 0.92f, 0.92f);
        Widgets.Label(r, titleKey.Translate());
        GUI.color = Color.white;
        if (!string.IsNullOrEmpty(descKey))
        {
            string desc = descKey.Translate();
            TooltipHandler.TipRegion(r, desc);
            float line = Text.LineHeight;
            float h = Text.CalcHeight(desc, list.ColumnWidth);
            if (h <= line * 1.4f)
            {
                Rect dr = list.GetRect(h);
                GUI.color = Color.gray;
                Widgets.Label(dr, desc);
                GUI.color = Color.white;
            }
        }
        list.Gap(2f);
    }

    /// <summary>传入滑块前按步进对齐。roundTo 不大于 0 时原样传入。</summary>
    public static float SnapForSlider(float value, float roundTo)
    {
        return roundTo > 0f ? Mathf.RoundToInt(value / roundTo) * roundTo : value;
    }

    /// <summary>未拖动时保留原值。拖动后才写回滑块结果。</summary>
    public static float AcceptSliderChange(float value, float next, float snapped, float roundTo)
    {
        float idle = roundTo > 0f ? Mathf.RoundToInt(snapped / roundTo) * roundTo : snapped;
        return next != idle ? next : value;
    }

    /// <summary>滑块核心入口。先按 roundTo 预对齐，未拖动时保留原值，禁用时不写回。</summary>
    public static void Slider(Rect rect, ref float value, FloatRange range, float roundTo, string label = null, bool enabled = true, bool middleAlignment = false)
    {
        float previous = value;
        bool wasEnabled = GUI.enabled;
        GUI.enabled = wasEnabled && enabled;
        float snapped = SnapForSlider(previous, roundTo);
        string left = label != null ? range.TrueMin.ToString() : null;
        string right = label != null ? range.TrueMax.ToString() : null;
        float next = Widgets.HorizontalSlider(rect, snapped, range.TrueMin, range.TrueMax, middleAlignment, label, left, right, roundTo);
        GUI.enabled = wasEnabled;
        value = enabled ? AcceptSliderChange(previous, next, snapped, roundTo) : previous;
    }

    public static void Checkbox(Listing_Standard list, string labelKey, ref bool value, string tipKey = null, bool enabled = true)
    {
        Rect r = list.GetRect(Row);
        bool previous = value;
        Widgets.CheckboxLabeled(r, labelKey.Translate(), ref value, !enabled);
        if (!enabled)
            value = previous;
        if (!string.IsNullOrEmpty(tipKey))
            TooltipHandler.TipRegion(r, tipKey.Translate());
        list.Gap(1f);
    }

    public static void Slider(Listing_Standard list, string labelKey, ref float value, FloatRange range, float roundTo, string tipKey = null, Func<float, string> labelFmt = null, bool enabled = true)
    {
        string label = labelFmt != null ? labelFmt(value) : labelKey.Translate(value);
        Rect r = list.GetRect(Row);
        Slider(r, ref value, range, roundTo, label, enabled);
        if (!string.IsNullOrEmpty(tipKey))
            TooltipHandler.TipRegion(r, tipKey.Translate());
        list.Gap(1f);
    }

    static readonly Dictionary<string, Texture2D> iconCache = new();

    /// <summary>按候选路径取图标；全部失败时用 Info，避免 BadTex（红叉）出现在页签上。</summary>
    public static Texture2D Icon(params string[] paths)
    {
        if (paths == null || paths.Length == 0)
            return TexButton.Info;
        foreach (string path in paths)
        {
            if (string.IsNullOrEmpty(path))
                continue;
            if (iconCache.TryGetValue(path, out Texture2D cached))
            {
                if (cached != null && cached != BaseContent.BadTex)
                    return cached;
                continue;
            }
            Texture2D tex = ContentFinder<Texture2D>.Get(path, reportFailure: false);
            if (tex != null && tex != BaseContent.BadTex)
            {
                iconCache[path] = tex;
                return tex;
            }
            iconCache[path] = null;
        }
        return TexButton.Info;
    }
}

public readonly struct SettingsTabSpec
{
    public readonly string Label;
    public readonly Texture2D Icon;

    public SettingsTabSpec(string label, Texture2D icon)
    {
        Label = label;
        Icon = icon;
    }
}
