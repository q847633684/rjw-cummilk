using Cumpilation.Common;
using Cumpilation.Cumflation;
using MilkCum.Milk.Comps;
using MilkCum.RJW;
using RimWorld;
using rjw;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Helpers;

/// <summary>大剂量精液灌注注射器逻辑：注入 Cumflation + 记录 FluidSource + 尝试自然受孕。</summary>
public static class SemenInjectionHelper
{
    public const float InjectionCumflationSeverity = 0.30f;
    public const float InjectionFluidAmount = 200f; // 10 份 × 20 fluid

    public static bool CanReceiveInjection(Pawn recipient)
    {
        if (recipient == null || recipient.Dead || !RjwInseminationHelper.PassesRomanceAgeGate(recipient)) return false;
        try { return Genital_Helper.has_vagina(recipient); }
        catch { return false; }
    }

    public static bool ApplyInjection(Pawn recipient, Comp_DonorSemen sample, Pawn medic, out bool pregnant)
    {
        pregnant = false;
        if (!CanReceiveInjection(recipient) || sample == null) return false;
        if (sample.donor != null && !RjwInseminationHelper.PassesRomanceAgeGate(sample.donor)) return false;

        Hediff cumf = CumflationUtility.GetOrCreateCumflationHediff(recipient);
        if (cumf != null)
        {
            cumf.Severity = Mathf.Min(1.05f, cumf.Severity + InjectionCumflationSeverity);
            FluidUtility.StoreFluidSource(cumf, sample.donor, Cumpilation.DefOfs.Cum, InjectionFluidAmount);
            if (cumf.Severity >= 0.6f)
                CumflationUtility.GiveCumflationThoughts(recipient);
            if (cumf.Severity > 1.01f)
                CumflationUtility.TryQueueOverflowingCumflation(recipient);
            MilkCum.Compat.RjwGenesCompat.NotifyExternalInflation(recipient);
        }

        if (sample.EffectiveVitality() > 0.001f)
            pregnant = RjwInseminationHelper.TryInseminate(recipient, sample, medic);
        else
            MilkCum.Compat.AciLactationCompat.NotifyBloodlineInsemination(recipient, sample.donor);

        MilkCum.Compat.IdeoCompat.NotifySemenInfusion(recipient, sample.donor);
        GenitalStateSync.Sync(recipient);
        return true;
    }
}

public class IngestionOutcomeDoer_SemenInjection : IngestionOutcomeDoer
{
    protected override void DoIngestionOutcomeSpecial(Pawn pawn, Thing ingested, int ingestedCount)
    {
        if (pawn == null || ingested == null || !RjwInseminationHelper.PassesRomanceAgeGate(pawn)) return;
        var donor = ingested.TryGetComp<Comp_DonorSemen>();
        if (donor == null) return;
        if (!SemenInjectionHelper.ApplyInjection(pawn, donor, null, out bool pregnant))
        {
            Messages.Message("MilkCum.SemenInjectionNoVagina".Translate(pawn.LabelShort), pawn, MessageTypeDefOf.RejectInput);
            return;
        }

        string msgKey = pregnant ? "MilkCum.SemenInjectionSuccessPregnant" : "MilkCum.SemenInjectionSuccess";
        Messages.Message(msgKey.Translate(pawn.LabelShort), pawn, MessageTypeDefOf.PositiveEvent);
        DonorInseminationInfectionUtility.TryRollInfection(pawn, DonorInseminationInfectionUtility.SelfIngestInfectionChance);
    }
}
