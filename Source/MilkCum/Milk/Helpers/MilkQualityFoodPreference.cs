using MilkCum.Core;
using RimWorld;
using Verse;

namespace MilkCum.Milk.Helpers;

/// <summary>瓶喂/寻食：在 FoodOptimality 上按盖章质量加权；劣质仍由 WillEat 拦截。</summary>
public static class MilkQualityFoodPreference
{
    /// <summary>未盖章 0；劣质不加（通常已被 WillEat 排除）；中档 +8；优 +18；极优 +28。</summary>
    public static float OptimalityBonus(Pawn eater, Thing food)
    {
        if (!EqualMilkingSettings.enableMilkQuality || eater == null || food == null) return 0f;
        if (!eater.RaceProps.Humanlike) return 0f;
        if (!eater.DevelopmentalStage.Baby() && !eater.DevelopmentalStage.Child()) return 0f;
        float q = MilkQualityHelper.GetStampedQuality(food);
        if (q < 0f) return 2f; // 未盖章略优于未知劣质堆
        if (MilkQualityHelper.IsPoor(q)) return 0f;
        if (MilkQualityHelper.IsExcellent(q)) return 28f;
        if (MilkQualityHelper.IsGood(q)) return 18f;
        return 8f;
    }
}
