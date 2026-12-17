using System.Collections.Generic;
using RimWorld;
using Verse;

namespace KCDsPiercings
{
    [StaticConstructorOnStartup]
    public static class PiercingSiteCatalog
    {
        static readonly Dictionary<HediffDef, List<ThingCategoryDef>> ByHediff = new();

        static PiercingSiteCatalog()
        {
            foreach (RecipeDef recipe in DefDatabase<RecipeDef>.AllDefsListForReading)
            {
                if (recipe.addsHediff == null) continue;
                if (recipe.workerClass == null || !typeof(Recipe_CosmeticSurgery).IsAssignableFrom(recipe.workerClass))
                    continue;
                var ext = recipe.GetModExtension<PiercingSiteJewelryFilterExtension>();
                if (ext?.jewelryCategories == null || ext.jewelryCategories.Count == 0) continue;
                if (!ByHediff.ContainsKey(recipe.addsHediff))
                    ByHediff[recipe.addsHediff] = new List<ThingCategoryDef>(ext.jewelryCategories);
            }
        }

        public static bool SiteAcceptsJewelry(HediffDef piercingDef, ThingDef jewelry)
        {
            if (piercingDef == null || jewelry == null) return false;
            if (!ByHediff.TryGetValue(piercingDef, out var cats)) return false;
            for (int i = 0; i < cats.Count; i++)
            {
                if (jewelry.IsWithinCategory(cats[i])) return true;
            }
            return false;
        }

        public static bool SiteAcceptsChain(HediffDef piercingDef)
            => piercingDef != null
               && !BodyModExtension.IsBotched(piercingDef)
               && piercingDef.defName != "KCD_Piercing_Corset";
    }
}