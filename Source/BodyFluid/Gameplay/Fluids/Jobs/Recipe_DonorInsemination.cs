using System.Collections.Generic;
using BodyFluid.RJW;
using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Fluids;

/// <summary>医生手术：消耗供体授精管，医疗技能提高受孕率、降低感染。</summary>
public class Recipe_DonorInsemination : Recipe_Surgery
{
    public override bool AvailableOnNow(Thing thing, BodyPartRecord part = null)
    {
        if (thing is not Pawn pawn || pawn.Dead) return false;
        return base.AvailableOnNow(thing, part);
    }

    public override void ApplyOnPawn(Pawn pawn, BodyPartRecord part, Pawn billDoer, List<Thing> ingredients, Bill bill)
    {
        if (pawn == null || billDoer == null || pawn.Dead) return;
        Comp_DonorSemen sample = FindDonorSample(ingredients);
        if (sample == null) return;

        if (RjwInseminationHelper.TryInseminate(pawn, sample, billDoer))
            Messages.Message("BodyFluid.InseminationSuccess".Translate(pawn.LabelShort), pawn, MessageTypeDefOf.PositiveEvent);
        else
            Messages.Message("BodyFluid.InseminationFail".Translate(pawn.LabelShort), pawn, MessageTypeDefOf.RejectInput);

        DonorInseminationInfectionUtility.TryRollInfection(pawn, DonorInseminationInfectionUtility.SurgeryInfectionChance(billDoer));

        TaleRecorder.RecordTale(TaleDefOf.DidSurgery, billDoer, pawn);
    }

    static Comp_DonorSemen FindDonorSample(List<Thing> ingredients)
    {
        if (ingredients == null) return null;
        for (int i = 0; i < ingredients.Count; i++)
        {
            Comp_DonorSemen comp = ingredients[i]?.TryGetComp<Comp_DonorSemen>();
            if (comp != null) return comp;
        }
        return null;
    }
}