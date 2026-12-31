using System.Collections.Generic;
using BodyFluid.Bond;
using BodyFluid.Gear;
using BodyFluid.Latex;
using HarmonyLib;
using RimWorld;
using Verse;

namespace BodyFluid.Fluids;

/// <summary>配方产出唯一 Hub：合并活体乳胶、产主盖章、供体针筒、装配全息锁芯与同胞羁绊餐食通知。</summary>
[HarmonyPatch(typeof(GenRecipe), nameof(GenRecipe.MakeRecipeProducts))]
public static class Patch_RecipeMakeProductsHub
{
    internal const string FitHololockCoreRecipeDefName = "BodyFluid_FitHololockCore";

    [HarmonyPrefix]
    public static bool Prefix(RecipeDef recipeDef, Pawn worker, List<Thing> ingredients, ref IEnumerable<Thing> __result)
    {
        if (recipeDef?.defName == FitHololockCoreRecipeDefName)
        {
            if (FindFitHololockSourceApparel(ingredients) == null)
            {
                __result = System.Linq.Enumerable.Empty<Thing>();
                return false;
            }
            return true;
        }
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
        if (recipeDef?.defName == FitHololockCoreRecipeDefName)
        {
            __result = WrapFitHololockCoreProduct(__result, ingredients);
            return;
        }
        Patch_RecipeProductProducer.Postfix(recipeDef, worker, ingredients, ref __result);
        Patch_LivingLatexRecipes.Postfix(recipeDef, ingredients, ref __result);
        Patch_Recipe_DonorSyringe_CopyDonor.Postfix(recipeDef, ingredients, worker, dominantIngredient, ref __result);
        if (worker != null && __result != null)
            __result = WrapSiblingBondMeals(worker, __result);
    }

    static Apparel FindFitHololockSourceApparel(List<Thing> ingredients)
    {
        if (ingredients == null) return null;
        for (int i = 0; i < ingredients.Count; i++)
        {
            if (ingredients[i] is not Apparel ap) continue;
            Comp_LockableApparel lc = ap.TryGetComp<Comp_LockableApparel>();
            if (lc != null && !lc.HasLockHardware && !lc.IsLocked)
                return ap;
        }
        return null;
    }

    static IEnumerable<Thing> WrapFitHololockCoreProduct(IEnumerable<Thing> source, List<Thing> ingredients)
    {
        if (source != null)
        {
            foreach (Thing existing in source)
                yield return existing;
        }

        Apparel src = FindFitHololockSourceApparel(ingredients);
        if (src?.def == null) yield break;

        ThingDef stuff = src.def.MadeFromStuff ? src.Stuff : null;
        Thing copy = ThingMaker.MakeThing(src.def, stuff);
        if (copy == null) yield break;

        if (src.def.useHitPoints && copy.def.useHitPoints)
            copy.HitPoints = UnityEngine.Mathf.Clamp(src.HitPoints, 1, copy.MaxHitPoints);

        CompQuality fromQ = src.TryGetComp<CompQuality>();
        CompQuality toQ = copy.TryGetComp<CompQuality>();
        if (fromQ != null && toQ != null)
            toQ.SetQuality(fromQ.Quality, ArtGenerationContext.Colony);

        CompColorable fromC = src.TryGetComp<CompColorable>();
        if (fromC is { Active: true } && copy.TryGetComp<CompColorable>() != null)
            copy.SetColor(fromC.Color, false);

        Comp_ShowProducer fromShow = src.TryGetComp<Comp_ShowProducer>();
        Comp_ShowProducer toShow = copy.TryGetComp<Comp_ShowProducer>();
        if (fromShow != null && toShow != null)
        {
            toShow.producer = fromShow.producer;
            toShow.producerKind = fromShow.producerKind;
            toShow.milkQuality = fromShow.milkQuality;
            toShow.isColostrum = fromShow.isColostrum;
            toShow.craftedAtTick = fromShow.craftedAtTick;
            toShow.mixedProducer = fromShow.mixedProducer;
        }

        Comp_LivingLatexSuit fromSuit = src.TryGetComp<Comp_LivingLatexSuit>();
        Comp_LivingLatexSuit toSuit = copy.TryGetComp<Comp_LivingLatexSuit>();
        if (fromSuit != null && toSuit != null)
            toSuit.lineage = fromSuit.lineage;

        Comp_ChastityCageSize fromSize = src.TryGetComp<Comp_ChastityCageSize>();
        Comp_ChastityCageSize toSize = copy.TryGetComp<Comp_ChastityCageSize>();
        if (fromSize != null && toSize != null)
            toSize.SetSize(fromSize.Size);

        copy.TryGetComp<Comp_LockableApparel>()?.SetHasLockHardware(true);
        yield return copy;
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
