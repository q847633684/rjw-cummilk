using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RDF.Biomes.Wildlife
{
    public static class RubberizedAnimalResourceUtility
    {
        private static ThingDef rubberizedLeather;
        private static ThingDef rubberizedWool;
        private static ThingDef rubberizedThrumbofur;
        private static ThingDef rubberizedMeat;

        public static ThingDef RubberizedLeather
        {
            get
            {
                if (rubberizedLeather == null)
                    rubberizedLeather = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_RubberizedLeather");
                return rubberizedLeather;
            }
        }

        public static ThingDef RubberizedWool
        {
            get
            {
                if (rubberizedWool == null)
                    rubberizedWool = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_RubberizedWool");
                return rubberizedWool;
            }
        }

        public static ThingDef RubberizedThrumbofur
        {
            get
            {
                if (rubberizedThrumbofur == null)
                    rubberizedThrumbofur = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_RubberizedThrumbofur");
                return rubberizedThrumbofur;
            }
        }


        public static ThingDef RubberizedMeat
        {
            get
            {
                if (rubberizedMeat == null)
                    rubberizedMeat = DefDatabase<ThingDef>.GetNamedSilentFail("RDF_RubberizedMeat");
                return rubberizedMeat;
            }
        }

        /// <summary>
        /// Wrap vanilla Pawn.ButcherProducts output instead of replacing the butcher algorithm.
        /// Vanilla/modded code calculates the real stack counts first. For a marked animal we
        /// only swap the final species meat and leather/hide ThingDefs, preserving all quantities.
        /// </summary>
        public static IEnumerable<Thing> ReplaceMarkedButcherProducts(Pawn pawn, IEnumerable<Thing> products)
        {
            if (products == null)
                yield break;

            if (pawn == null || !RubberizedWildlifeUtility.HasMarker(pawn) ||
                pawn.RaceProps == null)
            {
                foreach (Thing product in products)
                    yield return product;
                yield break;
            }

            ThingDef vanillaMeat = pawn.RaceProps.meatDef;
            ThingDef vanillaLeather = pawn.RaceProps.leatherDef;
            ThingDef hideReplacement = pawn.def != null && pawn.def.defName == "Thrumbo"
                ? RubberizedThrumbofur
                : RubberizedLeather;
            ThingDef meatReplacement = RubberizedMeat;

            foreach (Thing product in products)
            {
                if (product == null)
                    continue;

                if (vanillaMeat != null && product.def == vanillaMeat && meatReplacement != null)
                {
                    Thing convertedMeat = ThingMaker.MakeThing(meatReplacement);
                    convertedMeat.stackCount = product.stackCount;
                    yield return convertedMeat;
                    continue;
                }

                if (vanillaLeather != null && product.def == vanillaLeather && hideReplacement != null)
                {
                    Thing convertedHide = ThingMaker.MakeThing(hideReplacement);
                    convertedHide.stackCount = product.stackCount;
                    yield return convertedHide;
                    continue;
                }

                yield return product;
            }
        }

        public static bool IsMarkedMuffaloShearing(CompHasGatherableBodyResource comp)
        {
            if (!(comp is CompShearable))
                return false;

            Pawn pawn = comp.parent as Pawn;
            return pawn != null
                && pawn.def != null
                && pawn.def.defName == "Muffalo"
                && RubberizedWildlifeUtility.HasMarker(pawn);
        }
    }
}
