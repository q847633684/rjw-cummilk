using System.Collections.Generic;
using RimWorld;
using Verse;

namespace KCDsPiercings
{
    /// <summary>
    /// Hung on a ThoughtDef to say "this is the bespoke version of some other thought, for one
    /// specific kind of jewelry".
    ///
    ///   &lt;modExtensions&gt;
    ///     &lt;li Class="KCDsPiercings.PiercingThoughtExtension"&gt;
    ///       &lt;jewelry&gt;KCD_Jewelry_Dangle&lt;/jewelry&gt;
    ///       &lt;replaces&gt;KCD_Thought_Piercing_Lobe&lt;/replaces&gt;
    ///     &lt;/li&gt;
    ///   &lt;/modExtensions&gt;
    ///
    /// Naming the thought being replaced, rather than just the hediff, is what keeps this from
    /// trampling the trait variants. A bespoke dangle thought can supersede the default earlobe
    /// reaction while leaving the Ascetic and Nudist versions of it alone to do their own thing.
    /// </summary>
    public class PiercingThoughtExtension : DefModExtension
    {
        /// <summary>The jewelry this bespoke reaction is written for.</summary>
        public ThingDef jewelry;

        /// <summary>
        /// The thought this stands in for while that jewelry is worn. The replaced thought falls
        /// silent; this one speaks instead. Leave null and this thought simply stacks.
        /// </summary>
        public ThoughtDef replaces;

        /// <summary>
        /// For ThoughtWorker_JewelryWorn: how many pieces of this jewelry the pawn must be wearing
        /// to reach each stage. One entry per stage, ascending. One bell is embarrassing; six is a
        /// different sentence, and this is what lets the prose say so.
        ///
        /// Defaults to 1, 3, 6 when unset.
        /// </summary>
        public List<int> countThresholds;
    }
}
