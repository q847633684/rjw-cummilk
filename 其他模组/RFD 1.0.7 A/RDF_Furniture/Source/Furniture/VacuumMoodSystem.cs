using RimWorld;
using Verse;

namespace RDF.Furniture
{
    public enum VacuumMoodContext
    {
        BedSleep,
        CubeVoluntary,
        CubeAssisted
    }

    public enum VacuumMoodDisposition
    {
        Negative,
        Neutral,
        Positive
    }

    [DefOf]
    public static class RDFVacuumThoughtDefOf
    {
        public static ThoughtDef RDF_VacuumBed_Positive;
        public static ThoughtDef RDF_VacuumBed_Neutral;
        public static ThoughtDef RDF_VacuumBed_Negative;

        public static ThoughtDef RDF_VacuumCube_Positive;
        public static ThoughtDef RDF_VacuumCube_Neutral;
        public static ThoughtDef RDF_VacuumCube_Negative;

        public static ThoughtDef RDF_AssistedVacuumCube_Positive;
        public static ThoughtDef RDF_AssistedVacuumCube_Neutral;
        public static ThoughtDef RDF_AssistedVacuumCube_Negative;

        static RDFVacuumThoughtDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(RDFVacuumThoughtDefOf));
        }
    }

    public static class VacuumMoodUtility
    {
        // Furniture v0.12 intentionally contains no Ideology/precept checks.
        // Ideology integration belongs in the separate RDF Ideology addon.
        public static VacuumMoodDisposition GetDisposition(Pawn pawn)
        {
            if (pawn == null)
            {
                return VacuumMoodDisposition.Neutral;
            }

            int score = 0;

            // Strongly relevant vanilla traits.
            if (HasTrait(pawn, "Masochist"))
            {
                score += 3;
            }

            if (HasTrait(pawn, "Undergrounder"))
            {
                score += 1;
            }

            if (HasTrait(pawn, "BodyModder"))
            {
                score += 1;
            }

            if (HasTrait(pawn, "Wimp"))
            {
                score -= 3;
            }

            if (HasTrait(pawn, "Nervous"))
            {
                score -= 2;
            }

            if (HasTrait(pawn, "Neurotic"))
            {
                score -= 1;
            }

            if (HasTrait(pawn, "BodyPurist"))
            {
                score -= 1;
            }

            if (score >= 2)
            {
                return VacuumMoodDisposition.Positive;
            }

            if (score <= -2)
            {
                return VacuumMoodDisposition.Negative;
            }

            return VacuumMoodDisposition.Neutral;
        }

        private static bool HasTrait(Pawn pawn, string defName)
        {
            if (pawn.story == null || pawn.story.traits == null)
            {
                return false;
            }

            TraitDef traitDef = DefDatabase<TraitDef>.GetNamedSilentFail(defName);
            return traitDef != null && pawn.story.traits.HasTrait(traitDef);
        }

        public static bool IsEligibleAdult(Pawn pawn)
        {
            return pawn != null
                && pawn.RaceProps != null
                && pawn.RaceProps.Humanlike
                && (pawn.DevelopmentalStage & DevelopmentalStage.Adult) != 0;
        }

        public static void ApplyThought(Pawn pawn, VacuumMoodContext context)
        {
            if (!IsEligibleAdult(pawn)
                || pawn.needs == null
                || pawn.needs.mood == null
                || pawn.needs.mood.thoughts == null
                || pawn.needs.mood.thoughts.memories == null)
            {
                return;
            }

            VacuumMoodDisposition disposition = GetDisposition(pawn);
            ThoughtDef def = ThoughtFor(context, disposition);
            if (def != null)
            {
                pawn.needs.mood.thoughts.memories.TryGainMemory(def);
            }
        }

        private static ThoughtDef ThoughtFor(VacuumMoodContext context, VacuumMoodDisposition disposition)
        {
            switch (context)
            {
                case VacuumMoodContext.BedSleep:
                    if (disposition == VacuumMoodDisposition.Positive) return RDFVacuumThoughtDefOf.RDF_VacuumBed_Positive;
                    if (disposition == VacuumMoodDisposition.Negative) return RDFVacuumThoughtDefOf.RDF_VacuumBed_Negative;
                    return RDFVacuumThoughtDefOf.RDF_VacuumBed_Neutral;

                case VacuumMoodContext.CubeAssisted:
                    if (disposition == VacuumMoodDisposition.Positive) return RDFVacuumThoughtDefOf.RDF_AssistedVacuumCube_Positive;
                    if (disposition == VacuumMoodDisposition.Negative) return RDFVacuumThoughtDefOf.RDF_AssistedVacuumCube_Negative;
                    return RDFVacuumThoughtDefOf.RDF_AssistedVacuumCube_Neutral;

                default:
                    if (disposition == VacuumMoodDisposition.Positive) return RDFVacuumThoughtDefOf.RDF_VacuumCube_Positive;
                    if (disposition == VacuumMoodDisposition.Negative) return RDFVacuumThoughtDefOf.RDF_VacuumCube_Negative;
                    return RDFVacuumThoughtDefOf.RDF_VacuumCube_Neutral;
            }
        }
    }
}
