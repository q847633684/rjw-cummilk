using MilkCum.Core;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.Givers;

/// <summary>空闲伴侣走近正在挤奶/哺乳或高压的产主短时陪护。见 记忆库/逻辑.md §12.15。</summary>
public class JobGiver_ComfortLactatingPartner : ThinkNode_JobGiver
{
    protected override Job TryGiveJob(Pawn pawn)
    {
        if (!LactationSocialHelper.Enabled || MilkCumDefOf.MilkCum_ComfortLactatingPartner == null) return null;
        if (!pawn.IsIdleOrRecreating()) return null;
        Pawn partner = LovePartnerRelationUtility.ExistingMostLikedLovePartner(pawn, false);
        if (partner == null || partner.Map != pawn.Map) return null;
        if (!LactationSocialHelper.CanOfferComfort(pawn, partner)) return null;
        // 不预约 partner（对方正忙于挤奶/哺乳）；仅检查可达
        if (!pawn.CanReach(partner, PathEndMode.Touch, Danger.None)) return null;
        Job job = JobMaker.MakeJob(MilkCumDefOf.MilkCum_ComfortLactatingPartner, partner);
        job.expiryInterval = 2000;
        return job;
    }
}
