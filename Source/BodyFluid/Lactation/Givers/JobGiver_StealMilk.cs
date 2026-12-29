using System.Collections.Generic;
using Cumpilation.Leaking;
using BodyFluid.Core;
using RimWorld;
using Verse;
using Verse.AI;
using BodyFluid.Compat;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>无人时低频偷喝高品质盖章奶。见 记忆库/逻辑.md §12.15。</summary>
public class JobGiver_StealMilk : ThinkNode_JobGiver
{
    const int CooldownTicks = 90000;
    /// <summary>上次成功派工 tick；用差值判断冷却，避免读档回退锁死。</summary>
    static readonly Dictionary<int, int> LastOk = new();
    static readonly List<Pawn> ExcludesScratch = new(1);

    internal static void ClearTransientCaches() => LastOk.Clear();

    internal static void PruneTransientCaches(int now)
        => EmTransientCache.PruneByLastTick(LastOk, now, CooldownTicks * 2);

    protected override Job TryGiveJob(Pawn pawn)
    {
        if (!LactationSocialHelper.Enabled || !BodyFluidSettings.enableMilkTheft) return null;
        if (BodyFluidDefOf.BodyFluid_StealMilk == null || pawn?.Map == null) return null;
        if (!pawn.IsIdleOrRecreating()) return null;
        if (BodyPortResolver.IsMouthBlocked(pawn, out _)) return null;
        int now = Find.TickManager.TicksGame;
        if (LastOk.TryGetValue(pawn.thingIDNumber, out int last)
            && now >= last && now - last < CooldownTicks)
            return null;
        if (!IsTheftCandidate(pawn)) return null;

        ExcludesScratch.Clear();
        ExcludesScratch.Add(pawn);
        if (LeakCum_PrivacyUtil.CanSeeDeflateSpot(ExcludesScratch, pawn.Position, pawn.Map, out _))
            return null;

        Thing best = null;
        float bestScore = float.NegativeInfinity;
        bool useQuality = BodyFluidSettings.enableMilkQuality;
        foreach (Thing t in pawn.Map.listerThings.ThingsInGroup(ThingRequestGroup.FoodSourceNotPlantOrTree))
        {
            if (t == null || t.Destroyed || t.IsForbidden(pawn)) continue;
            if (FluidRecipeExtender.IsExtendedMeal(t)) continue;
            var show = t.TryGetComp<Comp_ShowProducer>();
            if (show?.producer == null) continue;
            if (useQuality && show.milkQuality < 0.85f) continue;
            if (show.producer == pawn) continue;
            // 伴侣/直系血亲/白名单消费者不算「陌生人偷喝」
            if (IsAuthorizedToConsume(pawn, show.producer)) continue;
            if (!AccessPolicy.EvaluateConsumable(pawn, t, isSteal: true).Allowed) continue;
            if (LeakCum_PrivacyUtil.CanSeeDeflateSpot(ExcludesScratch, t.Position, pawn.Map, out _)) continue;
            if (t.GetRoom() == null) continue;
            if (!pawn.CanReserveAndReach(t, PathEndMode.ClosestTouch, Danger.None)) continue;
            float dist = pawn.Position.DistanceTo(t.Position);
            float score = useQuality ? show.milkQuality * 1000f - dist : -dist;
            if (score > bestScore)
            {
                bestScore = score;
                best = t;
            }
        }
        if (best == null) return null;
        LastOk[pawn.thingIDNumber] = now;
        return JobMaker.MakeJob(BodyFluidDefOf.BodyFluid_StealMilk, best);
    }

    static bool IsAuthorizedToConsume(Pawn consumer, Pawn producer)
    {
        if (consumer == null || producer == null) return false;
        if (consumer.IsLovePartnerOf(producer)) return true;
        PawnRelationDef rel = consumer.GetMostImportantRelation(producer);
        // 直系：父母/子女（不含同胞）
        if (rel == PawnRelationDefOf.Parent || rel == PawnRelationDefOf.Child)
            return true;
        var allowed = producer.Comp_BodyFluidMilkable()?.allowedConsumers;
        return allowed != null && allowed.Contains(consumer);
    }

    static bool IsTheftCandidate(Pawn p)
    {
        TraitDef gourmand = DefDatabase<TraitDef>.GetNamedSilentFail("Gourmand");
        if (gourmand != null && p.story?.traits?.HasTrait(gourmand) == true) return true;
        // 用类别而非百分比：扩容后 20% 仍可能半饱
        if (p.needs?.food != null && FeedPatientUtility.IsHungry(p)) return true;
        return QuirksCompat.HasLactationQuirk(p);
    }
}
