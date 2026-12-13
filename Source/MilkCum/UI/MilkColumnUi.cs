using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.UI;

/// <summary>产奶表列共用绘制：禁用勾选、列宽。</summary>
public static class MilkColumnUi
{
    public static int MinWidthOrDef(int baseMinWidth, PawnColumnDef def, int fallback)
        => Mathf.Max(baseMinWidth, def != null && def.width > 0 ? def.width : fallback);

    /// <summary>居中禁用 Checkbox；可选悬停 tip。</summary>
    public static void DoDisabledCheckbox(Rect rect, PawnColumnDef def, bool checkOn, string tip = null)
    {
        Vector2 topLeft = new(rect.x + ((rect.width - 24f) / 2f), rect.y + 3f);
        bool value = checkOn;
        Widgets.Checkbox(topLeft, ref value, 24f, disabled: true, def?.paintable ?? false);
        if (tip.NullOrEmpty()) return;
        Rect tipRect = new(topLeft.x, topLeft.y, 24f, 24f);
        if (Mouse.IsOver(tipRect))
            TooltipHandler.TipRegion(tipRect, tip);
    }
}
