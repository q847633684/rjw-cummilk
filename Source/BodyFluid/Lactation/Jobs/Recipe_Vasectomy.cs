using System.Collections.Generic;
using BodyFluid.Core;
using RimWorld;
using rjw;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>输精管结扎手术：置位睾丸 Hediff 的 vasectomized，精子活力归零（可复通）。</summary>
public class Recipe_Vasectomy : Recipe_Surgery
{
    public override bool AvailableOnNow(Thing thing, BodyPartRecord part = null)
    {
        if (thing is not Pawn pawn || !pawn.RaceProps.Humanlike) return false;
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
        Comp_PawnAnatomy anatomy = pawn.GetAnatomyComp();
        anatomy?.SyncFromRjwParts();
        if (anatomy == null || !anatomy.HasActiveNodes) return;
        anatomy.SetAllVasectomized(true);
        GenitalStateSync.Sync(pawn);
        Messages.Message("BodyFluid.VasectomyDone".Translate(pawn.LabelShort), pawn, MessageTypeDefOf.NeutralEvent);
        TaleRecorder.RecordTale(TaleDefOf.DidSurgery, billDoer, pawn);
    }
}

/// <summary>输精管复通手术：清除 Comp_PawnAnatomy 输精管结扎标记并即时刷新精子活力。</summary>
public class Recipe_VasectomyReversal : Recipe_Surgery
{
    public override bool AvailableOnNow(Thing thing, BodyPartRecord part = null)
    {
        if (thing is not Pawn pawn || !pawn.RaceProps.Humanlike) return false;
        if (!GenitalStateSync.IsVasectomized(pawn)) return false;
        return base.AvailableOnNow(thing, part);
    }

    public override void ApplyOnPawn(Pawn pawn, BodyPartRecord part, Pawn billDoer, List<Thing> ingredients, Bill bill)
    {
        if (pawn == null || billDoer == null) return;
        Comp_PawnAnatomy anatomy = pawn.GetAnatomyComp();
        anatomy?.SyncFromRjwParts();
        if (anatomy == null || !anatomy.HasActiveNodes) return;
        anatomy.SetAllVasectomized(false);
        GenitalStateSync.Sync(pawn);
        Messages.Message("BodyFluid.VasectomyReversalDone".Translate(pawn.LabelShort), pawn, MessageTypeDefOf.PositiveEvent);
        TaleRecorder.RecordTale(TaleDefOf.DidSurgery, billDoer, pawn);
    }
}
