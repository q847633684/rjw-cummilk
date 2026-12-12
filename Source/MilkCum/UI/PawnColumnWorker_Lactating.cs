using RimWorld;
using UnityEngine;
using Verse;
using MilkCum.Milk.Helpers;

namespace MilkCum.UI;

[StaticConstructorOnStartup]
public class PawnColumnWorker_Lactating : PawnColumnWorker_Icon
{
    private static readonly Texture2D icon = ContentFinder<Texture2D>.Get("UI/Icons/LifeStage/Young", false);

    protected override Texture2D GetIconFor(Pawn pawn)
    {
        if (!pawn.IsLactating()) return null;
        return icon;
    }

    protected override Color GetIconColor(Pawn pawn)
    {
        var comp = pawn.LactatingHediffComp();
        if (comp == null) return Color.white;
        if (comp.IsPermanentLactation) return new Color(0.65f, 0.4f, 0.9f);
        // 与池模型一致：按剩余天数，勿用原版 Severity
        comp.EnsureReserveInitialized();
        if (comp.RemainingDays >= 1f) return Color.red;
        return Color.blue;
    }

    protected override string GetIconTip(Pawn pawn)
    {
        var comp = pawn.LactatingHediffComp();
        if (comp == null) return null;
        if (comp.IsPermanentLactation)
            return Lang.Lactating + "(" + Lang.Permanent + ")";
        comp.EnsureReserveInitialized();
        if (comp.RemainingDays > 0f)
            return Lang.Lactating + " · " + comp.RemainingDays.ToString("F1") + "d";
        return Lang.Lactating;
    }

    public override int GetMinWidth(PawnTable table)
        => Mathf.Max(base.GetMinWidth(table), def.width > 0 ? def.width : 64);
}
