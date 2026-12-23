using MilkCum.Milk.Fluids;
using RimWorld;
using Verse;

namespace MilkCum.Milk.Comps;

public class StatPart_CatheterLinkWorkSpeed : StatPart
{
    public override void TransformValue(StatRequest req, ref float val)
    {
        if (req.Thing is not Pawn pawn) return;
        if (!CatheterLinkUtility.TryGetActiveLink(pawn, out Pawn partner) || partner == null) return;
        if (pawn.Map == null || pawn.Map != partner.Map) return;
        val *= 1.08f;
    }

    public override string ExplanationPart(StatRequest req)
    {
        if (req.Thing is not Pawn pawn) return null;
        if (!CatheterLinkUtility.TryGetActiveLink(pawn, out _)) return null;
        return "MilkCum.CatheterLinkWorkSpeed".Translate() + ": x108%";
    }
}
