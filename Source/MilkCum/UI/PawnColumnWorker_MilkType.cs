using RimWorld;
using UnityEngine;
using Verse;
using MilkCum.Milk.Helpers;
using System.Collections.Generic;

namespace MilkCum.UI;
public class PawnColumnWorker_MilkType : PawnColumnWorker_Icon
{
    /// <summary>按 thingIDNumber 缓存，避免强引用 Pawn 导致换档/死亡泄漏。</summary>
    private static readonly Dictionary<int, Texture2D> IconCache = new();

    /// <summary>RISK-04：新开局/读档时清空静态图标缓存，防止跨档 thingID 碰撞。</summary>
    internal static void ClearTransientCaches() => IconCache.Clear();
    protected override Texture2D GetIconFor(Pawn pawn)
    {
        if (pawn == null) return null;
        int id = pawn.thingIDNumber;
        if (IconCache.TryGetValue(id, out Texture2D icon)) return icon;
        icon = pawn.MilkDef()?.uiIcon;
        IconCache[id] = icon;
        return icon;
    }
    protected override string GetHeaderTip(PawnTable table)
    {
        return Lang.MilkType + "\n\n" + Lang.MilkTypeDesc + "\n\n" + base.GetHeaderTip(table);
    }
    protected override string GetIconTip(Pawn pawn)
    {
        return pawn.MilkDef()?.LabelCap;
    }
    protected override void ClickedIcon(Pawn pawn)
    {
        base.ClickedIcon(pawn);
        ThingDef milkDef = pawn.MilkDef();
        if (milkDef == null) return;
        // 不打开 Dialog_InfoCard(milkDef)：该窗口在部分环境下会因内部列表 index 越界抛错。产奶类型用 MessageBox。见 记忆库/要点.md。
        string desc = milkDef.description ?? milkDef.LabelCap;
        Find.WindowStack.Add(new Dialog_MessageBox(desc, "OK", null, null, null, milkDef.LabelCap));
    }
    /// <summary>
    /// Called once on table dirty, clear cache
    /// </summary>
    public override int GetMinHeaderHeight(PawnTable table)
    {
        IconCache.Clear();
        return base.GetMinHeaderHeight(table);
    }

    public override int GetMinWidth(PawnTable table)
        => MilkColumnUi.MinWidthOrDef(base.GetMinWidth(table), def, 64);
}
