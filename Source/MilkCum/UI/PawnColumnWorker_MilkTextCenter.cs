using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.UI;

/// <summary>产奶表文本列：单元格居中，与居中表头对齐。</summary>
public abstract class PawnColumnWorker_MilkTextCenter : PawnColumnWorker_Text
{
    public override void DoCell(Rect rect, Pawn pawn, PawnTable table)
    {
        Rect cell = new(rect.x, rect.y, rect.width, Mathf.Min(rect.height, 30f));
        string text = GetTextFor(pawn);
        if (text == null) return;
        Text.Font = GameFont.Small;
        Text.Anchor = TextAnchor.MiddleCenter;
        Text.WordWrap = false;
        Widgets.Label(cell, text);
        Text.WordWrap = true;
        Text.Anchor = TextAnchor.UpperLeft;
        string tip = GetTip(pawn);
        if (!tip.NullOrEmpty())
            TooltipHandler.TipRegion(cell, tip);
    }

    public override int GetMinWidth(PawnTable table)
        => Mathf.Max(base.GetMinWidth(table), def.width > 0 ? def.width : 56);
}
