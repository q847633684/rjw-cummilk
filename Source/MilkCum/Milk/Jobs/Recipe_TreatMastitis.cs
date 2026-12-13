using System.Collections.Generic;
using MilkCum.Core;
using MilkCum.Milk.Helpers;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Jobs;

/// <summary>医生手术：治疗乳腺炎并降低炎症 I。</summary>
public class Recipe_TreatMastitis : Recipe_Surgery
{
    public override bool AvailableOnNow(Thing thing, BodyPartRecord part = null)
    {
        if (thing is not Pawn pawn) return false;
        if (MilkCumDefOf.MilkCum_Mastitis == null) return false;
        if (!pawn.health.hediffSet.HasHediff(MilkCumDefOf.MilkCum_Mastitis)) return false;
        return base.AvailableOnNow(thing, part);
    }

    public override void ApplyOnPawn(Pawn pawn, BodyPartRecord part, Pawn billDoer, List<Thing> ingredients, Bill bill)
    {
        if (pawn == null) return;
        var hediffs = pawn.health.hediffSet.hediffs;
        for (int i = hediffs.Count - 1; i >= 0; i--)
        {
            Hediff mastitis = hediffs[i];
            if (mastitis.def != MilkCumDefOf.MilkCum_Mastitis) continue;
            if (mastitis.Severity <= 0.35f)
                pawn.health.RemoveHediff(mastitis);
            else
                mastitis.Severity = Mathf.Max(0.05f, mastitis.Severity - 0.45f);
        }
        pawn.CompMilkCumMilkable()?.PruneMastitisInflamedSides();
        pawn.LactatingHediffComp()?.ReduceInflammation(0.4f);
        if (billDoer != null)
            TaleRecorder.RecordTale(TaleDefOf.DidSurgery, billDoer, pawn);
    }
}
