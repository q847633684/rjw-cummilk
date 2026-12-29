using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.ACI.Systems.Ideology;

/// <summary>#23「闭环宗族」进阶教义：检测与社交修正。</summary>
public static class SiblingBondIdeologyHelper
{
    public const string ClosedCirclePrecept = "ACI_ClosedKinCircle_Advanced";

    public static bool HasClosedCircle(Pawn pawn)
    {
        if (pawn?.ideo?.Ideo == null) return false;
        foreach (Precept p in pawn.ideo.Ideo.PreceptsListForReading)
        {
            if (p?.def?.defName == ClosedCirclePrecept) return true;
        }
        return false;
    }

    public static float OutsiderMarriageRomanceFactor(Pawn initiator, Pawn target)
    {
        if (initiator == null || target == null) return 1f;
        if (!HasClosedCircle(initiator)) return 1f;
        if (SiblingBondUtility.TryGetAdultSiblingPartner(initiator, out Pawn partner) && partner == target)
            return 1.2f;
        if (!initiator.relations.DirectRelationExists(PawnRelationDefOf.Spouse, target)
            && !initiator.relations.DirectRelationExists(PawnRelationDefOf.Lover, target))
            return 0.35f;
        return 1f;
    }

    public static float TwinBedroomComfortBonus(Pawn a, Pawn b)
    {
        if (!HasClosedCircle(a) && !HasClosedCircle(b)) return 0f;
        if (!SiblingBondUtility.IsAdultSiblingRomancePair(a, b)) return 0f;
        if (!SiblingBondEnvironmentHelper.IsPrivateSiblingBedroom(a, b)) return 0f;
        return 0.06f;
    }
}