using System.Collections.Generic;
using BodyFluid.Bond;
using BodyFluid.Latex;
using HarmonyLib;
using RimWorld;
using Verse;

namespace BodyFluid.Fluids;

/// <summary>配方产出唯一 Hub：合并活体乳胶、产主盖章、供体针筒与同胞羁绊餐食通知。</summary>
[HarmonyPatch(typeof(GenRecipe), nameof(GenRecipe.MakeRecipeProducts))]
public static class Patch_RecipeMakeProductsHub
{
    [HarmonyPrefix]
    public static bool Prefix(RecipeDef recipeDef, Pawn worker, List<Thing> ingredients, ref IEnumerable<Thing> __result)
    {
        if (!Patch_LivingLatexRecipes.Prefix(recipeDef, worker, ingredients, ref __result))
            return false;
        if (!Patch_RecipeProductProducer.Prefix(recipeDef, worker, ingredients, ref __result))
            return false;
        return Patch_Recipe_DonorSyringe_CopyDonor.Prefix(recipeDef, worker, ingredients, ref __result);
    }

    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    public static void Postfix(RecipeDef recipeDef, Pawn worker, List<Thing> ingredients, Thing dominantIngredient, ref IEnumerable<Thing> __result)
    {
        Patch_RecipeProductProducer.Postfix(recipeDef, worker, ingredients, ref __result);
        Patch_LivingLatexRecipes.Postfix(recipeDef, ingredients, ref __result);
        Patch_Recipe_DonorSyringe_CopyDonor.Postfix(recipeDef, ingredients, worker, dominantIngredient, ref __result);
        if (worker != null && __result != null)
            __result = WrapSiblingBondMeals(worker, __result);
    }

    static IEnumerable<Thing> WrapSiblingBondMeals(Pawn worker, IEnumerable<Thing> source)
    {
        foreach (Thing t in source)
        {
            if (t?.def?.IsNutritionGivingIngestible == true)
                SiblingBondMealHelper.OnMealProduced(worker, t);
            yield return t;
        }
    }
}
