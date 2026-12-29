using BodyFluid.Core;
using RimWorld;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>原版 AddedNutritionPerDay 的有效日值（Postfix 与 pending 累加共用）。</summary>
public static class LactatingAddedNutrition
{
    /// <summary>计算应返回的 AddedNutritionPerDay；vanillaBase 为原版 fullChargeAmount×60000/ticks。</summary>
    public static float ComputeEffective(HediffComp_BodyFluidLactating lact, float vanillaBase)
    {
        if (lact?.Pawn == null) return 0f;
        // 乳池唯一主库角色：关闭原版常驻扣粮，杜绝双扣与对冲。
        if (lact.Pawn.IsMilkable() && lact.Pawn.Comp_BodyFluidMilkable() is { UseVanillaAnimalTrack: false })
            return 0f;
        float basis = FoodEnergyHelper.LactationExtraNutritionBasisFactor();
        if (basis <= DualMilkStoreMath.Epsilon) return 0f;
        if (PawnUtility.BodyResourceGrowthSpeed(lact.Pawn) <= 0f) return 0f;
        return Mathf.Max(0f, vanillaBase) * basis;
    }
}
