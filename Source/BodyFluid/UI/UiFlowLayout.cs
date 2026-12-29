using UnityEngine;
using Verse;

namespace BodyFluid.UI;

/// <summary>按钮语义色。</summary>
public enum UiBtnTone : byte
{
    Base = 0,
    Active = 1,
    LockOn = 2,
    Purple = 3,
    Danger = 4,
}

/// <summary>轻量 RimWorld IMGUI 流式布局与语义绘制原语。</summary>
public static class UiFlowLayout
{
    public static readonly Color ColPanelBg = new(0.105f, 0.120f, 0.140f, 0.96f);
    public static readonly Color ColCardBorder = new(0.240f, 0.278f, 0.330f, 0.92f);
    public static readonly Color DetailKey = new(0.584f, 0.635f, 0.686f);
    public static readonly Color DetailPurple = new(0.886f, 0.722f, 0.961f);
    public static readonly Color DetailGold = new(1f, 0.894f, 0.541f);
    public static readonly Color DetailBlue = new(0.655f, 0.784f, 1f);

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
}
