using MilkCum.Core;
using MilkCum.Milk.Comps;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Helpers;

public static class FoodEnergyHelper
{
    /// <summary>设置「泌乳额外营养系数」相对 150 的倍率；与池步进实测扣粮一致。</summary>
    public static float LactationExtraNutritionBasisFactor()
    {
        return Mathf.Clamp(MilkCumSettings.lactationExtraNutritionBasis, 0, 300) / 150f;
    }

    /// <summary>
    /// 当前实际从饱食度扣除的额外营养/天（已乘 basis；优先读池步进实测）。
    /// rawInstant 仅供对照；池满且无实测消耗时为 0。
    /// </summary>
    public static float GetAppliedLactationExtraNutritionPerDay(Pawn pawn, out float rawInstant, out bool poolFull)
    {
        rawInstant = 0f;
        poolFull = true;
        if (pawn == null) return 0f;
        var milkable = pawn.CompMilkCumMilkable();
        var comp = pawn.LactatingHediffComp();
        if (milkable == null || comp == null) return 0f;
        poolFull = milkable.IsPoolFullForNutrition();
        rawInstant = comp.ExtraNutritionPerDay();
        // 有实测缓存时以实际产奶结算为准（含溢出产奶、压力抑制后的真产量）
        if (milkable.LastNutritionSettleTick >= 0)
            return milkable.LastAppliedNutritionPerDay;
        if (poolFull) return 0f;
        return rawInstant * LactationExtraNutritionBasisFactor();
    }

    /// <summary>挤空再灌满一整池的约计营养（= maxFullness × PerPoolUnit × basis），与瞬时流速无关。</summary>
    public static float GetFillCycleNutritionEstimate(Pawn pawn)
    {
        var milkable = pawn?.CompMilkCumMilkable();
        if (milkable == null) return 0f;
        return Mathf.Max(0f, milkable.maxFullness) * MilkNutrition.PerPoolUnit(pawn) * LactationExtraNutritionBasisFactor();
    }

    public static bool IsHungryOrLowEnergy(this Pawn pawn)
    {
        if (pawn?.needs == null || (pawn.needs.food == null && pawn.needs.energy == null))
            return false;
        return (pawn.needs.food != null && FeedPatientUtility.IsHungry(pawn))
            || (pawn.needs.energy?.CurLevelPercentage ?? float.MaxValue) < 0.2f;
    }
    public static bool IsSlightlyHungryOrLowEnergy(this Pawn pawn)
    {
        if (pawn?.needs == null || (pawn.needs.food == null && pawn.needs.energy == null))
            return false;
        return (pawn.needs.food?.CurLevelPercentage ?? float.MaxValue) < 0.6f
            || (pawn.needs.energy?.CurLevelPercentage ?? float.MaxValue) < 0.6f;
    }
    public static bool IsConsideredHungryForMom(this Pawn pawn, Pawn mom)
    {
        if (mom.RaceProps.Humanlike)
        {
            return pawn.IsHungryOrLowEnergy();
        }
        else
        {
            return pawn.IsSlightlyHungryOrLowEnergy();
        }
    }
    public static float TryConsumeBreastMilk(this Pawn baby, HediffComp_Chargeable hediffComp, float amount)
    {
        float consumed;
        if (baby.needs.food != null)
        {
            consumed = hediffComp.GreedyConsume(amount);
            baby.needs.food.CurLevel += consumed;
        }
        else if (baby.needs.energy != null)
        {
            consumed = hediffComp.GreedyConsume(amount / MilkCumSettings.nutritionToEnergyFactor) * MilkCumSettings.nutritionToEnergyFactor;
            baby.needs.energy.CurLevel += consumed;
        }
        else
        {
            consumed = 0f;
        }
        return consumed;
    }
    public static bool TryGetFoodOrEnergyNeed(this Pawn pawn, out float wanted, out float maxLevel)
    {
        if (pawn.needs.food != null)
        {
            wanted = pawn.needs.food.NutritionWanted;
            maxLevel = pawn.needs.food.MaxLevel;
        }
        else if (pawn.needs.energy != null)
        {
            wanted = pawn.needs.energy.MaxLevel - pawn.needs.energy.CurLevel;
            maxLevel = pawn.needs.energy.MaxLevel;
        }
        else
        {
            wanted = 0f;
            maxLevel = 0f;
            return false;
        }
        return true;
    }
}
