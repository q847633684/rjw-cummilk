using RimWorld;
using UnityEngine;
using Verse;

namespace BodyFluid.KCD;
    /// <summary>
    /// Ceilings KCD_BodyModSuppression, however much body modification a pawn is carrying.
    ///
    /// Ideology's own slave collar is 0.15 and the base suppression fall rate never exceeds 0.2, so
    /// without a ceiling a single legendary leash ring (0.08 x 2.2 = 0.176) already beats a collar,
    /// and bells - which have no one-per-pawn rule and fit at nine sites - stack past it without
    /// limit.
    ///
    /// The cap lives on the stat rather than on the consumer so that it is shared: tattoos and
    /// later surgeries compete with piercings for the same budget instead of each bringing their
    /// own. That is the intended reading - all body modification together is worth at most one
    /// collar - and it means a new source inherits the ceiling without re-implementing it.
    ///
    /// Attaching any StatPart here also has a second, load-bearing effect. StatDef.IsImmutable
    /// returns false as soon as a stat has parts, which keeps this stat out of vanilla's permanent
    /// immutableStatCache. Without that, StatWorker.GetValue(Thing) would cache the first value it
    /// ever computed for a pawn and never recompute, because SetImmutability only learns that a
    /// stat can change by scanning DECLARED def data - trait degrees, precepts, and
    /// HediffDef.stages[].statOffsets. Ours is never declared in a hediff stage: it lives in
    /// JewelryExtension.statOffsets on a ThingDef and is merged into the stage at runtime by
    /// Hediff_Piercing.ScaleStage. The symptom, before this existed, was a leash ring still
    /// suppressing a slave after the piercing had been removed, permanently and across saves.
    ///
    /// So do not remove this part on the grounds that maxValue on the StatDef would clamp the same
    /// number. It would, and the caching would come back.
    /// </summary>
    public class StatPart_BodyModSuppressionCap : StatPart
    {
        public float maxOffset = 0.15f;

        public override void TransformValue(StatRequest req, ref float val)
        {
            val = Mathf.Min(val, maxOffset);
        }

        public override string ExplanationPart(StatRequest req)
        {
            if (!req.HasThing || !(req.Thing is Pawn pawn))
            {
                return null;
            }

            // Only worth explaining when it actually bit. Recomputing unfinalized rather than
            // reading the finished value, which is already clamped and would never show a cap.
            float raw = KCD_StatDefOf.KCD_BodyModSuppression.Worker.GetValueUnfinalized(StatRequest.For(pawn));
            if (raw <= maxOffset)
            {
                return null;
            }

            return "BodyFluid.KCD.BodyModSuppressionCapped".Translate(maxOffset.ToStringPercent());
        }
    }
