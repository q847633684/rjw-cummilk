using MilkCum.Compat;
using RimWorld;
using Verse;

namespace MilkCum.Milk.SiblingBond;

/// <summary>三层社会反应：自我接纳 / 伴侣互看 / 殖民者旁观（需同 map 同房可见）。</summary>
public class ThoughtWorker_SiblingSelfAcceptance : ThoughtWorker
{
    protected override ThoughtState CurrentStateInternal(Pawn p)
    {
        if (!SiblingBondUtility.TryGetAdultSiblingPartner(p, out Pawn partner)) return false;
        if (!SiblingBondState.PassesEventGate(p, partner)) return false;
        var em = SiblingBondState.GetEmotion(p, partner);
        if (em.trust < 40f) return false;
        return true;
    }
}

public class ThoughtWorker_SiblingPartnerMutual : ThoughtWorker
{
    protected override ThoughtState CurrentSocialStateInternal(Pawn p, Pawn other)
    {
        if (!SiblingBondUtility.IsAdultSiblingRomancePair(p, other)) return false;
        if (LovePartnerRelationUtility.ExistingMostLikedLovePartner(p, false) != other) return false;
        if (!SiblingBondState.PassesEventGate(p, other, SiblingBondStage.Bonded)) return false;
        var em = SiblingBondState.GetEmotion(p, other);
        return em.attachment >= 45f;
    }
}

public class ThoughtWorker_SiblingColonyWhisper : ThoughtWorker
{
    protected override ThoughtState CurrentSocialStateInternal(Pawn observer, Pawn subject)
    {
        if (observer == null || subject == null || observer == subject) return false;
        if (!SiblingBondUtility.TryGetAdultSiblingPartner(subject, out Pawn partner)) return false;
        if (observer == partner) return false;
        if (!observer.Spawned || !subject.Spawned || observer.Map != subject.Map) return false;
        if (SiblingBondEnvironmentHelper.IsPrivateForPair(subject, partner)) return false;
        if (IdeoCompat.IsFluidHedonistic(observer)) return false;
        if (!SiblingBondState.PassesEventGate(subject, partner)) return false;
        if ((observer.Position - subject.Position).LengthHorizontalSquared > 49) return false;
        return true;
    }
}