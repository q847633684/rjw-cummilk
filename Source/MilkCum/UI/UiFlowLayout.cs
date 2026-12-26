using System;
using System.Collections.Generic;
using MilkCum.Milk.Fluids;
using UnityEngine;
using Verse;

namespace MilkCum.UI;

/// <summary>按钮语义色。</summary>
public enum UiBtnTone : byte
{
    Base = 0,
    Active = 1,
    LockOn = 2,
    Purple = 3,
    Danger = 4,
}

/// <summary>部位异常级别（用于左导航红/黄角标与状态高亮）。</summary>
public enum PartAlertLevel : byte
{
    None = 0,
    Warn = 1,
    Critical = 2,
}

/// <summary>腔室分段液位条中的单种液体段。</summary>
public struct FluidSegmentVm
{
    public float Fraction;
    public Color Color;
    public InfusedFluidKind Kind;
    public bool IsBlood;
    public bool IsSelf;
    public int SourceId;
    public string SourceLabel;
    public float DensityGPerMl;
}

/// <summary>左/右单侧乳房 ViewModel（Batch 5 Route A 独立水位 + 前后奶）。</summary>
public sealed class BreastSideVm
{
    public string Key;
    public string Label;
    public string MilkLabel;
    public string MilkDefName;
    public Color MilkTint = Color.white;
    public bool IsLeft;
    public bool HasMastitis;
    public float Fullness;
    public float BaseCap;
    public float StretchCap;
    public float FullnessMl;
    public float BaseCapMl;
    public float StretchCapMl;
    public string CurrentCup;
    public float CurrentWeightGrams;
    public float SingleTissueMl;
    public float AdaptationMult = 1f;
    public float WeaningFlowRatio = 1f;
    public float LetdownMult = 1f;
    public float OverflowLeak;
    public float HindmilkRatio;
}

/// <summary>三腔室共享 mL 液位 ViewModel（Batch 4A）。</summary>
public sealed class ChamberVm
{
    public float OccupiedMl;
    public float CapacityMl;
    public bool IsPregnant;
    public readonly List<FluidSegmentVm> Segments = new();
}

/// <summary>精细解剖节点 ViewModel（Batch 1 Comp_PawnAnatomy）。</summary>
public sealed class AnatomyNodeVm
{
    public string DefName;
    public string Label;
    public bool Intact = true;
    public bool Vasectomized;
    public bool CanRegrow = true;
    public float Sensitivity = 1f;
    public float AssimProgress01;
}

/// <summary>
/// 轻量 RimWorld IMGUI 流式布局与语义绘制原语：
/// 彻底替代手算像素坐标，自适应英文长串与 1.25× UI 缩放。
/// </summary>
public static class UiFlowLayout
{
    // === 主题配色（沿用暗色质感 + 部位主题色） ===
    public static readonly Color ColModalBg = new(0.071f, 0.082f, 0.094f, 0.96f);
    public static readonly Color ColModalBorder = new(0.50f, 0.55f, 0.60f, 0.90f);
    public static readonly Color ColRailBg = new(0.090f, 0.102f, 0.120f, 0.96f);
    public static readonly Color ColPanelBg = new(0.105f, 0.120f, 0.140f, 0.96f);
    public static readonly Color ColCardBg = new(0.130f, 0.148f, 0.175f, 0.96f);
    public static readonly Color ColCardBorder = new(0.240f, 0.278f, 0.330f, 0.92f);
    public static readonly Color ColDivider = new(0.190f, 0.220f, 0.260f, 0.95f);
    public static readonly Color ColActiveBorder = new(0.906f, 0.816f, 0.553f, 1f);

    public static readonly Color ColBreastTitle = new(0.922f, 0.816f, 0.549f, 1f);
    public static readonly Color ColGenitalTitle = new(0.949f, 0.722f, 0.863f, 1f);
    public static readonly Color ColUrinaryTitle = new(0.600f, 0.855f, 0.969f, 1f);
    public static readonly Color ColAnusTitle = new(0.780f, 0.745f, 0.941f, 1f);
    public static readonly Color ColHeadTitle = new(0.720f, 0.920f, 0.830f, 1f);
    public static readonly Color ColWearTitle = new(0.840f, 0.760f, 0.980f, 1f);

    public static readonly Color DetailKey = new(0.584f, 0.635f, 0.686f);
    public static readonly Color DetailText = new(0.910f, 0.929f, 0.949f);
    public static readonly Color DetailGreen = new(0.612f, 0.902f, 0.624f);
    public static readonly Color DetailOrange = new(1f, 0.678f, 0.450f);
    public static readonly Color DetailRed = new(1f, 0.420f, 0.420f);
    public static readonly Color DetailPurple = new(0.886f, 0.722f, 0.961f);
    public static readonly Color DetailGold = new(1f, 0.894f, 0.541f);
    public static readonly Color DetailBlue = new(0.655f, 0.784f, 1f);

    public static readonly Color BarTrackBg = new(0.06f, 0.07f, 0.08f, 0.95f);

