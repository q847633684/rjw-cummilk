using MilkCum.Compat;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using MilkCum.RJW;
using RimWorld;
using rjw;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.Givers;

/// <summary>饥饿殖民者主动找泌乳者吸奶；P2b：娱乐中伴侣可在对方发情时吸（留婴儿奶）。</summary>
public class JobGiver_ActiveSuckle : JobGiver_GetFood
{
    private const float MaxSeekDistance = 30f;
    private const float MinFullness = 0.2f;
    private const float MinFullnessWhenHungryBaby = 0.5f;
    private const float AbundantFullness = 0.35f;

    public override float GetPriority(Pawn pawn)
    {
        if (pawn.RaceProps.Humanlike && !pawn.IsAdult()) return 0f;
        if (!pawn.IsColonyPawn()) return 0f;
        if (pawn.IsHungryOrLowEnergy() && !FoodUtility.ShouldBeFedBySomeone(pawn)) return 9.8f;
        // 娱乐伴侣吸：欲望特质/恋乳 quirk 驱动，低于觅食
        if (pawn.IsIdleOrRecreating() && HasLustDrive(pawn) && HasEstrusPartnerCandidate(pawn)) return 5.4f;
        return 0f;
    }

    protected override Job TryGiveJob(Pawn pawn)
    {
        if (pawn.RaceProps.Humanlike && !pawn.IsAdult()) return null;
        if (pawn.GetDefaultMilkSetting() == null) return null;
        if (pawn.Map == null) return null;
        if (!NanoBodysuitUtility.CanQueryMouth(pawn)) return null;
        if (!pawn.IsColonyPawn() || !pawn.CanReserve(pawn, 1, -1, null, false)) return null;

        bool hungry = pawn.IsHungryOrLowEnergy() && !FoodUtility.ShouldBeFedBySomeone(pawn);
        bool estrusRec = !hungry && pawn.IsIdleOrRecreating() && HasLustDrive(pawn);
        if (!hungry && !estrusRec) return null;

        Pawn best = null;
        float bestScore = float.MinValue;
        foreach (Pawn colonyPawn in pawn.Map.AllColonyPawns())
        {
            if (colonyPawn.RaceProps.Humanlike && !colonyPawn.IsAdult())
                continue;
            if (!colonyPawn.AllowedToAutoBreastFeed(pawn))
                continue;
            if (colonyPawn.LactatingHediffComp() is not HediffComp_MilkCumLactating lactatingHediff)
                continue;
            if (!lactatingHediff.CanActivate) continue;

            if (estrusRec)
            {
                if (!pawn.IsLovePartnerOf(colonyPawn)) continue;
                if (!IsPartnerInEstrus(colonyPawn)) continue;
            }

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
            if (!MilkCum.Milk.Permissions.AccessPolicy.CanUsePort(pawn, colonyPawn, MilkCum.Milk.Data.UnifiedBodyPort.Breasts, out _, actorPort: MilkCum.Milk.Data.UnifiedBodyPort.Head))
                continue;
            if (colonyPawn.CurrentBed() != null && colonyPawn.InBed() && !allowSleep)
                continue;

            float score = ScoreTarget(pawn, colonyPawn, fullness, dist, allowSleep, hungryBabyOnList, estrusRec);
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

    static bool HasEstrusPartnerCandidate(Pawn pawn)
    {
        if (pawn?.Map == null) return false;
        Pawn partner = LovePartnerRelationUtility.ExistingMostLikedLovePartner(pawn, false);
        if (partner == null || partner.Map != pawn.Map) return false;
        if (partner.RaceProps.Humanlike && !partner.IsAdult()) return false;
        if (!partner.AllowedToAutoBreastFeed(pawn)) return false;
        if (!IsPartnerInEstrus(partner)) return false;
        float fullness = partner.CompMilkCumMilkable()?.TotalPoolEquivalent() ?? 0f;
        bool hungryBaby = HasHungryBabySuckler(partner);
        return fullness >= (hungryBaby ? MinFullnessWhenHungryBaby : MinFullness);
    }

    /// <summary>产主可吸：胀满即可；欲望门槛在吸吮方 HasLustDrive。</summary>
    static bool IsPartnerInEstrus(Pawn p)
    {
        if (p == null) return false;
        float fill = p.CompMilkCumMilkable()?.TotalPoolEquivalent() ?? 0f;
        float max = p.CompMilkCumMilkable()?.maxFullness ?? 1f;
        return fill >= max * 0.35f;
    }

    /// <summary>欲望特质 / 恋乳 quirk：驱动娱乐吸奶。</summary>
    static bool HasLustDrive(Pawn p)
    {
        if (p == null) return false;
        if (QuirksCompat.HasLactationQuirk(p)) return true;
        if (QuirksCompat.HasNamedQuirk(p, "Nymphomaniac") || QuirksCompat.HasNamedQuirk(p, "Horny"))
            return true;
        if (p.story?.traits == null) return false;
        string[] lust = { "Nymphomaniac", "SexDrive", "Libido", "Horny", "Lustful" };
        for (int i = 0; i < lust.Length; i++)
        {
            TraitDef td = DefDatabase<TraitDef>.GetNamedSilentFail(lust[i]);
            if (td != null && p.story.traits.HasTrait(td)) return true;
        }
        return false;
    }

    private static float ScoreTarget(Pawn sucker, Pawn target, float fullness, float dist, bool isPartner, bool hungryBabyOnList, bool estrusRec)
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
        if (estrusRec)
            score += 30f;
        if (QuirksCompat.HasLactationQuirk(sucker))
            score += 35f;
        if (MilkCumSettings.enableMilkQuality
            && MilkQualityHelper.MotherHasMastiticPair(target)
            && (target.LactatingHediffComp()?.GetMilkQuality() ?? 1f) < MilkQualityHelper.PoorThreshold)
            score -= 60f;
        return score;
    }

    public static bool HasHungryBabySuckler(Pawn mom)
    {
        var sucklers = mom.CompMilkCumMilkable()?.allowedSucklers;
        if (sucklers == null) return false;
        for (int i = 0; i < sucklers.Count; i++)
        {
            Pawn s = sucklers[i];
            if (s == null || s.Destroyed || s.Dead || s.Map != mom.Map) continue;
            if (!s.IsBabyForNursing()) continue;
            if (s.IsHungryOrLowEnergy()) return true;
        }
        return false;
    }
}
