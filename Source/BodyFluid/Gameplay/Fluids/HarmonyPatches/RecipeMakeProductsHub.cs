using System.Collections.Generic;
using BodyFluid.Latex;
using HarmonyLib;
using RimWorld;
using Verse;

namespace BodyFluid.Fluids;

/// <summary>三处配方产出补丁归口到同一个 MakeRecipeProducts 入口。</summary>
[HarmonyPatch(typeof(GenRecipe), nameof(GenRecipe.MakeRecipeProducts))]
public static class RecipeMakeProductsHub
{
    [HarmonyPrefix]
    public static bool Prefix(RecipeDef recipeDef, Pawn worker, List<Thing> ingredients, ref IEnumerable<Thing> __result)
    {
        if (!LivingLatexRecipePatches.Prefix(recipeDef, worker, ingredients, ref __result))
            return false;
        if (!RecipeProductProducerPatch.Prefix(recipeDef, worker, ingredients, ref __result))
            return false;
        return Recipe_DonorSyringe_CopyDonor.Prefix(recipeDef, worker, ingredients, ref __result);
    }

    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    public static void Postfix(RecipeDef recipeDef, Pawn worker, List<Thing> ingredients, Thing dominantIngredient, ref IEnumerable<Thing> __result)
    {
        RecipeProductProducerPatch.Postfix(recipeDef, worker, ingredients, ref __result);
        LivingLatexRecipePatches.Postfix(recipeDef, ingredients, ref __result);
        Recipe_DonorSyringe_CopyDonor.Postfix(recipeDef, ingredients, worker, dominantIngredient, ref __result);
    }
}
