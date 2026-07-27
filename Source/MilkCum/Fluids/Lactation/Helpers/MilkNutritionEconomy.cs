using MilkCum.Core.Constants;
using MilkCum.Core.Settings;
using UnityEngine;

namespace MilkCum.Fluids.Lactation.Helpers;

/// <summary>
/// 乳池体积（容量单位）与营养（饱食/能量）的换算。
/// 池单位只表示乳房储奶量；每单位乳汁含多少营养、合成时耗多少食物，由设置决定。见 记忆库/decisions/ADR-014-乳池容量与营养密度分离.md。
/// 品质影响营养：乳腺炎/淤积奶更稀、初乳（品质加成）更浓，见 记忆库/decisions/ADR-015-品质影响营养密度.md。
/// </summary>
public static class MilkNutritionEconomy
{
    /// <summary>品质中性值：此品质下营养因子 = 1（与旧「纯密度」一致），便于产瓶/统计缺省。</summary>
    public const float NeutralQuality = 0.7f;

    /// <summary>泌乳代谢成本倍率：lactationExtraNutritionBasis / 150，150 = 100% 基准。</summary>
    public static float MetabolicCostFactor()
    {
        int basis = Mathf.Clamp(MilkCumSettings.lactationExtraNutritionBasis, 0, 300);
        return basis / PoolModelConstants.NutritionBasisDenominator;
    }

    /// <summary>品质→营养因子：0.7 基准 = 1.0；病奶更稀、优质/初乳更浓。关闭开关时恒为 1。</summary>
    public static float QualityNutritionFactor(float quality)
    {
        if (!MilkCumSettings.milkQualityAffectsNutrition)
            return 1f;
        return Mathf.Clamp(0.3f + Mathf.Clamp01(quality), 0.5f, 1.2f);
    }

    /// <summary>池体积 → 消费者获得的营养（中性品质，用于统计/缺省）。</summary>
    public static float PoolVolumeToNutrition(float poolUnits) =>
        poolUnits * Mathf.Max(0f, MilkCumSettings.milkNutritionPerPoolUnit);

    /// <summary>池体积 → 消费者获得的营养（按乳汁品质缩放）。</summary>
    public static float PoolVolumeToNutrition(float poolUnits, float quality) =>
        poolUnits * Mathf.Max(0f, MilkCumSettings.milkNutritionPerPoolUnit) * QualityNutritionFactor(quality);

    /// <summary>营养需求 → 需抽走的池体积（按品质换算，避免限量错位）。</summary>
    public static float NutritionToPoolVolume(float nutrition, float quality = NeutralQuality)
    {
        float den = Mathf.Max(0.0001f, MilkCumSettings.milkNutritionPerPoolUnit * QualityNutritionFactor(quality));
        return nutrition / den;
    }

    /// <summary>合成 poolUnits 乳汁时，产主应扣的饱食/能量（含代谢损耗与代谢倍率）。品质不影响合成成本（体积才是代谢负担）。</summary>
    public static float PoolVolumeToProductionFoodCost(float poolUnits)
    {
        float synthesized = PoolVolumeToNutrition(poolUnits);
        float eff = Mathf.Max(0.01f, MilkCumSettings.lactationCostEfficiency);
        return synthesized / eff * MetabolicCostFactor();
    }

    /// <summary>回缩或池内自给：池体积折回产主饱食的营养量。</summary>
    public static float PoolVolumeToReabsorbNutrition(float poolUnits)
    {
        float eff = Mathf.Clamp01(MilkCumSettings.reabsorbNutritionEfficiency);
        return PoolVolumeToNutrition(poolUnits) * eff * MetabolicCostFactor();
    }
}
