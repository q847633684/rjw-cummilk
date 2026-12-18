using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MilkCum.Core;
using RimWorld;
using Verse;

namespace MilkCum.Milk.HarmonyPatches;

/// <summary>加锁改装：产物沿用被改装件的材质、耐久、品质和颜色。1.7 的产物在 GenRecipe 里生成，不再走 RecipeWorker。</summary>
[HarmonyPatch(typeof(GenRecipe), nameof(GenRecipe.MakeRecipeProducts))]
public static class Recipe_LockGear_CopySource
{
    public static void Postfix(RecipeDef recipeDef, List<Thing> ingredients, ref IEnumerable<Thing> __result)
    {
        if (recipeDef == null || ingredients == null || __result == null) return;
        ThingDef sourceDef = SourceDef(recipeDef);
        if (sourceDef == null) return;

        Thing source = null;
        for (int i = 0; i < ingredients.Count; i++)
        {
            if (ingredients[i]?.def == sourceDef)
            {
                source = ingredients[i];
                break;
            }
        }
        if (source == null) return;

        List<Thing> products = __result as List<Thing> ?? __result.ToList();
        for (int i = 0; i < products.Count; i++)
            CopySourceState(source, products[i]);
        __result = products;
    }

    static ThingDef SourceDef(RecipeDef recipeDef)
    {
        if (recipeDef == MilkCumDefOf.MilkCum_LockPortableBreastPump) return MilkCumDefOf.MilkCum_PortableBreastPump;
        if (recipeDef == MilkCumDefOf.MilkCum_LockPortableCumPump) return MilkCumDefOf.MilkCum_PortableCumPump;
        if (recipeDef == MilkCumDefOf.MilkCum_LockPortableVaginaPump) return MilkCumDefOf.MilkCum_PortableVaginaPump;
        RecipeDef plugLock = DefDatabase<RecipeDef>.GetNamedSilentFail("MilkCum_LockAnalPlugExpandable");
        if (plugLock != null && recipeDef == plugLock)
            return DefDatabase<ThingDef>.GetNamedSilentFail("AnalPlugExpandableUL");
        return null;
    }

    static void CopySourceState(Thing source, Thing product)
    {
        if (source == null || product == null) return;
        if (product.def.MadeFromStuff && source.Stuff != null)
            product.SetStuffDirect(source.Stuff);
        if (product.def.useHitPoints)
            product.HitPoints = source.HitPoints;

        CompQuality fromQuality = source.TryGetComp<CompQuality>();
        CompQuality toQuality = product.TryGetComp<CompQuality>();
        if (fromQuality != null && toQuality != null)
            toQuality.SetQuality(fromQuality.Quality, ArtGenerationContext.Colony);

        if (source.TryGetComp<CompColorable>() != null && product.TryGetComp<CompColorable>() != null)
            product.SetColor(source.DrawColor, false);
    }
}
