using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;

namespace MilkCum.UI;

/// <summary>奶表格中显示泌乳剩余天数。</summary>
public class PawnColumnWorker_MilkRemainingDays : PawnColumnWorker_MilkTextCenter
{
    protected override string GetTextFor(Pawn pawn)
    {
        var comp = pawn.LactatingHediffComp();
        if (comp == null) return "-";
        if (comp.IsPermanentLactation) return Lang.Permanent;
        comp.EnsureReserveInitialized();
        if (comp.RemainingDays <= 0f) return "-";
        return comp.RemainingDays.ToString("F1") + "d";
    }

    public override int Compare(Pawn a, Pawn b) => SortValue(a).CompareTo(SortValue(b));

    static float SortValue(Pawn pawn)
    {
        var comp = pawn.LactatingHediffComp();
        if (comp == null) return -1f;
        if (comp.IsPermanentLactation) return float.PositiveInfinity;
        comp.EnsureReserveInitialized();
        if (comp.RemainingDays <= 0f) return -1f;
        return comp.RemainingDays;
    }
}
