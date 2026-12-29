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

public static class FoodEnergyHelper
{
    /// <summary>设置「泌乳额外营养系数」相对 150 的倍率；与池步进实测扣粮一致。</summary>
    public static float LactationExtraNutritionBasisFactor()
    {
        return Mathf.Clamp(BodyFluidSettings.lactationExtraNutritionBasis, 0, 300) / 150f;
    }

    /// <summary>单轨泌乳耗粮明细（乳池净扣 / 回吸收）；合计 = 真实掉饿。</summary>
    public static void GetLactationHungerBreakdown(
        Pawn pawn,
        out float residentPerDay,
        out float chargeNetPerDay,
        out float poolNetPerDay,
        out float reabsorbPerDay,
        out bool dualFull)
    {
        residentPerDay = 0f;
        chargeNetPerDay = 0f;
        poolNetPerDay = 0f;
        reabsorbPerDay = 0f;
        dualFull = false;
        if (pawn == null) return;
        var milkable = pawn.Comp_BodyFluidMilkable();
        if (milkable == null) return;
        dualFull = milkable.IsPoolFullForNutrition();
        if (milkable.LastNutritionSettleTick >= 0)
        {
            poolNetPerDay = Mathf.Max(0f, milkable.LastAppliedNutritionPerDay);
            reabsorbPerDay = Mathf.Max(0f, milkable.LastReabsorbedNutritionPerDay);
        }
    }

    /// <summary>挤空再灌满一整池的约计营养。</summary>
    public static float GetFillCycleNutritionEstimate(Pawn pawn)
    {
        var milkable = pawn?.Comp_BodyFluidMilkable();
        if (milkable == null) return 0f;
        float basis = LactationExtraNutritionBasisFactor();
        return Mathf.Max(0f, milkable.maxFullness) * MilkNutrition.PerPoolUnit(pawn) * basis;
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
            consumed = hediffComp.GreedyConsume(amount / BodyFluidSettings.nutritionToEnergyFactor) * BodyFluidSettings.nutritionToEnergyFactor;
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
