using RimWorld;
using Verse;
using RJWQuirks;

namespace ShinyExpansion
{
    [DefOf]
    public static class ShinyExpansionDefOf
    {
        public static NeedDef Latex;
        public static QuirkDef LatexLover;
        public static ThingDef LatexVacbed;
        public static ThoughtDef LatexNeedClothingPresent;
        public static ThoughtDef LatexNeedVacbedPresent;
        public static ThoughtDef LatexNeedClothingMemory;
        public static ThoughtDef LatexNeedVacbedMemory;
        public static HediffDef LatexVacbedSealed;
        public static JobDef VacbedToy;
        public static JobDef UnsealLatexVacbed;
        public static SoundDef LatexVacbedOccupiedFemale;
        public static ThoughtDef LatexVacbedSeenExhibitionist;

        static ShinyExpansionDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(ShinyExpansionDefOf));
        }
    }
}
