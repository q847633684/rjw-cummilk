using RimWorld;
using Verse;

namespace BodyFluid.Bond;

/// <summary>统一资格入口：阶段 / 状态 / 双向情感（其余模块禁止重复写关系判断）。</summary>
public static class SiblingBondState
{
    public static bool PassesGlobalSwitch => SiblingBondUtility.FeatureEnabled;

    public static bool PassesRelationGate(Pawn a, Pawn b)
        => SiblingBondUtility.IsAdultSiblingRomancePair(a, b);

    public static bool PassesEventGate(Pawn a, Pawn b, SiblingBondStage minStage = SiblingBondStage.Basic)
    {
        if (!PassesGlobalSwitch || !PassesRelationGate(a, b)) return false;
        SiblingBondStatus st = GetStatus(a, b);
        if (st is SiblingBondStatus.Suspended or SiblingBondStatus.Separated) return false;
        if (st == SiblingBondStatus.Memorial) return false;
        return GetStage(a, b) >= minStage;
    }

    public static SiblingBondStage GetStage(Pawn a, Pawn b)
    {
        if (!PassesRelationGate(a, b)) return SiblingBondStage.None;
        if (!PassesGlobalSwitch) return SiblingBondStage.Suspended;
        return GameComponent_SiblingBond.Instance?.GetStage(a, b) ?? SiblingBondStage.Basic;
    }

    public static SiblingBondStatus GetStatus(Pawn a, Pawn b)
    {
        if (!PassesGlobalSwitch) return SiblingBondStatus.Suspended;
        if (a == null || b == null || a == b || a.Destroyed || b.Destroyed)
            return SiblingBondStatus.Suspended;
        if (a.RaceProps?.Humanlike != true || b.RaceProps?.Humanlike != true)
            return SiblingBondStatus.Suspended;
        if (!SiblingBondUtility.IsSiblingRelation(a, b))
            return SiblingBondStatus.Suspended;
        if (a.Dead && b.Dead)
            return SiblingBondStatus.Suspended;
        if (a.Dead ^ b.Dead)
            return SiblingBondStatus.Memorial;
        if (!LovePartnerRelationUtility.LovePartnerRelationExists(a, b))
            return SiblingBondStatus.Separated;
        return GameComponent_SiblingBond.Instance?.GetStatus(a, b) ?? SiblingBondStatus.Normal;
    }

    public static BondEmotionVector GetEmotion(Pawn from, Pawn to)
    {
        var gc = GameComponent_SiblingBond.Instance;
        return gc == null ? new BondEmotionVector { trust = 42f, attachment = 42f, resentment = 0f }
            : gc.GetEmotion(from, to);
    }

    public static void NudgeEmotion(Pawn from, Pawn to, float trust, float attachment, float resentment)
        => GameComponent_SiblingBond.Instance?.NudgeEmotion(from, to, trust, attachment, resentment);

    public static bool IsContractActive(Pawn a, Pawn b)
    {
        var gc = GameComponent_SiblingBond.Instance;
        if (gc == null || !gc.TryGet(a, b, out GameComponent_SiblingBond.PairRecord rec)) return false;
        return rec.twinContract || rec.twinMutualLock;
    }

    public static bool DeepEmpathyEnabled(Pawn a, Pawn b)
    {
        var gc = GameComponent_SiblingBond.Instance;
        if (gc == null || !gc.TryGet(a, b, out GameComponent_SiblingBond.PairRecord rec)) return false;
        return rec.deepEmpathy;
    }
}