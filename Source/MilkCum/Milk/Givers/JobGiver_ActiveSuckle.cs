using MilkCum.Core;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.Givers;
/// <summary>饥饿殖民者主动找泌乳者吸奶（评分选目标；可约会到私密格）。</summary>
public class JobGiver_ActiveSuckle : JobGiver_GetFood
{
    private const float MaxSeekDistance = 30f;
    private const float MinFullness = 0.01f;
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
            if (colonyPawn.LactatingHediffComp() is not HediffComp_EqualMilkingLactating lactatingHediff)
                continue;
            // CanActivate 跟 Charge；再卡一层池水位，避免刚挤空仍反复派主动吸奶
            if (!lactatingHediff.CanActivate) continue;
            float fullness = colonyPawn.CompEquallyMilkable()?.Fullness ?? 0f;
            if (fullness < MinFullness) continue;

            float dist = pawn.DistanceTo(colonyPawn);
            if (dist > MaxSeekDistance
                || !pawn.CanReserveAndReach(colonyPawn, PathEndMode.OnCell, Danger.Deadly))
                continue;

            bool allowSleep = pawn.IsLovePartnerOf(colonyPawn);
            if (!colonyPawn.CanCasuallyInteractNow(allowSleep, true))
                continue;
            if (colonyPawn.IsHardBusyForCasualNursing())
                continue;
            if (colonyPawn.CurrentBed() != null && colonyPawn.InBed() && !allowSleep)
                continue;

            float score = ScoreTarget(pawn, colonyPawn, fullness, dist, allowSleep);
            if (score > bestScore)
            {
                bestScore = score;
                best = colonyPawn;
            }
        }
        if (best != null && EMDefOf.EM_ActiveSuckle != null)
        {
            Job job = JobMaker.MakeJob(EMDefOf.EM_ActiveSuckle, best);
            IntVec3 priv = ExtensionHelper.FindPrivateNursingSpot(pawn, best, best.Position);
            if (priv.IsValid && priv != best.Position && priv.DistanceTo(best.Position) > 1.5f)
                job.targetB = priv;
            return job;
        }
        return null;
    }

    private static float ScoreTarget(Pawn sucker, Pawn target, float fullness, float dist, bool isPartner)
    {
        float score = (MaxSeekDistance - dist) * 2f;
        if (isPartner)
            score += 100f;
        if (target.IsIdleOrRecreating())
            score += 50f;
        if (fullness >= AbundantFullness)
            score += 40f;
        return score;
    }
}
