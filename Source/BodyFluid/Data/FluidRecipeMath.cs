using System;

namespace BodyFluid.Data;

/// <summary>体液食谱营养折算。整数件数向上取整，且需求为正时至少 1 份。</summary>
public static class FluidRecipeMath
{
    public const float VanillaMilkNutrition = 0.05f;

    /// <summary>把原料槽需求换成营养。营养配方的 count 本身就是营养；按件数的配方按牛奶营养折算。</summary>
    public static float RequiredNutrition(float ingredientCount, bool nutritionRecipe, float milkNutrition = VanillaMilkNutrition)
    {
        if (!float.IsFinite(ingredientCount) || ingredientCount <= 0f) return 0f;
        if (nutritionRecipe) return ingredientCount;
        float milk = float.IsFinite(milkNutrition) && milkNutrition > 0f ? milkNutrition : VanillaMilkNutrition;
        return ingredientCount * milk;
    }

    /// <summary>满足剩余营养所需的整数件数。营养无效时返回 0。</summary>
    public static int UnitsNeeded(float remainingNutrition, float nutritionPerUnit)
    {
        if (!float.IsFinite(remainingNutrition) || !float.IsFinite(nutritionPerUnit) || remainingNutrition <= 0.0001f || nutritionPerUnit <= 0f) return 0;
        int units = (int)Math.Ceiling(remainingNutrition / nutritionPerUnit - 0.0001f);
        return units < 1 ? 1 : units;
    }
}
