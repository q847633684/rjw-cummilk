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
        // 正向：空闲者安抚高压泌乳伴侣；反向：泌乳者安抚低心情伴侣
        bool forward = LactationSocialHelper.CanOfferComfort(pawn, partner);
        bool reverse = !forward && LactationSocialHelper.CanOfferReverseComfort(pawn, partner);
        if (!forward && !reverse) return null;
        Pawn target = partner; // BUG-13：reverse/forward 目标均为伴侣，删除恒等三元死代码。
        if (!pawn.CanReach(target, PathEndMode.Touch, Danger.None)) return null;
        if (!pawn.CanReserve(target, 1, -1, null, false)) return null;
        Job job = JobMaker.MakeJob(MilkCumDefOf.MilkCum_ComfortLactatingPartner, target);
        job.expiryInterval = 2000;
        return job;
    }
}
