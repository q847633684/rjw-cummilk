using System.Collections.Generic;
using RimWorld;
using Verse;

namespace KCDsPiercings
{
    /// <summary>
    /// Shared handling for jewelry as a physical object: putting it back into the world, and
    /// answering whether a pawn is already wearing one.
    /// </summary>
    public static class JewelryUtility
    {
        /// <summary>
        /// Drops jewelry next to a pawn at the material and quality it was made with. Used both
        /// when a piercing is cleanly removed and when a surgery refuses to go ahead.
        /// </summary>
        public static void Spawn(Pawn pawn, ThingDef def, ThingDef stuff, QualityCategory quality, int count)
        {
            Map map = pawn?.MapHeld;
            if (def == null || map == null)
            {
                return;
            }

            for (int i = 0; i < count; i++)
            {
                Thing thing = ThingMaker.MakeThing(def, stuff);
                thing.TryGetComp<CompQuality>()?.SetQuality(quality, ArtGenerationContext.Colony);
                GenPlace.TryPlaceThing(thing, pawn.PositionHeld, map, ThingPlaceMode.Near);
            }
        }

        /// <summary>
        /// Whether the pawn already wears this jewelry somewhere. Botched piercings count: the
        /// ring is still in them regardless of how badly it went in.
        /// </summary>
        public static bool AlreadyWears(Pawn pawn, ThingDef jewelry)
        {
            List<Hediff> hediffs = pawn?.health?.hediffSet?.hediffs;
            if (hediffs == null || jewelry == null)
            {
                return false;
            }

            foreach (Hediff hediff in hediffs)
            {
                if (hediff is Hediff_Piercing piercing && piercing.HasJewelry && piercing.jewelryDef == jewelry)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Whether fitting this jewelry would break its one-per-pawn rule. False for everything
        /// that has no such rule, which is all of it but the leash ring.
        /// </summary>
        public static bool WouldBreakUniqueLimit(Pawn pawn, ThingDef jewelry)
        {
            var ext = jewelry?.GetModExtension<JewelryExtension>();
            return ext != null && ext.uniquePerPawn && AlreadyWears(pawn, jewelry);
        }

        /// <summary>从手术用料里取出饰品（多件时取品质最差者为代表）。</summary>
        public static Thing PickFromIngredients(List<Thing> ingredients, out int count)
        {
            count = 0;
            if (ingredients == null) return null;

            Thing worst = null;
            QualityCategory worstQuality = QualityCategory.Legendary;

            foreach (Thing thing in ingredients)
            {
                if (thing?.def == null || !thing.def.HasModExtension<JewelryExtension>())
                    continue;

                count += thing.stackCount;

                if (!thing.TryGetQuality(out QualityCategory quality))
                    quality = QualityCategory.Normal;

                if (worst == null || quality < worstQuality)
                {
                    worst = thing;
                    worstQuality = quality;
                }
            }

            if (count < 1) count = 1;
            return worst;
        }
    }
}
