using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;

namespace MilkCum.Milk.HarmonyPatches;

/// <summary>When a recipe completes, copy producer/producerKind from milk ingredients to products that have CompShowProducer (e.g. Milk made from EM_HumanMilk).</summary>
[HarmonyPatch(typeof(Bill_Production), nameof(Bill_Production.Notify_IterationCompleted))]
public static class Bill_Production_Notify_IterationCompleted_Patch
{
    [HarmonyPostfix]
    public static void Postfix(Bill_Production __instance, Pawn billDoer, List<Thing> ingredients)
    {
        if (billDoer?.Map == null || ingredients == null || __instance?.recipe?.products == null) return;

        CompShowProducer source = null;
        foreach (Thing t in ingredients)
        {
            if (t?.def == null) continue;
            var comp = t.TryGetComp<CompShowProducer>();
            if (comp == null) continue;
            // 不看 HasPawnTag/HasRaceTag：标签只控显示名，关掉后仍须继承产主
            if (comp.producer != null) { source = comp; break; }
            if (comp.producerKind != null && source == null) source = comp;
        }
        float ingredientQuality = MilkQualityHelper.MinIngredientQuality(ingredients);
        bool pasteurize = EMDefOf.EM_PasteurizeHumanMilk != null
            && __instance.recipe == EMDefOf.EM_PasteurizeHumanMilk;
        bool packFrozen = EMDefOf.EM_PackFrozenBreastMilk != null
            && __instance.recipe == EMDefOf.EM_PackFrozenBreastMilk;
        // 冻存仅接受优质及以上盖章奶（质量关则放行）
        if (packFrozen && EqualMilkingSettings.enableMilkQuality
            && (ingredientQuality < 0f || !MilkQualityHelper.IsGood(ingredientQuality)))
        {
            Messages.Message("EM.FrozenMilkRequiresGood".Translate(), MessageTypeDefOf.RejectInput, false);
            DestroyNearbyProducts(__instance, billDoer, EMDefOf.EM_FrozenBreastMilk);
            return;
        }
        if (source == null && ingredientQuality < 0f && !pasteurize) return;

        var productDefs = __instance.recipe.products;
        if (productDefs == null) return;

        var cells = new List<IntVec3> { billDoer.Position };
        if (__instance.billStack?.billGiver is Building b)
        {
            IntVec3 ic = b.InteractionCell;
            if (!cells.Contains(ic)) cells.Add(ic);
        }

        foreach (IntVec3 cell in cells)
        foreach (Thing thing in billDoer.Map.thingGrid.ThingsAt(cell))
        {
            if (thing?.def == null) continue;
            bool isProduct = false;
            for (int i = 0; i < productDefs.Count; i++)
            {
                if (productDefs[i].thingDef == thing.def) { isProduct = true; break; }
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
            // 原料本身为异种奶 Def 时继承风味
            if (comp.flavorOrigin == MilkFlavorOrigin.None)
            {
                for (int i = 0; i < ingredients.Count; i++)
                {
                    var fo = CompShowProducer.FlavorFromDef(ingredients[i]?.def);
                    if (fo != MilkFlavorOrigin.None)
                    {
                        comp.ApplyFlavorStamp(fo);
                        break;
                    }
                }
            }
            if (EqualMilkingSettings.enableMilkQuality && (ingredientQuality >= 0f || pasteurize))
            {
                float q = ingredientQuality >= 0f ? ingredientQuality : 0.55f;
                if (pasteurize)
                    q = System.Math.Max(q, 0.55f);
                comp.milkQuality = q;
            }
        }
    }

    static void DestroyNearbyProducts(Bill_Production bill, Pawn billDoer, ThingDef productDef)
    {
        if (billDoer?.Map == null || productDef == null) return;
        var cells = new System.Collections.Generic.List<IntVec3> { billDoer.Position };
        if (bill.billStack?.billGiver is Building b && !cells.Contains(b.InteractionCell))
            cells.Add(b.InteractionCell);
        foreach (IntVec3 cell in cells)
        foreach (Thing thing in billDoer.Map.thingGrid.ThingsAt(cell).ToList())
        {
            if (thing?.def == productDef)
                thing.Destroy();
        }
    }
}
