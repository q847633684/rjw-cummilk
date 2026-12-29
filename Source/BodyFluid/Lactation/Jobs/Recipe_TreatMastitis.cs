using System.Collections.Generic;
using BodyFluid.Core;
using RimWorld;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>医生手术：按目标部位单侧精准治疗乳腺炎并降低炎症 I（兼容旧无部位调用）。</summary>
public class Recipe_TreatMastitis : Recipe_Surgery
{
    public override IEnumerable<BodyPartRecord> GetPartsToApplyOn(Pawn pawn, RecipeDef recipe)
    {
        if (pawn?.health?.hediffSet?.hediffs == null || BodyFluidDefOf.BodyFluid_Mastitis == null)
            yield break;
        var seen = new HashSet<BodyPartRecord>();
        var hediffs = pawn.health.hediffSet.hediffs;
        for (int i = 0; i < hediffs.Count; i++)
        {
            Hediff h = hediffs[i];
            if (h.def != BodyFluidDefOf.BodyFluid_Mastitis || h.Part == null) continue;
            if (seen.Add(h.Part))
                yield return h.Part;
        }
    }

    public override bool AvailableOnNow(Thing thing, BodyPartRecord part = null)
    {
        if (thing is not Pawn pawn || pawn.health?.hediffSet == null) return false;
        if (BodyFluidDefOf.BodyFluid_Mastitis == null) return false;
        if (part != null)
        {
            var hediffs = pawn.health.hediffSet.hediffs;
            for (int i = 0; i < hediffs.Count; i++)
            {
                if (hediffs[i].def == BodyFluidDefOf.BodyFluid_Mastitis && hediffs[i].Part == part)
                    return base.AvailableOnNow(thing, part);
            }
            return false;
        }
        if (!pawn.health.hediffSet.HasHediff(BodyFluidDefOf.BodyFluid_Mastitis)) return false;
        return base.AvailableOnNow(thing, part);
    }

    public override void ApplyOnPawn(Pawn pawn, BodyPartRecord part, Pawn billDoer, List<Thing> ingredients, Bill bill)
    {
        if (pawn?.health?.hediffSet == null) return;
        var hediffs = pawn.health.hediffSet.hediffs;
        bool treatedAny = false;
        for (int i = hediffs.Count - 1; i >= 0; i--)
        {
            Hediff mastitis = hediffs[i];
            if (mastitis.def != BodyFluidDefOf.BodyFluid_Mastitis) continue;
            if (part != null && mastitis.Part != part) continue;
            treatedAny = true;
            if (mastitis.Severity <= 0.35f)
                pawn.health.RemoveHediff(mastitis);
            else
                mastitis.Severity = Mathf.Max(0.05f, mastitis.Severity - 0.45f);
        }
        pawn.Comp_BodyFluidMilkable()?.PruneMastitisInflamedSides();
        if (treatedAny)
            pawn.LactatingHediffComp()?.ReduceInflammation(0.4f);
        if (billDoer != null)
            TaleRecorder.RecordTale(TaleDefOf.DidSurgery, billDoer, pawn);
    }
}
