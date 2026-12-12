using Cumpilation.Common;
using RimWorld;
using rjw;
using System.Collections.Generic;
using Verse;

namespace Cumpilation.Reactions;

public class ThoughtWorker_Cumslut_LookingForJuicyPenetrators : ThoughtWorker
{

    const float DISLIKE_STRONGLY_THRESHOLD = 1.0f;
    const float DISLIKE_THRESHOLD = 9.0f;
    const float LIKE_THRESHOLD = 30.0f;
    const float LIKE_STRONGLY_THRESHOLD = 100.0f;

    protected override ThoughtState CurrentSocialStateInternal(Pawn pawn, Pawn other)
    {
        // Return for trivial errors
        if (pawn == null || other == null || pawn == other)
            return (ThoughtState)false;
        // 特性过滤放在关系与地图检查之前，社交两两组合里绝大多数会在这里退出。
        if (pawn.story?.traits?.HasTrait(DefOfs.Cumpilation_LikesCumflation) != true)
            return (ThoughtState)false;
        // Check for position-existance
        if (pawn.Map == null || other.Map == null || !pawn.Spawned || !other.Spawned)
            return (ThoughtState)false;
        // Do nothing if pawn is carried
        if (pawn.CarriedBy != null)
            return (ThoughtState)false;
        // Do nothing if Pawn is Baby or Child (#25)
        if (!pawn.ageTracker.Adult)
            return (ThoughtState)false;
        if (!other.ageTracker.Adult)
            return (ThoughtState)false;
        // Only check if they are spawned humans
        if (!pawn.Spawned || !other.Spawned)
            return (ThoughtState)false;
        if (!pawn.RaceProps.Humanlike)
            return (ThoughtState)false;
        if (!other.RaceProps.Humanlike)
            return (ThoughtState)false;

        // Pawns that have not "met" wont give each other Mali
        // Known-Each-Other is a key-word for Rimworld that shows they have had any interaction and stored each other in relations.
        if (!RelationsUtility.PawnsKnowEachOther(pawn, other))
            return (ThoughtState)false;
        // If the pawn is not on Map (e.g. caravan), no mali
        if (!MapUtility.PawnIsOnHomeMap(pawn))
            return (ThoughtState)false;

        List<Hediff> parts = Genital_Helper.get_AllPartsHediffList(other);
        if (parts == null) return (ThoughtState)false;

        bool any = false;
        float maxFluid = 0f;
        float highestAtMostDislike = float.NegativeInfinity;
        for (int i = 0; i < parts.Count; i++)
        {
            if (parts[i] is not ISexPartHediff part) continue;
            HediffComp_SexPart comp = part.GetPartComp();
            if (comp?.Fluid == null) continue;
            bool canPenetrate = comp.Def?.genitalTags != null && comp.Def.genitalTags.Contains(GenitalTag.CanPenetrate);
            bool canCumflate = comp.Fluid.tags != null && comp.Fluid.tags.Contains("CanCumflate");
            if (!canPenetrate && !canCumflate) continue;

            float amount = comp.FluidAmount;
            if (!any || amount > maxFluid) maxFluid = amount;
            any = true;
            if (amount <= DISLIKE_THRESHOLD && amount > highestAtMostDislike)
                highestAtMostDislike = amount;
        }

        if (!any) return (ThoughtState)false;
        // 与原先按 FluidAmount 从高到低、取第一个命中档位的结果一致。
        if (maxFluid >= LIKE_STRONGLY_THRESHOLD)
            return ThoughtState.ActiveAtStage(3);
        if (maxFluid >= LIKE_THRESHOLD)
            return ThoughtState.ActiveAtStage(2);
        if (maxFluid <= DISLIKE_STRONGLY_THRESHOLD)
            return ThoughtState.ActiveAtStage(0);
        if (maxFluid <= DISLIKE_THRESHOLD)
            return ThoughtState.ActiveAtStage(1);
        if (highestAtMostDislike == float.NegativeInfinity)
            return (ThoughtState)false;
        if (highestAtMostDislike <= DISLIKE_STRONGLY_THRESHOLD)
            return ThoughtState.ActiveAtStage(0);
        return ThoughtState.ActiveAtStage(1);
    }
}
