using MilkCum.Core.Settings;
using MilkCum.Fluids.Lactation.Helpers;
using RimWorld;
using Verse;

namespace MilkCum.Fluids.Shared.Helpers;

public static class FoodEnergyHelper
{
    public static bool IsHungryOrLowEnergy(this Pawn pawn)
    {
        if (pawn == null || pawn.needs == null || pawn.needs.food == null)
        {
            return false;
        }
        return FeedPatientUtility.IsHungry(pawn) || (pawn.needs?.energy?.CurLevelPercentage ?? float.MaxValue) < 0.2f;
    }
    public static bool IsSlightlyHungryOrLowEnergy(this Pawn pawn)
    {
        if (pawn == null || pawn.needs == null || pawn.needs.food == null)
        {
            return false;
        }
        return (pawn.needs?.food?.CurLevelPercentage ?? float.MaxValue) < 0.6f || (pawn.needs?.energy?.CurLevelPercentage ?? float.MaxValue) < 0.6f;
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
    public static float TryConsumeBreastMilk(this Pawn baby, HediffComp_Chargeable hediffComp, float amountNutritionWanted)
    {
        float milkQuality = hediffComp?.Pawn?.CompEquallyMilkable()?.CurrentMilkQuality() ?? MilkNutritionEconomy.NeutralQuality;
        float poolWanted = MilkNutritionEconomy.NutritionToPoolVolume(amountNutritionWanted, milkQuality);
        float drainedPool;
        if (baby.needs.food != null)
        {
            drainedPool = hediffComp.GreedyConsume(poolWanted);
            baby.needs.food.CurLevel += MilkNutritionEconomy.PoolVolumeToNutrition(drainedPool, milkQuality);
        }
        else if (baby.needs.energy != null)
        {
            drainedPool = hediffComp.GreedyConsume(poolWanted);
            float nutrition = MilkNutritionEconomy.PoolVolumeToNutrition(drainedPool, milkQuality);
            baby.needs.energy.CurLevel += nutrition / MilkCumSettings.nutritionToEnergyFactor;
        }
        else
        {
            drainedPool = 0f;
        }
        return MilkNutritionEconomy.PoolVolumeToNutrition(drainedPool, milkQuality);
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