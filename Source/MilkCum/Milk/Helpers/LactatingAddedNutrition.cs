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
        float basis = FoodEnergyHelper.LactationExtraNutritionBasisFactor();
        if (basis <= DualMilkStoreMath.Epsilon) return 0f;
        if (PawnUtility.BodyResourceGrowthSpeed(lact.Pawn) <= 0f) return 0f;
        var milk = lact.Pawn.CompMilkCumMilkable();
        if (milk != null && milk.IsDualStoreFullForNutrition()) return 0f;
        return Mathf.Max(0f, vanillaBase) * basis;
    }

    public static float GetEffectivePerDay(HediffComp_MilkCumLactating lact)
    {
        if (lact?.Props == null || lact.Props.ticksToFullCharge <= 0) return 0f;
        float vanilla = lact.Props.fullChargeAmount * 60000f / lact.Props.ticksToFullCharge;
        return ComputeEffective(lact, vanilla);
    }
}
