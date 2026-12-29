using BodyFluid.Core;
using RimWorld;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>空闲伴侣协助胀满产主排奶（真扣池，非安抚）。</summary>
public class JobGiver_PartnerEmptyAssist : ThinkNode_JobGiver
{
    protected override Job TryGiveJob(Pawn pawn)
    {
        if (!LactationSocialHelper.Enabled || BodyFluidDefOf.BodyFluid_PartnerEmptyAssist == null)
            return null;
        if (!pawn.IsIdleOrRecreating()) return null;
        Pawn partner = LovePartnerRelationUtility.ExistingMostLikedLovePartner(pawn, false);
        if (partner == null || partner.Map != pawn.Map) return null;
        if (!LactationSocialHelper.CanOfferPartnerEmptyAssist(pawn, partner)) return null;
        if (!pawn.CanReach(partner, PathEndMode.Touch, Danger.None)) return null;
        if (!pawn.CanReserve(partner, 1, -1, null, false)) return null;
        if (!BodyFluid.Lactation.AccessPolicy.CanUsePort(pawn, partner, BodyFluid.Data.UnifiedBodyPort.Breasts, out _, needsHands: true)) return null;
        Job job = JobMaker.MakeJob(BodyFluidDefOf.BodyFluid_PartnerEmptyAssist, partner);
        job.expiryInterval = 4000;
        return job;
    }
}