    public static readonly Color FluidMilkColor = new(0.95f, 0.92f, 0.80f, 0.92f);
    public static readonly Color FluidCumColor = new(0.92f, 0.94f, 0.99f, 0.92f);
    public static readonly Color FluidGirlCumColor = new(0.96f, 0.72f, 0.82f, 0.92f);
    public static readonly Color FluidUrineColor = new(0.90f, 0.82f, 0.36f, 0.90f);
    public static readonly Color FluidLatexColor = new(0.76f, 0.56f, 0.94f, 0.92f);

    public static void DrawBox(Rect r, Color bg, Color border)
    {
        Widgets.DrawBoxSolid(r, bg);
        Color old = GUI.color;
        GUI.color = border;
        Widgets.DrawBox(r);
        GUI.color = old;
    }

    public static void DrawPill(Rect r, string text, Color col)
    {
        Widgets.DrawBoxSolid(r, new Color(col.r, col.g, col.b, 0.16f));
        Color old = GUI.color;
        GUI.color = new Color(col.r, col.g, col.b, 0.65f);
        Widgets.DrawBox(r);
        GUI.color = col;
        TextAnchor oldA = Text.Anchor;
        GameFont oldF = Text.Font;
        Text.Font = GameFont.Tiny;
        Text.Anchor = TextAnchor.MiddleCenter;
        Widgets.Label(r, text ?? "");
        Text.Anchor = oldA;
        Text.Font = oldF;
        GUI.color = old;
    }

    public static bool DrawButton(Rect r, string label, UiBtnTone tone, bool enabled = true, string tooltip = null)
    {
        Color bg, border, fg;
        if (!enabled)
        {
            bg = new Color(0.12f, 0.14f, 0.17f, 0.60f);
            border = new Color(0.24f, 0.28f, 0.33f, 0.55f);
            fg = DetailKey;
        }
        else
        {
            switch (tone)
            {
                case UiBtnTone.Active:
                    bg = new Color(0.212f, 0.314f, 0.439f, 1f);
                    border = new Color(0.427f, 0.627f, 0.878f, 1f);
                    fg = Color.white;
                    break;
                case UiBtnTone.LockOn:
                    bg = new Color(0.290f, 0.180f, 0.180f, 1f);
                    border = new Color(0.710f, 0.396f, 0.396f, 1f);
                    fg = new Color(1f, 0.812f, 0.812f, 1f);
                    break;
                case UiBtnTone.Purple:
                    bg = new Color(0.231f, 0.176f, 0.322f, 1f);
                    border = new Color(0.620f, 0.471f, 0.839f, 1f);
                    fg = new Color(0.918f, 0.859f, 1f, 1f);
                    break;
                case UiBtnTone.Danger:
                    bg = new Color(0.36f, 0.14f, 0.14f, 1f);
                    border = new Color(0.84f, 0.35f, 0.35f, 1f);
                    fg = Color.white;
                    break;
                default:
                    bg = new Color(0.149f, 0.180f, 0.227f, 1f);
                    border = new Color(0.239f, 0.282f, 0.345f, 1f);
                    fg = new Color(0.78f, 0.82f, 0.88f, 1f);
                    break;
            }
        }

        if (enabled && Mouse.IsOver(r))
            bg = Color.Lerp(bg, Color.white, 0.08f);

        DrawBox(r, bg, border);
        Color old = GUI.color;
        GUI.color = fg;
        TextAnchor oldA = Text.Anchor;
        GameFont oldF = Text.Font;
        Text.Font = GameFont.Tiny;
        Text.Anchor = TextAnchor.MiddleCenter;
        Widgets.Label(r, label ?? "");
        Text.Anchor = oldA;
        Text.Font = oldF;
        GUI.color = old;

        if (!tooltip.NullOrEmpty())
            TooltipHandler.TipRegion(r, tooltip);

        return enabled && Widgets.ButtonInvisible(r);
    }

    public static void DrawMiniBar(Rect r, float fill01, Color fillCol, string leftText, string rightText)
    {
        DrawBox(r, BarTrackBg, new Color(0.22f, 0.26f, 0.32f, 0.85f));
        float f = Mathf.Clamp01(fill01);
        if (f > 0.001f)
        {
            Rect fill = new(r.x + 1f, r.y + 1f, Mathf.Max(2f, (r.width - 2f) * f), r.height - 2f);
            Widgets.DrawBoxSolid(fill, fillCol);
        }
        GameFont oldF = Text.Font;
        TextAnchor oldA = Text.Anchor;
        Color oldC = GUI.color;
        Text.Font = GameFont.Tiny;
        GUI.color = Color.white;
        if (!leftText.NullOrEmpty())
        {
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(new Rect(r.x + 5f, r.y, r.width - 10f, r.height), leftText);
        }
        if (!rightText.NullOrEmpty())
        {
            Text.Anchor = TextAnchor.MiddleRight;
            Widgets.Label(new Rect(r.x + 5f, r.y, r.width - 10f, r.height), rightText);
        }
        GUI.color = oldC;
        Text.Anchor = oldA;
        Text.Font = oldF;
    }

