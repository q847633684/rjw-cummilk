using RimWorld;
using Verse;

namespace RDF.Events.Fog
{
    public enum RDFPinkFogDisposition
    {
        Negative,
        Neutral,
        Positive
    }

    // Adult-only arousal-themed thought for Pink Latex Fog.
    // The disposition scoring intentionally mirrors RDF Furniture's established
    // latex coating preference logic, but uses defName lookups so RDF Events remains standalone.
    public class ThoughtWorker_RDFPinkLatexFog : ThoughtWorker
    {
        private const string PinkFogConditionDefName = "RDF_PinkLatexFog";

        protected override ThoughtState CurrentStateInternal(Pawn pawn)
        {
            if (!Eligible(pawn) || !HasPinkFog(pawn.MapHeld))
            {
                return ThoughtState.Inactive;
            }

            bool exposed = pawn.Spawned
                && pawn.Map != null
                && !pawn.Position.Roofed(pawn.Map);

            RDFPinkFogDisposition disposition = GetDisposition(pawn);
            int stage;

            if (disposition == RDFPinkFogDisposition.Positive)
            {
                stage = exposed ? 5 : 4;
            }
            else if (disposition == RDFPinkFogDisposition.Negative)
            {
                stage = exposed ? 1 : 0;
            }
            else
            {
                stage = exposed ? 3 : 2;
            }

            return ThoughtState.ActiveAtStage(stage);
        }

        private static bool Eligible(Pawn pawn)
        {
            return pawn != null
                && !pawn.Dead
                && pawn.RaceProps != null
                && pawn.RaceProps.Humanlike
                && !pawn.RaceProps.IsMechanoid
                && (pawn.DevelopmentalStage & DevelopmentalStage.Adult) != 0
                && pawn.needs != null
                && pawn.needs.mood != null
                && pawn.needs.mood.thoughts != null
                && pawn.MapHeld != null;
        }

        private static RDFPinkFogDisposition GetDisposition(Pawn pawn)
        {
            int score = 0;

            // Optional RDF Traits bridge. These dominate the vanilla tendencies.
            if (HasTrait(pawn, "RDF_Trait_LatexAffinity")) score += 4;
            if (HasTrait(pawn, "RDF_Trait_LatexAversion")) score -= 4;
            if (HasTrait(pawn, "RDF_Trait_TransformationAffinity")) score += 2;
            if (HasTrait(pawn, "RDF_Trait_TransformationAversion")) score -= 2;

            // Same vanilla fallback used by RDF Furniture's coating disposition helper.
            if (HasTrait(pawn, "BodyModder")) score += 2;
            if (HasTrait(pawn, "Masochist")) score += 1;
            if (HasTrait(pawn, "BodyPurist")) score -= 3;
            if (HasTrait(pawn, "Nudist")) score -= 2;
            if (HasTrait(pawn, "Wimp")) score -= 1;

            if (score >= 2) return RDFPinkFogDisposition.Positive;
            if (score <= -2) return RDFPinkFogDisposition.Negative;
            return RDFPinkFogDisposition.Neutral;
        }

        private static bool HasTrait(Pawn pawn, string defName)
        {
            if (pawn == null
                || pawn.story == null
                || pawn.story.traits == null
                || string.IsNullOrEmpty(defName))
            {
                return false;
            }

            TraitDef traitDef = DefDatabase<TraitDef>.GetNamedSilentFail(defName);
            return traitDef != null && pawn.story.traits.HasTrait(traitDef);
        }

        private static bool HasPinkFog(Map map)
        {
            if (map == null || map.gameConditionManager == null)
            {
                return false;
            }

            System.Collections.Generic.List<GameCondition> conditions = map.gameConditionManager.ActiveConditions;
            for (int i = 0; i < conditions.Count; i++)
            {
                GameCondition condition = conditions[i];
                if (condition != null
                    && condition.def != null
                    && condition.def.defName == PinkFogConditionDefName)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
