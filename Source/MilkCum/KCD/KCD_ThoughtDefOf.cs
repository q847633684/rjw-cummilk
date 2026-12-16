using RimWorld;

namespace KCDsPiercings
{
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
