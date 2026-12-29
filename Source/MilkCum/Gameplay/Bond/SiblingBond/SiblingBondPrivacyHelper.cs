using System.Collections.Generic;
using Cumpilation.Leaking;
using RimWorld;
using Verse;

namespace MilkCum.Milk.SiblingBond;

/// <summary>#51：他人在场时拒绝主动更衣/裸露（私密卧室或与伴侣独处除外）。</summary>
public static class SiblingBondPrivacyHelper
{
    static readonly List<Pawn> ExcludeScratch = new();

    public static bool CanVoluntarilyChangeClothes(Pawn pawn)
    {
        if (pawn?.Map == null) return true;
        if (!SiblingBondUtility.TryGetAdultSiblingPartner(pawn, out Pawn partner)) return true;
        if (SiblingBondEnvironmentHelper.IsPrivateSiblingBedroom(pawn, partner)) return true;
        ExcludeScratch.Clear();
        ExcludeScratch.Add(pawn);
        ExcludeScratch.Add(partner);
        if (!LeakCum_PrivacyUtil.CanSeeDeflateSpot(ExcludeScratch, pawn.Position, pawn.Map, out _))
            return true;
        if (!SiblingBondState.IsContractActive(pawn, partner)
            && SiblingBondState.GetStage(pawn, partner) < SiblingBondStage.Bonded)
            return true;
        return false;
    }
}