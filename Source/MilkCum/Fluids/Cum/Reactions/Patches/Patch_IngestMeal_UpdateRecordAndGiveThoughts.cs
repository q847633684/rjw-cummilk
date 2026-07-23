using HarmonyLib;
using RimWorld;
using rjw;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace MilkCum.Fluids.Cum.Reactions.Patches
{
    /// <summary>
    /// I have one IngestionOutcomeDoer but it's not enough. The individual outcome-doers are not used in meals. 
    /// This triggers all (relevant) ingredients to give their thoughts. 
    /// This also means that if a meal is made of cum and insect jelly, the eater will get two thoughts. 
    /// 
    /// AmountEaten uses ingestedCount×unitAmount (see <see cref="IngestionOutcomeDoer_RecordEatenFluid"/>).
    /// Meals pass ingestedCount=1: one dining event worth <c>unitAmount</c> ml per fluid ingredient (exact recipe mass is unknown).
    /// </summary>
    [HarmonyPatch(typeof(ThingComp), nameof(ThingComp.PostIngested))]
    public class Patch_IngestMeal_UpdateRecordAndGiveThoughts
    {
        public static void Postfix(Pawn ingester, ThingComp __instance)
        {
            if (ingester == null || ingester.IsAnimal()) return;
            if (__instance == null) return;

            if (__instance is CompIngredients meal && meal.ingredients != null && meal.ingredients.Count > 0)
            {
                foreach (var ingredient in meal.ingredients)
                {
                    if (ingredient == null || ingredient.ingestible == null || ingredient.ingestible.outcomeDoers == null) continue;

                    IEnumerable<IngestionOutcomeDoer_RecordEatenFluid> eatenFluidsOutcomeDoers = 
                        ingredient.ingestible.outcomeDoers
                        .Where(doer => doer is IngestionOutcomeDoer_RecordEatenFluid)
                        .Cast<IngestionOutcomeDoer_RecordEatenFluid>();

                    foreach (IngestionOutcomeDoer_RecordEatenFluid fluidIngestionDoer in eatenFluidsOutcomeDoers)
                    {
                        ModLog.Debug($"{ingester} ate {meal.parent} with ingredient {ingredient}");
                        // One meal dining → one unit of fluid-record amount (unitAmount from the ingredient Def).
                        fluidIngestionDoer.DoIngestionOutcome(ingester, meal.parent, 1);
                    }
                }
            }

        }
    }
}
