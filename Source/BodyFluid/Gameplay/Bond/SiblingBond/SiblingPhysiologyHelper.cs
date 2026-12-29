using BodyFluid.Core;
using BodyFluid.RJW;
using RimWorld;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Gear;

namespace BodyFluid.Bond;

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
        float m = Mathf.Clamp(BodyFluidSettings.siblingPartnerFluidAmountMult, 1f, 2f);
        return m * BodyFluid.Compat.SiblingGenesCompat.GetFluidLimitBonusMult(a, b);
    }

    static void TryNaturalLactationStimulus(Pawn pawn)
    {
        if (!BodyFluidSettings.siblingPartnerNaturalLactationEnabled) return;
        if (RjwBondageHelper.IsBreastChastityLocked(pawn)) return;
        if (!pawn.HasBreastPoolEntries()) return;
        float resMult = SiblingBondUtility.TryGetAdultSiblingPartner(pawn, out Pawn partner)
            ? BodyFluid.Compat.SiblingGenesCompat.SharedLactationResonanceMultiplier(pawn, partner)
            : 1f;
        if (!Rand.Chance(Mathf.Clamp01(BodyFluidSettings.siblingPartnerNaturalLactationChance * resMult))) return;
        var lact = pawn.LactatingHediffComp();
        if (lact != null)
            lact.AddReserveDays(0.2f);
        else
            RJWSexAndFertility.ApplyPostSexLetdownBoost(pawn, true, 0.5f);
    }
}