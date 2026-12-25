using MilkCum.Milk.Fluids;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Comps;

public class StatPart_CatheterLinkWorkSpeed : StatPart
{
    static float ResolveMult(Pawn pawn)
    {
        float days = CatheterLinkUtility.GetLinkDays(pawn);
        if (days >= CatheterLinkUtility.MilestoneDays15) return 1.12f;
        if (days >= CatheterLinkUtility.MilestoneDays7) return 1.10f;
        return 1.08f;
    }

    public override void TransformValue(StatRequest req, ref float val)
    {
        if (req.Thing is not Pawn pawn) return;
        if (!CatheterLinkUtility.TryGetActiveLink(pawn, out Pawn partner) || partner == null) return;
        if (pawn.Map == null || pawn.Map != partner.Map) return;
        val *= ResolveMult(pawn);
    }

    public override string ExplanationPart(StatRequest req)
    {
        if (req.Thing is not Pawn pawn) return null;
        if (!CatheterLinkUtility.TryGetActiveLink(pawn, out _)) return null;
        return "MilkCum.CatheterLinkWorkSpeed.StatDynamic".Translate(Mathf.RoundToInt(ResolveMult(pawn) * 100f));
    }
}
