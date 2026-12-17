using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using UnityEngine;
using Verse;

namespace MilkCum.UI;

/// <summary>奶表列与指定窗只读行共用文案（与 PawnColumnWorker_* 口径一致）。</summary>
public static class MilkTableCellFormat
{
    public static string ProductLabel(Pawn pawn)
    {
        ThingDef milk = pawn?.MilkDef();
        return milk != null ? milk.LabelCap : "-";
    }

    public static string LactatingShort(Pawn pawn)
    {
        if (pawn == null || !pawn.IsLactating()) return "-";
        var lact = pawn.LactatingHediffComp();
        if (lact == null) return Lang.Lactating;
        if (lact.IsPermanentLactation) return Lang.Permanent;
        lact.EnsureReserveInitialized();
        if (lact.RemainingDays > 0f)
            return lact.RemainingDays.ToString("F1") + "d";
        return Lang.Lactating;
    }

    public static string FullnessText(Pawn pawn)
    {
        if (pawn == null || !pawn.IsLactating()) return "-";
        var milk = pawn.CompMilkCumMilkable();
        if (milk == null) return "-";
        float maxF = Mathf.Max(0.01f, milk.maxFullness);
        return (milk.Fullness / maxF).ToStringPercent();
    }

    public static string RemainingDaysText(Pawn pawn)
    {
        var lact = pawn?.LactatingHediffComp();
        if (lact == null) return "-";
        if (lact.IsPermanentLactation) return Lang.Permanent;
        lact.EnsureReserveInitialized();
        if (lact.RemainingDays <= 0f) return "-";
        return lact.RemainingDays.ToString("F1") + "d";
    }

    public static string EquivalentDoseText(Pawn pawn)
    {
        if (pawn == null || !pawn.IsLactating()) return "-";
        var lact = pawn.LactatingHediffComp();
        if (lact == null) return "-";
        float doses = lact.EquivalentDrugDoses;
        return doses > 0f ? doses.ToString("F1") : "-";
    }
}