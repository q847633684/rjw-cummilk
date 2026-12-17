using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MilkCum.Milk.Comps;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.HarmonyPatches;

/// <summary>灌装授精管时从精液瓶复制供体与活力（写实冷链前现场封装）。</summary>
[HarmonyPatch(typeof(GenRecipe), nameof(GenRecipe.MakeRecipeProducts))]
public static class Recipe_DonorSyringe_CopyDonor
{
    public static void Postfix(RecipeDef recipeDef, List<Thing> ingredients, Pawn worker, Thing dominantIngredient, ref IEnumerable<Thing> __result)
    {
        if (recipeDef?.defName != "MilkCum_MakeDonorSyringe" || __result == null) return;
        var products = __result as List<Thing> ?? __result.ToList();
        Thing semen = null;
        for (int i = 0; i < ingredients.Count; i++)
        {
            if (ingredients[i]?.def?.defName == "Cumpilation_Cum")
            {
                semen = ingredients[i];
                break;
            }
        }
        if (semen == null) return;
        var from = semen.TryGetComp<Comp_DonorSemen>();
        var show = semen.TryGetComp<CompShowProducer>();
        for (int i = 0; i < products.Count; i++)
        {
            var syringe = products[i];
            if (syringe?.def?.defName != "MilkCum_DonorInseminationSyringe") continue;
            var to = syringe.TryGetComp<Comp_DonorSemen>();
            if (to == null) continue;
            if (from != null)
            {
                to.donor = from.donor;
                to.donorKind = from.donorKind;
                to.vitality = from.EffectiveVitality();
                to.filledAtTick = Find.TickManager?.TicksGame ?? -1;
            }
            else if (show?.producer != null)
            {
                to.donor = show.producer;
                to.donorKind = show.producerKind;
                to.vitality = Mathf.Clamp(show.producer.health?.capacities?.GetLevel(PawnCapacityDefOf.Moving) ?? 0.85f, 0.45f, 1f);
                to.filledAtTick = Find.TickManager?.TicksGame ?? -1;
            }
        }
        __result = products;
    }
}