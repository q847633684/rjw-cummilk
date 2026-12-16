using System.Collections.Generic;
using System.Linq;
using MilkCum.Milk.Helpers;
using RimWorld;
using rjw;
using Verse;

namespace KCDsPiercings
{
    /// <summary>
    /// The worker behind every install surgery in the mod. It does four things:
    ///
    /// - gates a bill on anatomy actually present, for the genital sites. RJW (and real life)
    ///   decouple gender from anatomy, and every organ hangs off the same Genitals BodyPartDef,
    ///   so appliedOnFixedBodyParts can't tell a penis from a vagina and the check has to be here.
    /// - copies the consumed jewelry onto the piercing it creates, so the material and quality
    ///   survive the operation.
    /// - relaxes vanilla's added-part filter, so an implant at a site does not hide its piercings.
    /// - leaves prisoners and slaves a memory of being pierced against their will, and a grudge
    ///   against the surgeon.
    ///
    /// Extends Recipe_InstallImplant, not Recipe_Surgery: only the former has an ApplyOnPawn that
    /// actually adds the hediff. Everything else about the surgery stays in XML.
    /// </summary>
    public class Recipe_CosmeticSurgery : Recipe_InstallImplant
    {
        /// <summary>
        /// Vanilla drops any part that already carries a directly added part, which is what stops a
        /// bionic hand being fitted to a bionic arm. A piercing replaces nothing and occupies
        /// nothing, so the rule does not apply here: it would hide every piercing at a site behind
        /// an unrelated implant, dentures taking the lip sites and an aesthetic nose the nostril.
        /// The rest of vanilla's filter is kept, so a missing part, a repeat, and a site already
        /// pierced cleanly or botched all still refuse.
        /// </summary>
        public override IEnumerable<BodyPartRecord> GetPartsToApplyOn(Pawn pawn, RecipeDef recipe)
        {
            HediffSet health = pawn.health.hediffSet;
            return MedicalRecipesUtility.GetFixedPartsToApplyOn(recipe, pawn, record =>
                health.GetNotMissingParts().Contains(record)
                && !health.hediffs.Any(hediff => hediff.Part == record
                    && (hediff.def == recipe.addsHediff || !recipe.CompatibleWithHediff(hediff.def))));
        }

        public override bool AvailableOnNow(Thing thing, BodyPartRecord part = null)
        {
            if (!base.AvailableOnNow(thing, part))
            {
                return false;
            }

            if (!(thing is Pawn pawn))
            {
                return false;
            }

            if (!pawn.IsAdult())
            {
                return false;
            }

            var ext = recipe.GetModExtension<CosmeticSurgeryExtension>();
            if (ext == null || ext.requiredFamily == GenitalFamily.Undefined)
            {
                return true;
            }

            return HasAnatomy(pawn, ext.requiredFamily);
        }

        /// <summary>
        /// Runs the surgery, then stamps the jewelry that went into it onto the piercing.
        ///
        /// The jewelry is read out of the ingredient list before base runs, because by the time
        /// the hediff exists the ingredients have been consumed.
        /// </summary>
        public override void ApplyOnPawn(Pawn pawn, BodyPartRecord part, Pawn billDoer, List<Thing> ingredients, Bill bill)
        {
            Thing jewelry = PickJewelry(ingredients, out int count);
            ThingDef jewelryDef = jewelry?.def;
            ThingDef stuff = jewelry?.Stuff;
            QualityCategory quality = QualityCategory.Normal;
            jewelry?.TryGetQuality(out quality);

            // One-per-pawn jewelry that the pawn already wears. Nothing could have caught this at
            // bill time, because until the ingredients turned up the recipe had no idea which
            // jewelry it was fitting. So the surgeon opens the patient, sees the ring already
            // there, and closes them back up.
            //
            // The jewelry goes back on the floor rather than being consumed. Losing the surgeon's
            // time to a wasted trip is a fair price for the mistake; quietly eating a legendary
            // gold leash ring is not.
            if (JewelryUtility.WouldBreakUniqueLimit(pawn, jewelryDef))
            {
                JewelryUtility.Spawn(pawn, jewelryDef, stuff, quality, count);
                Messages.Message(
                    "KCD_AlreadyWearsUniqueJewelry".Translate(
                        pawn.LabelShortCap.Named("PAWN"),
                        jewelryDef.label.Named("JEWELRY")),
                    pawn,
                    MessageTypeDefOf.NegativeEvent,
                    historical: false);
                return;
            }

            if (pawn.IsPrisoner || pawn.IsSlave)
            {
                RememberForcedPiercing(pawn, billDoer);
            }

            base.ApplyOnPawn(pawn, part, billDoer, ingredients, bill);

            if (jewelryDef == null)
            {
                return;
            }

            FindInstalledPiercing(pawn, part)?.SetJewelry(jewelryDef, stuff, quality, count);
        }

