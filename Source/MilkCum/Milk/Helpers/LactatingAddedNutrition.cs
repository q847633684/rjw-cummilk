using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Data;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Helpers;

/// <summary>原版 AddedNutritionPerDay 的有效日值（Postfix 与 pending 累加共用）。</summary>
public static class LactatingAddedNutrition
{
    /// <summary>计算应返回的 AddedNutritionPerDay；vanillaBase 为原版 fullChargeAmount×60000/ticks。</summary>
    public static float ComputeEffective(HediffComp_MilkCumLactating lact, float vanillaBase)
    {
        if (lact?.Pawn == null) return 0f;
        // 乳池唯一主库角色：关闭原版常驻扣粮，杜绝双扣与对冲。
        if (lact.Pawn.IsMilkable() && lact.Pawn.CompMilkCumMilkable() is { UseVanillaAnimalTrack: false })
            return 0f;
        float basis = FoodEnergyHelper.LactationExtraNutritionBasisFactor();
        if (basis <= DualMilkStoreMath.Epsilon) return 0f;
        if (PawnUtility.BodyResourceGrowthSpeed(lact.Pawn) <= 0f) return 0f;
        return Mathf.Max(0f, vanillaBase) * basis;
    }

    /// <summary>与 Need_Food 同源：走实例 AddedNutritionPerDay（含 Postfix），勿手写原版公式。</summary>
    public static float GetEffectivePerDay(HediffComp_MilkCumLactating lact)
    {
        return lact?.AddedNutritionPerDay() ?? 0f;
    }
}
