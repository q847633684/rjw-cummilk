using MilkCum.Core;
using RimWorld;
using Verse;

namespace MilkCum.Milk.SiblingBond;

/// <summary>#15：精致餐点偏向伴侣口味；同桌共食额外心绪。</summary>
public static class SiblingBondMealHelper
{
    public static void OnMealProduced(Pawn cook, Thing meal)
    {
        if (cook == null || meal == null) return;
        if (!SiblingBondUtility.TryGetAdultSiblingPartner(cook, out Pawn partner)) return;
        if (!SiblingBondState.PassesEventGate(cook, partner, SiblingBondStage.Basic)) return;
        if (meal.def?.IsNutritionGivingIngestible != true) return;
        CompQuality q = meal.TryGetComp<CompQuality>();
        if (q == null || q.Quality < QualityCategory.Good) return;
        if (!SiblingBondEnvironmentHelper.SameRoom(cook, partner)) return;
        cook.needs?.mood?.thoughts?.memories?.TryGainMemory(MilkCumDefOf.MilkCum_SiblingMealFavor, partner);
    }

    public static void OnAteWithPartner(Pawn eater, Pawn partner)
    {
        if (eater == null || partner == null) return;
        if (!SiblingBondUtility.IsAdultSiblingRomancePair(eater, partner)) return;
        if (!SiblingBondEnvironmentHelper.SameRoom(eater, partner)) return;
        eater.needs?.mood?.thoughts?.memories?.TryGainMemory(MilkCumDefOf.MilkCum_SiblingMealTogether, partner);
    }
}