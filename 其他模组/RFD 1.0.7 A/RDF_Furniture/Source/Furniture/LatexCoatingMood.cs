using RimWorld;
using Verse;

namespace RDF.Furniture
{
    public enum LatexCoatingMoodContext
    {
        CoatingApplied,
        PoolSwim,
        PartialRemoval,
        FullRemoval
    }

    public enum LatexCoatingDisposition
    {
        Negative,
        Neutral,
        Positive
    }

    [DefOf]
    public static class RDFLatexCoatingThoughtDefOf
    {
        public static ThoughtDef RDF_LatexCoating_Applied_Positive;
        public static ThoughtDef RDF_LatexCoating_Applied_Neutral;
        public static ThoughtDef RDF_LatexCoating_Applied_Negative;

        public static ThoughtDef RDF_LatexPoolSwim_Positive;
        public static ThoughtDef RDF_LatexPoolSwim_Neutral;
        public static ThoughtDef RDF_LatexPoolSwim_Negative;

        public static ThoughtDef RDF_LatexCoating_PartialRemoval_Positive;
        public static ThoughtDef RDF_LatexCoating_PartialRemoval_Neutral;
        public static ThoughtDef RDF_LatexCoating_PartialRemoval_Negative;

        public static ThoughtDef RDF_LatexCoating_FullRemoval_Positive;
        public static ThoughtDef RDF_LatexCoating_FullRemoval_Neutral;
        public static ThoughtDef RDF_LatexCoating_FullRemoval_Negative;

        static RDFLatexCoatingThoughtDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(RDFLatexCoatingThoughtDefOf));
        }
    }

    public static class RDFLatexCoatingMoodUtility
    {
        // Optional RDF Traits bridge. Furniture does not depend on the Traits mod.
        // If these TraitDefs exist, they are included in disposition scoring.
        // These defNames are reserved for the future RDF Traits addon.
        public const string TraitLatexAffinity = "RDF_Trait_LatexAffinity";
        public const string TraitLatexAversion = "RDF_Trait_LatexAversion";
        public const string TraitTransformationAffinity = "RDF_Trait_TransformationAffinity";
        public const string TraitTransformationAversion = "RDF_Trait_TransformationAversion";

        public static bool IsEligible(Pawn pawn)
        {
            return pawn != null
                && !pawn.Dead
                && pawn.RaceProps != null
                && pawn.RaceProps.Humanlike
                && pawn.needs != null
                && pawn.needs.mood != null
                && pawn.needs.mood.thoughts != null;
        }

        public static LatexCoatingDisposition GetDisposition(Pawn pawn)
        {
            if (pawn == null)
            {
                return LatexCoatingDisposition.Neutral;
            }

            int score = 0;

            // Optional RDF Traits. These dominate the general vanilla tendencies.
            if (HasTrait(pawn, TraitLatexAffinity)) score += 4;
            if (HasTrait(pawn, TraitLatexAversion)) score -= 4;
            if (HasTrait(pawn, TraitTransformationAffinity)) score += 2;
            if (HasTrait(pawn, TraitTransformationAversion)) score -= 2;

            // Vanilla personality fallback, matching the existing RDF pattern of
            // combining personality instead of replacing it.
            if (HasTrait(pawn, "BodyModder")) score += 2;
            if (HasTrait(pawn, "Masochist")) score += 1;
            if (HasTrait(pawn, "BodyPurist")) score -= 3;
            if (HasTrait(pawn, "Nudist")) score -= 2;
            if (HasTrait(pawn, "Wimp")) score -= 1;

            if (score >= 2) return LatexCoatingDisposition.Positive;
            if (score <= -2) return LatexCoatingDisposition.Negative;
            return LatexCoatingDisposition.Neutral;
        }

        public static bool HasTrait(Pawn pawn, string defName)
        {
            if (pawn == null || pawn.story == null || pawn.story.traits == null || string.IsNullOrEmpty(defName))
            {
                return false;
            }

            TraitDef traitDef = DefDatabase<TraitDef>.GetNamedSilentFail(defName);
            return traitDef != null && pawn.story.traits.HasTrait(traitDef);
        }

        public static void ApplyMemory(Pawn pawn, LatexCoatingMoodContext context)
        {
            if (!IsEligible(pawn)
                || pawn.needs.mood.thoughts.memories == null)
            {
                return;
            }

            LatexCoatingDisposition disposition = GetDisposition(pawn);
            ThoughtDef thought = ThoughtFor(context, disposition);
            if (thought != null)
            {
                pawn.needs.mood.thoughts.memories.TryGainMemory(thought);
            }
        }

        private static ThoughtDef ThoughtFor(LatexCoatingMoodContext context, LatexCoatingDisposition disposition)
        {
            switch (context)
            {
                case LatexCoatingMoodContext.CoatingApplied:
                    if (disposition == LatexCoatingDisposition.Positive) return RDFLatexCoatingThoughtDefOf.RDF_LatexCoating_Applied_Positive;
                    if (disposition == LatexCoatingDisposition.Negative) return RDFLatexCoatingThoughtDefOf.RDF_LatexCoating_Applied_Negative;
                    return RDFLatexCoatingThoughtDefOf.RDF_LatexCoating_Applied_Neutral;

                case LatexCoatingMoodContext.PoolSwim:
                    if (disposition == LatexCoatingDisposition.Positive) return RDFLatexCoatingThoughtDefOf.RDF_LatexPoolSwim_Positive;
                    if (disposition == LatexCoatingDisposition.Negative) return RDFLatexCoatingThoughtDefOf.RDF_LatexPoolSwim_Negative;
                    return RDFLatexCoatingThoughtDefOf.RDF_LatexPoolSwim_Neutral;

                case LatexCoatingMoodContext.PartialRemoval:
                    // Removal reactions intentionally invert coating preference.
                    if (disposition == LatexCoatingDisposition.Positive) return RDFLatexCoatingThoughtDefOf.RDF_LatexCoating_PartialRemoval_Negative;
                    if (disposition == LatexCoatingDisposition.Negative) return RDFLatexCoatingThoughtDefOf.RDF_LatexCoating_PartialRemoval_Positive;
                    return RDFLatexCoatingThoughtDefOf.RDF_LatexCoating_PartialRemoval_Neutral;

                default:
                    if (disposition == LatexCoatingDisposition.Positive) return RDFLatexCoatingThoughtDefOf.RDF_LatexCoating_FullRemoval_Negative;
                    if (disposition == LatexCoatingDisposition.Negative) return RDFLatexCoatingThoughtDefOf.RDF_LatexCoating_FullRemoval_Positive;
                    return RDFLatexCoatingThoughtDefOf.RDF_LatexCoating_FullRemoval_Neutral;
            }
        }

        // Used by the persistent situational Thought. Three severity bands are
        // enough to make maintaining a light / medium / heavy coating feel
        // different without creating fifteen simultaneous permanent Thoughts.
        public static int PersistentThoughtStage(Pawn pawn)
        {
            Hediff_LiquidLatexCoating coating = RDFLatexCoatingUtility.GetCoating(pawn);
            if (coating == null || coating.Severity <= 0.0001f)
            {
                return -1;
            }

            int coverageBand = 0;
            if (coating.Severity > 10f) coverageBand = 2;
            else if (coating.Severity > 5f) coverageBand = 1;

            LatexCoatingDisposition disposition = GetDisposition(pawn);
            if (disposition == LatexCoatingDisposition.Positive) return 6 + coverageBand;
            if (disposition == LatexCoatingDisposition.Neutral) return 3 + coverageBand;
            return coverageBand;
        }
    }

    public class ThoughtWorker_RDFLiquidLatexCoating : ThoughtWorker
    {
        protected override ThoughtState CurrentStateInternal(Pawn p)
        {
            if (!RDFLatexCoatingMoodUtility.IsEligible(p))
            {
                return ThoughtState.Inactive;
            }

            int stage = RDFLatexCoatingMoodUtility.PersistentThoughtStage(p);
            if (stage < 0)
            {
                return ThoughtState.Inactive;
            }

            return ThoughtState.ActiveAtStage(stage);
        }
    }
}