        private static void RememberForcedPiercing(Pawn pawn, Pawn surgeon)
        {
            MemoryThoughtHandler memories = pawn.needs?.mood?.thoughts?.memories;
            if (memories == null)
            {
                return;
            }

            // Each pair splits on Masochist in XML, so only one of each takes effect.
            memories.TryGainMemory(KCD_ThoughtDefOf.KCD_Thought_ForcedPiercing);
            memories.TryGainMemory(KCD_ThoughtDefOf.KCD_Thought_ForcedPiercing_Masochist);

            if (surgeon != null && surgeon != pawn)
            {
                memories.TryGainMemory(KCD_ThoughtDefOf.KCD_Thought_ForcedPiercingSurgeon, surgeon);
                memories.TryGainMemory(KCD_ThoughtDefOf.KCD_Thought_ForcedPiercingSurgeon_Masochist, surgeon);
            }
        }

        /// <summary>
        /// The jewelry among the ingredients, plus how many pieces went in. Sites that take a
        /// pair consume two.
        ///
        /// Where the pieces differ, the worst of them is taken as representative. A pair made of
        /// one awful ring and one legendary one should get a piercing that reflects the awful one,
        /// and it means the pieces handed back on removal are never better than what was supplied.
        /// </summary>
        private static Thing PickJewelry(List<Thing> ingredients, out int count)
        {
            count = 0;
            if (ingredients == null)
            {
                return null;
            }

            Thing worst = null;
            QualityCategory worstQuality = QualityCategory.Legendary;

            foreach (Thing thing in ingredients)
            {
                if (thing?.def == null || !thing.def.HasModExtension<JewelryExtension>())
                {
                    continue;
                }

                count += thing.stackCount;

                if (!thing.TryGetQuality(out QualityCategory quality))
                {
                    quality = QualityCategory.Normal;
                }

                if (worst == null || quality < worstQuality)
                {
                    worst = thing;
                    worstQuality = quality;
                }
            }

            if (count < 1)
            {
                count = 1;
            }

            return worst;
        }

        /// <summary>
        /// The piercing this operation just created. Checks the botched hediff as well as the
        /// clean one: a failed surgery still leaves the jewelry in the wound, and a botched gold
        /// dangle should say so.
        /// </summary>
        private Hediff_Piercing FindInstalledPiercing(Pawn pawn, BodyPartRecord part)
        {
            List<Hediff> hediffs = pawn?.health?.hediffSet?.hediffs;
            if (hediffs == null)
            {
                return null;
            }

            for (int i = hediffs.Count - 1; i >= 0; i--)
            {
                if (!(hediffs[i] is Hediff_Piercing piercing) || piercing.Part != part)
                {
                    continue;
                }

                if (piercing.def == recipe.addsHediff || piercing.def == recipe.addsHediffOnFailure)
                {
                    return piercing;
                }
            }

            return null;
        }

        /// <summary>
        /// Asks RJW what the pawn actually has.
        /// A pawn with both a penis and a vagina passes both checks,
        /// and is legitimately offered both surgeries.
        /// </summary>
        private static bool HasAnatomy(Pawn pawn, GenitalFamily family)
        {
            switch (family)
            {
                case GenitalFamily.Penis:
                    return Genital_Helper.has_male_bits(pawn);
                case GenitalFamily.Vagina:
                    return Genital_Helper.has_vagina(pawn);
                case GenitalFamily.Anus:
                    return Genital_Helper.has_anus(pawn);
                case GenitalFamily.Breasts:
                    return Genital_Helper.has_breasts(pawn);
                default:
                    return true;
            }
        }
    }
}
