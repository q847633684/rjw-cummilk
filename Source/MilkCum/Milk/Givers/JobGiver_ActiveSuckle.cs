using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using MilkCum.RJW;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.Givers;

/// <summary>饥饿殖民者主动找泌乳者吸奶（评分选目标；可约会到私密格）。</summary>
public class JobGiver_ActiveSuckle : JobGiver_GetFood
{
    private const float MaxSeekDistance = 30f;
    /// <summary>成年人主动吸：至少约 0.2 池，避免跑一趟只吸一口。</summary>
    private const float MinFullness = 0.2f;
    /// <summary>名单里有饿婴儿时，成年人须更高水位才吸，避免抢奶。</summary>
    private const float MinFullnessWhenHungryBaby = 0.5f;
    private const float AbundantFullness = 0.35f;

    public override float GetPriority(Pawn pawn)
    {
        if (!pawn.IsColonyPawn()) { return 0f; }
        if (pawn.IsHungryOrLowEnergy() && !FoodUtility.ShouldBeFedBySomeone(pawn)) { return 9.8f; }
        return 0f;
    }

    protected override Job TryGiveJob(Pawn pawn)
    {
        if (pawn.GetDefaultMilkSetting() == null) { return null; }
        if (pawn.Map == null) return null;
        if (!pawn.IsColonyPawn() || !pawn.IsHungryOrLowEnergy() || FoodUtility.ShouldBeFedBySomeone(pawn)
            || !pawn.CanReserve(pawn, 1, -1, null, false)) { return null; }

        Pawn best = null;
        float bestScore = float.MinValue;
        foreach (Pawn colonyPawn in pawn.Map.AllColonyPawns())
        {
            if (!colonyPawn.AllowedToAutoBreastFeed(pawn))
                continue;
            if (colonyPawn.LactatingHediffComp() is not HediffComp_MilkCumLactating lactatingHediff)
                continue;
            if (!lactatingHediff.CanActivate) continue;

            float fullness = colonyPawn.CompMilkCumMilkable()?.TotalPoolEquivalent()
                ?? colonyPawn.LactatingHediffComp()?.Charge ?? 0f;
            bool hungryBabyOnList = HasHungryBabySuckler(colonyPawn);
            float minNeed = hungryBabyOnList ? MinFullnessWhenHungryBaby : MinFullness;
            if (fullness < minNeed) continue;

            float dist = pawn.DistanceTo(colonyPawn);
            if (dist > MaxSeekDistance
                || !pawn.CanReserveAndReach(colonyPawn, PathEndMode.OnCell, Danger.Some))
                continue;

            bool allowSleep = pawn.IsLovePartnerOf(colonyPawn);
            if (!colonyPawn.CanCasuallyInteractNow(allowSleep, true))
                continue;
            if (colonyPawn.IsHardBusyForCasualNursing())
                continue;
            if (LactationSocialHelper.IsRefusingMilking(colonyPawn))
                continue;
            if (!BreastAccess.CanReachBreasts(pawn, colonyPawn, out _))
                continue;
            if (colonyPawn.CurrentBed() != null && colonyPawn.InBed() && !allowSleep)
                continue;

            float score = ScoreTarget(pawn, colonyPawn, fullness, dist, allowSleep, hungryBabyOnList);
            if (score > bestScore)
            {
                bestScore = score;
                best = colonyPawn;
            }
        }
        if (best != null && MilkCumDefOf.MilkCum_ActiveSuckle != null)
        {
            Job job = JobMaker.MakeJob(MilkCumDefOf.MilkCum_ActiveSuckle, best);
            IntVec3 priv = NursingSpotHelper.FindPrivateNursingSpot(pawn, best, best.Position);
            if (priv.IsValid && priv != best.Position && priv.DistanceTo(best.Position) > 1.5f)
                job.targetB = priv;
            return job;
        }
        return null;
    }

    private static float ScoreTarget(Pawn sucker, Pawn target, float fullness, float dist, bool isPartner, bool hungryBabyOnList)
    {
        float score = (MaxSeekDistance - dist) * 2f;
        if (isPartner)
            score += 100f;
        if (target.IsIdleOrRecreating())
            score += 50f;
        if (fullness >= AbundantFullness)
            score += 40f;
        if (hungryBabyOnList)
            score -= 80f;
        // 乳腺炎劣质：成年人少折腾发炎伴侣
        if (MilkCumSettings.enableMilkQuality
            && MilkQualityHelper.MotherHasMastiticPair(target)
            && (target.LactatingHediffComp()?.GetMilkQuality() ?? 1f) < MilkQualityHelper.PoorThreshold)
            score -= 60f;
        return score;
    }

    /// <summary>吸奶名单里是否有饥饿的真婴儿。</summary>
    public static bool HasHungryBabySuckler(Pawn mom)
    {
        var sucklers = mom.CompMilkCumMilkable()?.allowedSucklers;
        if (sucklers == null) return false;
        for (int i = 0; i < sucklers.Count; i++)
        {
            Pawn s = sucklers[i];
            if (s == null || s.Destroyed || s.Dead || s.Map != mom.Map) continue;
            if (s.IsAdult()) continue;
            if (s.IsHungryOrLowEnergy()) return true;
        }
        return false;
    }
}
