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
            float offset = OffsetFor(req);
            if (offset > 0f)
            {
                val -= offset;
            }
        }

        public override string ExplanationPart(StatRequest req)
        {
            float offset = OffsetFor(req);
            if (offset <= 0f)
            {
                return null;
            }

            return "BodyFluid.KCD.BodyModSuppressionExplanation.Stat".Translate(offset.ToStringPercent());
        }

        /// <summary>
        /// What this pawn's body modifications are worth. Reading the pawn's own stat rather than
        /// walking their hediffs keeps the quality and jewelry-type scaling in
        /// Hediff_Piercing.ScaleStage as the single place that arithmetic lives.
        ///
        /// Already capped: the ceiling is a StatPart on KCD_BodyModSuppression itself, so every
        /// source of body modification shares one budget. See StatPart_BodyModSuppressionCap.
        /// </summary>
        private static float OffsetFor(StatRequest req)
        {
            if (!req.HasThing || !(req.Thing is Pawn pawn))
            {
                return 0f;
            }

            return pawn.GetStatValue(KCD_StatDefOf.KCD_BodyModSuppression);
        }
    }
