using System.Collections.Generic;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using RimWorld;
using rjw;
using Verse;

namespace MilkCum.Milk.Jobs;

/// <summary>输精管结扎手术：置位睾丸 Hediff 的 vasectomized，精子活力归零（可复通）。</summary>
public class Recipe_Vasectomy : Recipe_Surgery
{
    public override bool AvailableOnNow(Thing thing, BodyPartRecord part = null)
    {
        if (thing is not Pawn pawn || !pawn.RaceProps.Humanlike || !pawn.IsAdult()) return false;
        if (GenitalStateSync.IsVasectomized(pawn)) return false;
        bool fertile = false;
        try { fertile = Genital_Helper.has_penis_fertile(pawn); }
        catch { fertile = false; }
        if (!fertile) return false;
        return base.AvailableOnNow(thing, part);
    }

    public override void ApplyOnPawn(Pawn pawn, BodyPartRecord part, Pawn billDoer, List<Thing> ingredients, Bill bill)
    {
        if (pawn == null || billDoer == null) return;
        GenitalStateSync.Sync(pawn);
        Comp_PawnAnatomy anatomy = pawn.GetAnatomyComp();
        anatomy?.SetAllVasectomized(true);
        if (pawn.health?.hediffSet?.GetFirstHediffOfDef(MilkCumDefOf.MilkCum_GenitalTestes) is Hediff_MilkCumGenitalTestes testes)
        {
            testes.vasectomized = true;
            GenitalStateSync.Sync(pawn);
            Messages.Message("MilkCum.VasectomyDone".Translate(pawn.LabelShort), pawn, MessageTypeDefOf.NeutralEvent);
            TaleRecorder.RecordTale(TaleDefOf.DidSurgery, billDoer, pawn);
        }
        else if (anatomy != null && anatomy.HasActiveNodes)
        {
            GenitalStateSync.Sync(pawn);
            Messages.Message("MilkCum.VasectomyDone".Translate(pawn.LabelShort), pawn, MessageTypeDefOf.NeutralEvent);
            TaleRecorder.RecordTale(TaleDefOf.DidSurgery, billDoer, pawn);
        }
    }
}

/// <summary>输精管复通手术：清除 vasectomized 标记并即时刷新精子活力。</summary>
public class Recipe_VasectomyReversal : Recipe_Surgery
{
    public override bool AvailableOnNow(Thing thing, BodyPartRecord part = null)
    {
        if (thing is not Pawn pawn || !pawn.RaceProps.Humanlike || !pawn.IsAdult()) return false;
        if (!GenitalStateSync.IsVasectomized(pawn)) return false;
        return base.AvailableOnNow(thing, part);
    }

    public override void ApplyOnPawn(Pawn pawn, BodyPartRecord part, Pawn billDoer, List<Thing> ingredients, Bill bill)
    {
        if (pawn == null || billDoer == null) return;
        Comp_PawnAnatomy anatomy = pawn.GetAnatomyComp();
        anatomy?.SetAllVasectomized(false);
        if (pawn.health?.hediffSet?.GetFirstHediffOfDef(MilkCumDefOf.MilkCum_GenitalTestes) is Hediff_MilkCumGenitalTestes testes)
        {
            testes.vasectomized = false;
            GenitalStateSync.Sync(pawn);
            Messages.Message("MilkCum.VasectomyReversalDone".Translate(pawn.LabelShort), pawn, MessageTypeDefOf.PositiveEvent);
            TaleRecorder.RecordTale(TaleDefOf.DidSurgery, billDoer, pawn);
        }
        else if (anatomy != null && anatomy.HasActiveNodes)
        {
            GenitalStateSync.Sync(pawn);
            Messages.Message("MilkCum.VasectomyReversalDone".Translate(pawn.LabelShort), pawn, MessageTypeDefOf.PositiveEvent);
            TaleRecorder.RecordTale(TaleDefOf.DidSurgery, billDoer, pawn);
        }
    }
}
