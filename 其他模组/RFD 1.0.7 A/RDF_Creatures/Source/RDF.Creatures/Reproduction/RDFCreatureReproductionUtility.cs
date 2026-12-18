using RimWorld;
using Verse;

namespace RDF.Creatures
{
    /// <summary>
    /// Shared identity helpers for RDF reproduction.
    ///
    /// The actual RJW conception-time outcome roll lives in RDFRJWOffspringBridge so
    /// this utility stays independent of RJW and can be reused by vanilla/dev paths.
    /// </summary>
    public static class RDFCreatureReproductionUtility
    {
        public const string RubberBitchKindDefName = "RDF_RubberBitch";
        public const string SapientRubberBitchKindDefName = "RDF_SapientRubberBitch";
        public const string DollmareKindDefName = "RDF_Dollmare";
        public const string SentientDollmareKindDefName = "RDF_SentientDollmare";
        public const string LivingDisplayDollKindDefName = "RDF_LivingDisplayDoll";

        public static bool IsRubberBitch(Pawn pawn)
        {
            return pawn?.def?.defName == "RDF_RubberBitch" ||
                   pawn?.kindDef?.defName == RubberBitchKindDefName;
        }

        public static bool IsDollmare(Pawn pawn)
        {
            return pawn?.def?.defName == "RDF_Dollmare_NonSentient" ||
                   pawn?.kindDef?.defName == DollmareKindDefName;
        }

        public static bool IsRDFBreedingCreature(Pawn pawn)
        {
            return IsRubberBitch(pawn) || IsDollmare(pawn);
        }

        public static bool IsSapientRubberBitch(Pawn pawn)
        {
            return pawn?.kindDef?.defName == SapientRubberBitchKindDefName ||
                   (pawn?.RaceProps?.Humanlike == true &&
                    RDFGenesBridge.HasActiveGene(pawn, RDFGenesBridge.RubberBitchBodyGene));
        }

        public static bool IsSentientDollmare(Pawn pawn)
        {
            return pawn?.kindDef?.defName == SentientDollmareKindDefName ||
                   (pawn?.RaceProps?.Humanlike == true &&
                    RDFGenesBridge.HasActiveGene(pawn, RDFGenesBridge.DollmareBodyGene));
        }

        public static bool IsSentientDisplayDoll(Pawn pawn)
        {
            return RDFDollReproductionUtility.IsSentientDisplayDoll(pawn);
        }

        public static bool IsOrdinaryHumanlike(Pawn pawn)
        {
            return pawn?.RaceProps?.Humanlike == true &&
                   !IsSapientRubberBitch(pawn) &&
                   !IsSentientDollmare(pawn) &&
                   !IsSentientDisplayDoll(pawn);
        }

        /// <summary>
        /// Two normal Rubber Bitches are intentionally not resolved as a custom pair.
        /// Fertility/eligibility remains owned by RJW and the existing RDF anatomy bridge.
        /// </summary>
        public static bool IsExplicitlySterilePair(Pawn parentA, Pawn parentB)
        {
            return IsRubberBitch(parentA) && IsRubberBitch(parentB);
        }

        public static Pawn OtherParent(Pawn parentA, Pawn parentB, Pawn knownParent)
        {
            if (knownParent == parentA) return parentB;
            if (knownParent == parentB) return parentA;
            return null;
        }

        public static PawnKindDef KindNamed(string defName)
        {
            return string.IsNullOrEmpty(defName)
                ? null
                : DefDatabase<PawnKindDef>.GetNamedSilentFail(defName);
        }
    }
}
