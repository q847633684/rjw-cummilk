using System.Collections.Generic;
using RimWorld;
using Verse;

namespace KCDsPiercings
{
    /// <summary>
    /// The registry of bespoke jewelry reactions, and the one place that answers "is this thought
    /// being spoken for by a more specific one right now?".
    ///
    /// Built once on first use. Def databases are fully loaded long before any pawn has a mood,
    /// so there is no ordering problem in doing it lazily.
    /// </summary>
    public static class PiercingThoughtOverrides
    {
        private static Dictionary<ThoughtDef, HashSet<ThingDef>> replacements;

        /// <summary>
        /// Whether a bespoke thought covers this pawn's jewelry at this site, and the given
        /// thought should therefore keep quiet.
        /// </summary>
        public static bool IsReplacedFor(Pawn pawn, ThoughtDef thought, HediffDef hediff)
        {
            Build();

            if (!replacements.TryGetValue(thought, out HashSet<ThingDef> jewelry))
            {
                return false;
            }

            ThingDef worn = WornJewelry(pawn, hediff);
            return worn != null && jewelry.Contains(worn);
        }

        /// <summary>
        /// What the pawn actually has in the given site, or null if nothing or if the piercing
        /// predates jewelry being tracked at all.
        /// </summary>
        public static ThingDef WornJewelry(Pawn pawn, HediffDef hediff)
        {
            if (hediff == null)
            {
                return null;
            }

            List<Hediff> hediffs = pawn?.health?.hediffSet?.hediffs;
            if (hediffs == null)
            {
                return null;
            }

            foreach (Hediff h in hediffs)
            {
                if (h.def == hediff && h is Hediff_Piercing piercing && piercing.HasJewelry)
                {
                    return piercing.jewelryDef;
                }
            }

            return null;
        }

        private static void Build()
        {
            if (replacements != null)
            {
                return;
            }

            replacements = new Dictionary<ThoughtDef, HashSet<ThingDef>>();

            foreach (ThoughtDef thought in DefDatabase<ThoughtDef>.AllDefsListForReading)
            {
                var ext = thought.GetModExtension<PiercingThoughtExtension>();
                if (ext?.jewelry == null || ext.replaces == null)
                {
                    continue;
                }

                if (!replacements.TryGetValue(ext.replaces, out HashSet<ThingDef> jewelry))
                {
                    jewelry = new HashSet<ThingDef>();
                    replacements[ext.replaces] = jewelry;
                }

                jewelry.Add(ext.jewelry);
            }
        }
    }
}
