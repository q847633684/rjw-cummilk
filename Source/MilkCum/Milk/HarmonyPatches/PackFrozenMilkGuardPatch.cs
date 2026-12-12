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
/// 冻存封装：在 MakeRecipeProducts 阶段若原料不合格则不出货并退回原料（扣料已发生时的安全网）。
/// 选料阶段仍由 Bill_IsFixedOrAllowedIngredient_FrozenMilk_Patch 拦截。见 记忆库/逻辑.md §12.16。
/// </summary>
[HarmonyPatch(typeof(GenRecipe), nameof(GenRecipe.MakeRecipeProducts))]
public static class PackFrozenMilkGuardPatch
{
    [HarmonyPrefix]
    public static bool Prefix(RecipeDef recipeDef, Pawn worker, List<Thing> ingredients, ref IEnumerable<Thing> __result)
    {
        if (recipeDef == null || MilkCumDefOf.MilkCum_PackFrozenBreastMilk == null
            || recipeDef != MilkCumDefOf.MilkCum_PackFrozenBreastMilk)
            return true;
        if (!MilkCumSettings.enableMilkQuality)
            return true;

        float q = MilkQualityHelper.MinIngredientQuality(ingredients);
        if (q >= 0f && MilkQualityHelper.IsGood(q))
            return true;

        Messages.Message("MilkCum.FrozenMilkRequiresGood".Translate(), MessageTypeDefOf.RejectInput, false);
        RefundIngredients(worker, ingredients);
        __result = Enumerable.Empty<Thing>();
        return false;
    }

    static void RefundIngredients(Pawn worker, List<Thing> ingredients)
    {
        if (worker?.Map == null || ingredients == null) return;
        IntVec3 cell = worker.Position;
        for (int i = 0; i < ingredients.Count; i++)
        {
            Thing src = ingredients[i];
            if (src?.def == null) continue;
            int count = src.stackCount > 0 ? src.stackCount : 1;
            Thing copy = ThingMaker.MakeThing(src.def, src.Stuff);
            copy.stackCount = count;
            var from = src.TryGetComp<CompShowProducer>();
            var to = copy.TryGetComp<CompShowProducer>();
            if (from != null && to != null)
            {
                to.producer = from.producer;
                to.producerKind = from.producerKind;
                to.milkQuality = from.milkQuality;
                to.isColostrum = from.isColostrum;
                to.craftedAtTick = from.craftedAtTick;
                if (from.flavorOrigin != MilkFlavorOrigin.None)
                    to.ApplyFlavorStamp(from.flavorOrigin);
            }
            if (!GenPlace.TryPlaceThing(copy, cell, worker.Map, ThingPlaceMode.Near))
                copy.Destroy();
        }
    }
}
