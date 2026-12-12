using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;

namespace MilkCum.Milk.HarmonyPatches;

/// <summary>
/// 配方产出盖章：挂 MakeRecipeProducts Postfix，直接遍历本轮产物，避免 Notify 时未落地扫格漏盖/覆写旧件。
/// 冻存劣质由选料 + PackFrozenMilkGuardPatch 拦截。见 记忆库/逻辑.md §12.16。
/// </summary>
[HarmonyPatch(typeof(GenRecipe), nameof(GenRecipe.MakeRecipeProducts))]
public static class RecipeProductProducerPatch
{
    [HarmonyPostfix]
    public static void Postfix(RecipeDef recipeDef, Pawn worker, List<Thing> ingredients, ref IEnumerable<Thing> __result)
    {
        if (recipeDef?.products == null || ingredients == null || __result == null) return;

        var products = __result as List<Thing> ?? __result.ToList();
        if (products.Count == 0)
        {
            __result = products;
            return;
        }

        CompShowProducer source = null;
        MilkFlavorOrigin ingredientFlavor = MilkFlavorOrigin.None;
        foreach (Thing t in ingredients)
        {
            if (t?.def == null) continue;
            if (ingredientFlavor == MilkFlavorOrigin.None)
            {
                var fo = CompShowProducer.FlavorFromDef(t.def);
                if (fo != MilkFlavorOrigin.None)
                    ingredientFlavor = fo;
            }
            var comp = t.TryGetComp<CompShowProducer>();
            if (comp == null) continue;
            if (comp.producer != null) { source = comp; break; }
            if (comp.producerKind != null && source == null) source = comp;
            if (ingredientFlavor == MilkFlavorOrigin.None && comp.flavorOrigin != MilkFlavorOrigin.None)
                ingredientFlavor = comp.flavorOrigin;
        }
        float ingredientQuality = MilkQualityHelper.MinIngredientQuality(ingredients);
        bool pasteurize = MilkCumDefOf.MilkCum_PasteurizeHumanMilk != null
            && recipeDef == MilkCumDefOf.MilkCum_PasteurizeHumanMilk;
        if (source == null && ingredientQuality < 0f && !pasteurize
            && ingredientFlavor == MilkFlavorOrigin.None)
        {
            __result = products;
            return;
        }

        for (int i = 0; i < products.Count; i++)
        {
            Thing thing = products[i];
            if (thing?.def == null) continue;
            bool isProduct = false;
            for (int p = 0; p < recipeDef.products.Count; p++)
            {
                if (recipeDef.products[p].thingDef == thing.def) { isProduct = true; break; }
            }
            if (!isProduct) continue;
            var comp = thing.TryGetComp<CompShowProducer>();
            if (comp == null) continue;
            if (source != null)
            {
                comp.producer = source.producer;
                comp.producerKind = source.producerKind;
                comp.isColostrum = source.isColostrum;
                if (source.flavorOrigin != MilkFlavorOrigin.None)
                    comp.ApplyFlavorStamp(source.flavorOrigin);
            }
            if (comp.flavorOrigin == MilkFlavorOrigin.None && ingredientFlavor != MilkFlavorOrigin.None)
                comp.ApplyFlavorStamp(ingredientFlavor);
            if (comp.flavorOrigin == MilkFlavorOrigin.None)
            {
                for (int j = 0; j < ingredients.Count; j++)
                {
                    var fo = CompShowProducer.FlavorFromDef(ingredients[j]?.def);
                    if (fo != MilkFlavorOrigin.None)
                    {
                        comp.ApplyFlavorStamp(fo);
                        break;
                    }
                }
            }
            if (MilkCumSettings.enableMilkQuality && (ingredientQuality >= 0f || pasteurize))
            {
                float q = ingredientQuality >= 0f ? ingredientQuality : 0.55f;
                if (pasteurize)
                    q = System.Math.Max(q, 0.55f);
                comp.milkQuality = q;
            }
        }
        __result = products;
    }
}

/// <summary>冻存封装：选料阶段拒绝非优质盖章人奶，避免白扣原料。</summary>
[HarmonyPatch(typeof(Bill), nameof(Bill.IsFixedOrAllowedIngredient), typeof(Thing))]
public static class Bill_IsFixedOrAllowedIngredient_FrozenMilk_Patch
{
    [HarmonyPostfix]
    public static void Postfix(Bill __instance, Thing thing, ref bool __result)
    {
        if (!__result || thing == null || __instance?.recipe == null) return;
        if (MilkCumDefOf.MilkCum_PackFrozenBreastMilk == null || __instance.recipe != MilkCumDefOf.MilkCum_PackFrozenBreastMilk)
            return;
        if (!MilkCumSettings.enableMilkQuality) return;
        float q = MilkQualityHelper.GetStampedQuality(thing);
        if (q < 0f || !MilkQualityHelper.IsGood(q))
            __result = false;
    }
}
