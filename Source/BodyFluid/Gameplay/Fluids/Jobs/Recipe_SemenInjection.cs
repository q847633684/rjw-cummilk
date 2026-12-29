using System.Collections.Generic;
using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Fluids;

/// <summary>医生手术：使用精液灌注注射器向成人注入精液并尝试受孕。</summary>
public class Recipe_SemenInjection : Recipe_Surgery
{
    public override bool AvailableOnNow(Thing thing, BodyPartRecord part = null)
    {
        if (thing is not Pawn pawn) return false;
        if (!SemenInjectionHelper.CanReceiveInjection(pawn)) return false;
        return base.AvailableOnNow(thing, part);
    }

    public override void ApplyOnPawn(Pawn pawn, BodyPartRecord part, Pawn billDoer, List<Thing> ingredients, Bill bill)
    {
        if (pawn == null || billDoer == null) return;
        Comp_DonorSemen sample = FindDonorSample(ingredients);
        if (sample == null) return;

        if (!SemenInjectionHelper.ApplyInjection(pawn, sample, billDoer, out bool pregnant))
        {
            Messages.Message("BodyFluid.SemenInjectionNoVagina".Translate(pawn.LabelShort), pawn, MessageTypeDefOf.RejectInput);
            return;
        }

        string msgKey = pregnant ? "BodyFluid.SemenInjectionSuccessPregnant" : "BodyFluid.SemenInjectionSuccess";
        Messages.Message(msgKey.Translate(pawn.LabelShort), pawn, MessageTypeDefOf.PositiveEvent);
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
