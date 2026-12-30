using RimWorld;
using UnityEngine;
using Verse;

namespace BodyFluid.KCD;
    /// <summary>
    /// Carries KCD_BodyModSuppression onto SlaveSuppressionFallRate, so that a bell or a leash ring
    /// actually keeps a slave suppressed instead of only claiming to.
    ///
    /// Patched into the vanilla stat's parts list by 1.6/Patches/Stat_SlaveSuppression.xml, which
    /// only runs when Ideology is active. Without Ideology neither this class nor the stat it
    /// modifies is ever instantiated.
    ///
    /// Subtracts, matching the StatPart_GearStatOffset entry alongside it: a higher offset means a
    /// slower fall, which means the slave stays suppressed longer.
    /// </summary>
    public class StatPart_BodyModSuppression : StatPart
    {
        public override void TransformValue(StatRequest req, ref float val)
        {
            float baseOffset = BaseOffsetFor(req);
            float heavyMetal = HeavyMetalOffsetFor(req);
            float total = baseOffset + heavyMetal;
            if (total > 0f)
            {
                val -= total;
            }
        }

        public override string ExplanationPart(StatRequest req)
        {
            float baseOffset = BaseOffsetFor(req);
            float heavyMetal = HeavyMetalOffsetFor(req);
            if (baseOffset <= 0f && heavyMetal <= 0f)
            {
                return null;
            }

            if (baseOffset > 0f && heavyMetal > 0f)
            {
                return "BodyFluid.KCD.BodyModSuppressionExplanation.Stat".Translate(baseOffset.ToStringPercent())
                    + "\n"
                    + "BodyFluid.KCD.HeavyMetalSuppressionExplanation.Stat".Translate(heavyMetal.ToStringPercent());
            }

            if (heavyMetal > 0f)
            {
                return "BodyFluid.KCD.HeavyMetalSuppressionExplanation.Stat".Translate(heavyMetal.ToStringPercent());
            }

            return "BodyFluid.KCD.BodyModSuppressionExplanation.Stat".Translate(baseOffset.ToStringPercent());
        }

        /// <summary>
        /// What this pawn's body modifications are worth. Reading the pawn's own stat rather than
        /// walking their hediffs keeps the quality and jewelry-type scaling in
        /// Hediff_Piercing.ScaleStage as the single place that arithmetic lives.
        ///
        /// Already capped: the ceiling is a StatPart on KCD_BodyModSuppression itself, so every
        /// source of body modification shares one budget. See StatPart_BodyModSuppressionCap.
        /// </summary>
        private static float BaseOffsetFor(StatRequest req)
        {
            if (!req.HasThing || !(req.Thing is Pawn pawn))
            {
                return 0f;
            }

            return pawn.GetStatValue(KCD_StatDefOf.KCD_BodyModSuppression);
        }

        private static float HeavyMetalOffsetFor(StatRequest req)
        {
            if (!req.HasThing || !(req.Thing is Pawn pawn))
            {
                return 0f;
            }

            return PiercingEffectRules.HeavyMetalSuppressionBonus(pawn);
        }
    }
