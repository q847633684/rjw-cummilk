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

/// <summary>空闲伴侣走近正在挤奶/哺乳或高压的产主短时陪护。见 记忆库/逻辑.md §12.15。</summary>
public class JobGiver_ComfortLactatingPartner : ThinkNode_JobGiver
{
    protected override Job TryGiveJob(Pawn pawn)
    {
        if (!LactationSocialHelper.Enabled || BodyFluidDefOf.BodyFluid_ComfortLactatingPartner == null) return null;
        if (!pawn.IsIdleOrRecreating()) return null;
        Pawn partner = LovePartnerRelationUtility.ExistingMostLikedLovePartner(pawn, false);
        bool forward = false;
        bool reverse = false;
        if (partner != null && partner.Map == pawn.Map)
        {
            forward = LactationSocialHelper.CanOfferComfort(pawn, partner);
            reverse = !forward && LactationSocialHelper.CanOfferReverseComfort(pawn, partner);
        }
        if (!forward && !reverse
            && SiblingBondUtility.TryGetAdultSiblingPartner(pawn, out partner)
            && partner.Map == pawn.Map
            && partner.InBed()
            && (partner.Downed || (partner.health?.summaryHealth?.SummaryHealthPercent ?? 1f) <= 0.72f))
        {
            forward = true;
        }
        if (partner == null || partner.Map != pawn.Map || (!forward && !reverse)) return null;
        Pawn target = partner;
        if (!pawn.CanReach(target, PathEndMode.Touch, Danger.None)) return null;
        if (!pawn.CanReserve(target, 1, -1, null, false)) return null;
        Job job = JobMaker.MakeJob(BodyFluidDefOf.BodyFluid_ComfortLactatingPartner, target);
        job.expiryInterval = 2000;
        return job;
    }
}