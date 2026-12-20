using RimWorld;
using Verse;

namespace KCDsPiercings
{
    /// <summary>
    /// Defs this mod's code needs by name. Using a DefOf rather than a DefDatabase lookup means a
    /// missing or misspelled def is reported once at startup instead of throwing at the call site.
    /// </summary>
    [DefOf]
    public static class KCD_StatDefOf
    {
        public static StatDef KCD_BodyModSuppression;

        static KCD_StatDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(KCD_StatDefOf));
        }
    }

    [DefOf]
    public static class KCD_ThoughtDefOf
    {
        public static ThoughtDef KCD_Thought_ForcedPiercing;
        public static ThoughtDef KCD_Thought_ForcedPiercingSurgeon;
        public static ThoughtDef KCD_Thought_ForcedPiercing_Masochist;
        public static ThoughtDef KCD_Thought_ForcedPiercingSurgeon_Masochist;

        static KCD_ThoughtDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(KCD_ThoughtDefOf));
        }
    }
}
