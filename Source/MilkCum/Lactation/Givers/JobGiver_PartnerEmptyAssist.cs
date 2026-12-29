using MilkCum.Core;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.Givers;

/// <summary>空闲伴侣协助胀满产主排奶（真扣池，非安抚）。</summary>
public class JobGiver_PartnerEmptyAssist : ThinkNode_JobGiver
{
    protected override Job TryGiveJob(Pawn pawn)
    {
        if (!LactationSocialHelper.Enabled || MilkCumDefOf.MilkCum_PartnerEmptyAssist == null)
            return null;
        if (!pawn.IsIdleOrRecreating()) return null;
        Pawn partner = LovePartnerRelationUtility.ExistingMostLikedLovePartner(pawn, false);
        if (partner == null || partner.Map != pawn.Map) return null;
        if (!LactationSocialHelper.CanOfferPartnerEmptyAssist(pawn, partner)) return null;
        if (!pawn.CanReach(partner, PathEndMode.Touch, Danger.None)) return null;
        if (!pawn.CanReserve(partner, 1, -1, null, false)) return null;
        if (!MilkCum.Milk.Permissions.AccessPolicy.CanUsePort(pawn, partner, MilkCum.Milk.Data.UnifiedBodyPort.Breasts, out _, needsHands: true)) return null;
        Job job = JobMaker.MakeJob(MilkCumDefOf.MilkCum_PartnerEmptyAssist, partner);
        job.expiryInterval = 4000;
        return job;
    }
}