    public static void DrawSegmentedBar(Rect r, IReadOnlyList<FluidSegmentVm> segments, string centerText)
    {
        DrawBox(r, BarTrackBg, new Color(0.22f, 0.26f, 0.32f, 0.85f));
        float x = r.x + 1f;
        float maxW = r.width - 2f;
        if (segments != null)
        {
            for (int i = 0; i < segments.Count; i++)
            {
                float frac = Mathf.Clamp01(segments[i].Fraction);
                if (frac <= 0.001f) continue;
                float w = Mathf.Min(r.xMax - 1f - x, maxW * frac);
                if (w <= 0.5f) continue;
                Widgets.DrawBoxSolid(new Rect(x, r.y + 1f, w, r.height - 2f), segments[i].Color);
                x += w;
            }
        }
        if (!centerText.NullOrEmpty())
        {
            GameFont oldF = Text.Font;
            TextAnchor oldA = Text.Anchor;
            Color oldC = GUI.color;
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = Color.white;
            Widgets.Label(r, centerText);
            GUI.color = oldC;
            Text.Anchor = oldA;
            Text.Font = oldF;
        }
    }

    public static bool DrawCollapsibleHeader(Rect r, string title, bool expanded, string badge = null)
    {
        Color bg = Mouse.IsOver(r) ? new Color(0.18f, 0.21f, 0.26f, 0.96f) : new Color(0.13f, 0.15f, 0.19f, 0.92f);
        DrawBox(r, bg, ColCardBorder);
        GameFont oldF = Text.Font;
        TextAnchor oldA = Text.Anchor;
        Color oldC = GUI.color;
        Text.Font = GameFont.Tiny;
        Text.Anchor = TextAnchor.MiddleLeft;
        GUI.color = DetailBlue;
        Widgets.Label(new Rect(r.x + 6f, r.y, r.width - 70f, r.height), (expanded ? "▾ " : "▸ ") + title);
        if (!badge.NullOrEmpty())
        {
            Text.Anchor = TextAnchor.MiddleRight;
            GUI.color = DetailPurple;
            Widgets.Label(new Rect(r.xMax - 68f, r.y, 62f, r.height), badge);
        }
        GUI.color = oldC;
        Text.Anchor = oldA;
        Text.Font = oldF;
        return Widgets.ButtonInvisible(r);
    }

    /// <summary>自动换行流式光标：支持按钮/胶囊/短标签。</summary>
    public struct FlowCursor
    {
        Rect bounds;
        float x;
        float y;
        float itemH;
        float gapX;
        float gapY;

        public float FinalY => y + itemH;

        public static FlowCursor Init(Rect bounds, float itemH = 24f, float gapX = 6f, float gapY = 5f)
        {
            return new FlowCursor
            {
                bounds = bounds,
                x = bounds.x,
                y = bounds.y,
                itemH = itemH,
                gapX = gapX,
                gapY = gapY,
            };
        }

        Rect Place(float w)
        {
            w = Mathf.Min(w, bounds.width);
            if (x > bounds.x + 0.5f && x + w > bounds.xMax)
            {
                x = bounds.x;
                y += itemH + gapY;
            }
            Rect r = new(x, y, w, itemH);
            x += w + gapX;
            return r;
        }

        public bool Button(string label, UiBtnTone tone, bool enabled = true, string tooltip = null, float minW = 54f)
        {
            GameFont old = Text.Font;
            Text.Font = GameFont.Tiny;
            float w = Mathf.Max(minW, Text.CalcSize(label ?? "").x + 18f);
            Text.Font = old;
            return DrawButton(Place(w), label, tone, enabled, tooltip);
        }

        public bool Pill(string label, Color col, bool clickable = false, string tooltip = null)
        {
            GameFont old = Text.Font;
            Text.Font = GameFont.Tiny;
            float w = Mathf.Max(42f, Text.CalcSize(label ?? "").x + 16f);
            Text.Font = old;
            Rect r = Place(w);
            DrawPill(r, label, col);
            if (!tooltip.NullOrEmpty())
                TooltipHandler.TipRegion(r, tooltip);
            return clickable && Widgets.ButtonInvisible(r);
        }

        public void Label(string text, Color col)
        {
            if (text.NullOrEmpty()) return;
            GameFont oldF = Text.Font;
            TextAnchor oldA = Text.Anchor;
            Color oldC = GUI.color;
            Text.Font = GameFont.Tiny;
            float w = Text.CalcSize(text).x + 8f;
            Rect r = Place(w);
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = col;
            Widgets.Label(r, text);
            GUI.color = oldC;
            Text.Anchor = oldA;
            Text.Font = oldF;
        }
    }

    public static bool HasAny(string text, params string[] words)
    {
        if (text.NullOrEmpty()) return false;
        for (int i = 0; i < words.Length; i++)
            if (text.IndexOf(words[i], StringComparison.OrdinalIgnoreCase) >= 0) return true;
        return false;
    }

    public static bool HasWholeWord(string text, string word)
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

    public static Color DetailValueColor(string key, string value)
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
        return DetailText;
    }
}
