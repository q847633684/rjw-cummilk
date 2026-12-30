using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace BodyFluid.KCD;
    /// <summary>
    /// Dampens piercing site and bespoke thoughts the way vanilla dampens repeats of one thought.
    /// Every site has its own ThoughtDef, so vanilla's stacking never applies to them, and without
    /// this a heavily pierced pawn's thoughts add up without limit.
    ///
    /// Each pooled thought is scaled by (1 - m^N) / ((1 - m) N), where N is the pawn's clean
    /// piercings at any healing stage. The pool then totals its average times the sum of m^i for
    /// i below N, the same series vanilla applies to stacked memories, and the result does not
    /// depend on which piercing came first. Botches and the removal scar keep their full weight.
    /// </summary>
    public static class PiercingMoodPooling
    {
        /// <summary>Vanilla's default ThoughtDef.stackedEffectMultiplier.</summary>
        private const float StackedEffectMultiplier = 0.75f;

        public static float MoodMultiplier(Pawn pawn, ThoughtDef thought)
        {
            if (!IsPooled(thought))
            {
                return 1f;
            }

            int count = CleanPiercingCount(pawn);
            if (count <= 1)
            {
                return 1f;
            }

            return (1f - Mathf.Pow(StackedEffectMultiplier, count)) / ((1f - StackedEffectMultiplier) * count);
        }

        /// <summary>
        /// The needs tab rounds each thought to a whole number, so a heavily pierced pawn shows a
        /// column of zeros and ones. The appended line says why.
        /// </summary>
        public static string AnnotateDescription(Pawn pawn, ThoughtDef thought, string description)
        {
            float multiplier = MoodMultiplier(pawn, thought);
            if (multiplier >= 1f)
            {
                return description;
            }

            return description + "\n" + "BodyFluid.KCD.PiercingMoodPooled".Translate(
                multiplier.ToStringPercent().Named("PERCENT"),
                CleanPiercingCount(pawn).Named("COUNT"));
        }

        private static bool IsPooled(ThoughtDef thought)
        {
            HediffDef hediff = thought.hediff;
            return hediff != null
                && typeof(Hediff_Piercing).IsAssignableFrom(hediff.hediffClass)
                && !BodyModExtension.IsBotched(hediff);
        }

        private static int CleanPiercingCount(Pawn pawn)
        {
            List<Hediff> hediffs = pawn?.health?.hediffSet?.hediffs;
            if (hediffs == null)
            {
                return 0;
            }

            int count = 0;
            foreach (Hediff hediff in hediffs)
            {
                if (hediff is Hediff_Piercing && !BodyModExtension.IsBotched(hediff.def))
                {
                    count++;
                }
            }

            return count;
        }
    }
