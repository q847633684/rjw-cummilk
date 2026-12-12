using MilkCum.Core;
using MilkCum.Milk.Comps;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Helpers;

public static class FoodEnergyHelper
{
    /// <summary>设置「泌乳额外营养系数」相对 150 的倍率；与 Need_Food 补丁实扣一致。</summary>
    public static float LactationExtraNutritionBasisFactor()
    {
        return Mathf.Clamp(EqualMilkingSettings.lactationExtraNutritionBasis, 0, 300) / 150f;
    }

    /// <summary>
    /// 当前实际从饱食度扣除的额外营养/天（已乘 basis，池满为 0）。
    /// rawInstant = ExtraNutritionPerDay（未乘 basis）仅供对照。
    /// </summary>
    public static float GetAppliedLactationExtraNutritionPerDay(Pawn pawn, out float rawInstant, out bool poolFull)
    {
        rawInstant = 0f;
        poolFull = true;
        if (pawn == null) return 0f;
        var milkable = pawn.CompEquallyMilkable();
        var comp = pawn.LactatingHediffComp();
        if (milkable == null || comp == null) return 0f;
        // 与进水硬顶对齐：撑大满且关压力才停扣；开压力硬顶后仍有微量产奶则继续扣
        poolFull = milkable.IsPoolFullForNutrition();
        rawInstant = comp.ExtraNutritionPerDay();
        if (poolFull) return 0f;
        return rawInstant * LactationExtraNutritionBasisFactor();
    }

    /// <summary>挤空再灌满一整池的约计营养（= maxFullness × PerPoolUnit × basis），与瞬时流速无关。</summary>
    public static float GetFillCycleNutritionEstimate(Pawn pawn)
    {
        var milkable = pawn?.CompEquallyMilkable();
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
            consumed = hediffComp.GreedyConsume(amount / EqualMilkingSettings.nutritionToEnergyFactor) * EqualMilkingSettings.nutritionToEnergyFactor;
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