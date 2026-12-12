using MilkCum.Core;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Helpers;

/// <summary>涂抹/服用乳腺炎药膏：降低炎症与乳腺炎严重度。</summary>
public class IngestionOutcomeDoer_TreatMastitis : IngestionOutcomeDoer
{
    public float inflammationReduce = 0.25f;
    public float mastitisSeverityReduce = 0.2f;

    protected override void DoIngestionOutcomeSpecial(Pawn pawn, Thing ingested, int ingestedCount)
    {
        if (pawn?.health?.hediffSet == null) return;
        pawn.LactatingHediffComp()?.ReduceInflammation(inflammationReduce * Mathf.Max(1, ingestedCount));
        if (MilkCumDefOf.MilkCum_Mastitis == null) return;
        var h = pawn.health.hediffSet.GetFirstHediffOfDef(MilkCumDefOf.MilkCum_Mastitis);
        if (h == null) return;
        h.Severity = Mathf.Max(0f, h.Severity - mastitisSeverityReduce * Mathf.Max(1, ingestedCount));
        if (h.Severity < 0.05f)
            pawn.health.RemoveHediff(h);
    }
}
