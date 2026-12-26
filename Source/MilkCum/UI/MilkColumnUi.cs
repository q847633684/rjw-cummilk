using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.UI;

/// <summary>产奶表列共用绘制：禁用勾选、列宽。</summary>
public static class MilkColumnUi
{
    public static int MinWidthOrDef(int baseMinWidth, PawnColumnDef def, int fallback)
        => Mathf.Max(baseMinWidth, def != null && def.width > 0 ? def.width : fallback);
}
