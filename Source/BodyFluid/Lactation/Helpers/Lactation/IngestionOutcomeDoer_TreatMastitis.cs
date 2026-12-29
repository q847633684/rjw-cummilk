using BodyFluid.Core;
using RimWorld;
using UnityEngine;
using Verse;

namespace BodyFluid.Lactation;

/// <summary>涂抹/服用乳腺炎药膏：降低炎症与乳腺炎严重度。</summary>
public class IngestionOutcomeDoer_TreatMastitis : IngestionOutcomeDoer
{
    public float inflammationReduce = 0.25f;
    public float mastitisSeverityReduce = 0.2f;

    protected override void DoIngestionOutcomeSpecial(Pawn pawn, Thing ingested, int ingestedCount)
    {
        if (pawn?.health?.hediffSet == null) return;
        pawn.LactatingHediffComp()?.ReduceInflammation(inflammationReduce * Mathf.Max(1, ingestedCount));
        if (BodyFluidDefOf.BodyFluid_Mastitis == null) return;
        var hediffs = pawn.health.hediffSet.hediffs;
        float reduce = mastitisSeverityReduce * Mathf.Max(1, ingestedCount);
        for (int i = hediffs.Count - 1; i >= 0; i--)
        {
            Hediff h = hediffs[i];
            if (h.def != BodyFluidDefOf.BodyFluid_Mastitis) continue;
            h.Severity = Mathf.Max(0f, h.Severity - reduce);
            if (h.Severity < 0.05f)
                pawn.health.RemoveHediff(h);
        }
        pawn.Comp_BodyFluidMilkable()?.PruneMastitisInflamedSides();
    }
}
