using RimWorld;
using Verse;
using MilkCum.Milk.Helpers;

namespace MilkCum.UI;
public class PawnColumnWorker_MilkFullness : PawnColumnWorker_Text
{
    protected override string GetTextFor(Pawn pawn)
    {
        if (!pawn.IsLactating()) { return "-"; }
        var hediff = pawn.health?.hediffSet?.GetFirstHediffOfDef(HediffDefOf.Lactating);
        var comp = hediff?.TryGetComp<HediffComp_EqualMilkingLactating>();
        return comp != null ? comp.Charge.ToStringPercent() : "-";
    }
}