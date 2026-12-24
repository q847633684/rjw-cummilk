using MilkCum.Core;
using MilkCum.Milk.Helpers;
using MilkCum.RJW;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.SiblingBond;

/// <summary>亲密生理响应（#32–#33，仅双方成年同胞伴侣）。</summary>
public static class SiblingPhysiologyHelper
{
    public static void OnIntimateInteraction(Pawn a, Pawn b)
    {
        if (!SiblingBondUtility.IsAdultSiblingRomancePair(a, b)) return;
        TryNaturalLactationStimulus(a);
        TryNaturalLactationStimulus(b);
        SiblingBondSocialHelper.OnIntimateSocial(a, b);
        GameComponent_SiblingBond.Instance?.RecordArchive(ArchiveCodes.Intimacy, a, b);
    }

    public static float SexFluidAmountMultiplier(Pawn a, Pawn b)
    {
        if (!SiblingBondUtility.IsAdultSiblingRomancePair(a, b)) return 1f;
        float m = Mathf.Clamp(MilkCumSettings.siblingPartnerFluidAmountMult, 1f, 2f);
        return m;
    }

    static void TryNaturalLactationStimulus(Pawn pawn)
    {
        if (!MilkCumSettings.siblingPartnerNaturalLactationEnabled) return;
        if (RjwBondageHelper.IsBreastChastityLocked(pawn)) return;
        if (pawn.GetBreastPoolEntries() is not { Count: > 0 }) return;
        if (!Rand.Chance(MilkCumSettings.siblingPartnerNaturalLactationChance)) return;
        var lact = pawn.LactatingHediffComp();
        if (lact != null)
            lact.AddReserveDays(0.2f);
        else
            RJWSexAndFertility.ApplyPostSexLetdownBoost(pawn, true, 0.5f);
    }
}