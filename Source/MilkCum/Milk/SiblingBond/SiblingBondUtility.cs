using MilkCum.ACI.Core.Mod;
using MilkCum.ACI.Core.Utilities;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;

namespace MilkCum.Milk.SiblingBond;

/// <summary>成年同胞伴侣统一关系门槛与阶段查询（禁止其它模块重复写判断）。</summary>
public static class SiblingBondUtility
{
    public const int BondedMinDaysTogether = 60;
    public const int KeyMilestoneDays = 15;
    public const int ReunionAwayDays = 2;
    public const int GoodwillBondedThreshold = 60;

    public static bool FeatureEnabled
        => ACIMod.Settings?.allowSiblings == true;

    public static bool IsSiblingRelation(Pawn a, Pawn b)
    {
        if (a?.relations == null || b?.relations == null) return false;
        return a.relations.DirectRelationExists(PawnRelationDefOf.Sibling, b)
            || a.relations.DirectRelationExists(PawnRelationDefOf.HalfSibling, b)
            || b.relations.DirectRelationExists(PawnRelationDefOf.Sibling, a)
            || b.relations.DirectRelationExists(PawnRelationDefOf.HalfSibling, a);
    }

    public static bool IsAdultHumanlike(Pawn p)
        => p != null && !p.Dead && !p.Destroyed && p.RaceProps.Humanlike && p.IsAdult()
            && PawnHelper.IsValidForRomance(p);

    public static bool IsAdultSiblingRomancePair(Pawn a, Pawn b)
    {
        if (!FeatureEnabled) return false;
        if (!IsAdultHumanlike(a) || !IsAdultHumanlike(b) || a == b) return false;
        if (!IsSiblingRelation(a, b)) return false;
        return LovePartnerRelationUtility.LovePartnerRelationExists(a, b);
    }

    /// <summary>返回 map 上已确立恋爱关系的成年同胞伴侣（优先好感最高）。</summary>
    public static bool TryGetAdultSiblingPartner(Pawn pawn, out Pawn partner)
    {
        partner = null;
        if (!FeatureEnabled || !IsAdultHumanlike(pawn)) return false;
        Pawn best = LovePartnerRelationUtility.ExistingMostLikedLovePartner(pawn, false);
        if (best != null && IsAdultSiblingRomancePair(pawn, best))
        {
            partner = best;
            return true;
        }
        if (pawn.relations == null) return false;
        float bestOp = float.MinValue;
        foreach (DirectPawnRelation rel in pawn.relations.DirectRelations)
        {
            if (rel?.otherPawn == null) continue;
            if (rel.def != PawnRelationDefOf.Spouse && rel.def != PawnRelationDefOf.Lover
                && rel.def != PawnRelationDefOf.Fiance) continue;
            Pawn other = rel.otherPawn;
            if (!IsAdultSiblingRomancePair(pawn, other)) continue;
            float op = pawn.relations.OpinionOf(other);
            if (op > bestOp)
            {
                bestOp = op;
                best = other;
            }
        }
        if (best != null)
        {
            partner = best;
            return true;
        }
        return false;
    }

    public static long GetPairKey(int idA, int idB)
    {
        int lo = idA < idB ? idA : idB;
        int hi = idA < idB ? idB : idA;
        return ((long)lo << 32) | (uint)hi;
    }

    public static long GetPairKey(Pawn a, Pawn b)
        => GetPairKey(a.thingIDNumber, b.thingIDNumber);

    public static SiblingBondStage GetBondStage(Pawn a, Pawn b)
    {
        if (!IsAdultSiblingRomancePair(a, b)) return SiblingBondStage.None;
        if (!FeatureEnabled) return SiblingBondStage.Suspended;
        var gc = GameComponent_SiblingBond.Instance;
        if (gc == null) return SiblingBondStage.Basic;
        return gc.GetStage(a, b);
    }

    public static float GetCareBonus(Pawn caretaker, Pawn patient)
    {
        float b = CarePriorityBonus(caretaker, patient);
        var gc = GameComponent_SiblingBond.Instance;
        if (gc == null || b <= 0f) return b;
        if (gc.TryGet(caretaker, patient, out GameComponent_SiblingBond.PairRecord rec) && rec.rescueCount >= 3)
            b += 0.75f;
        return b;
    }

    public static bool HoldsPartnerHolokey(Pawn holder, Pawn wearer)
    {
        if (holder == null || wearer == null || holder == wearer) return false;
        if (wearer.apparel?.WornApparel == null) return false;
        for (int i = 0; i < wearer.apparel.WornApparel.Count; i++)
        {
            Apparel ap = wearer.apparel.WornApparel[i];
            if (ap != null && AccessGate.HoldsLockedGearKey(holder, ap))
                return true;
        }
        return false;
    }

    public static bool MutualHolokeys(Pawn a, Pawn b)
        => HoldsPartnerHolokey(a, b) && HoldsPartnerHolokey(b, a);

    public static float CarePriorityBonus(Pawn caretaker, Pawn patient)
        => IsAdultSiblingRomancePair(caretaker, patient) ? 1.5f : 0f;
}