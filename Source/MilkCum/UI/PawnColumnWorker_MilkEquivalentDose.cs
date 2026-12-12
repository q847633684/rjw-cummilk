using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;

namespace MilkCum.UI;

/// <summary>殖民者列：当前等效剂量（只读，由 Severity 推导）。</summary>
public class PawnColumnWorker_MilkEquivalentDose : PawnColumnWorker_MilkTextCenter
{
    protected override string GetTextFor(Pawn pawn)
    {
        float v = SortValue(pawn);
        if (v < 0f) return "-";
        return v.ToString("F1");
    }

    public override int Compare(Pawn a, Pawn b) => SortValue(a).CompareTo(SortValue(b));

    static float SortValue(Pawn pawn)
    {
        if (pawn == null || !pawn.IsLactating()) return -1f;
        var comp = pawn.LactatingHediffComp();
        if (comp == null) return -1f;
        float doses = comp.EquivalentDrugDoses;
        return doses > 0f ? doses : -1f;
    }
}
