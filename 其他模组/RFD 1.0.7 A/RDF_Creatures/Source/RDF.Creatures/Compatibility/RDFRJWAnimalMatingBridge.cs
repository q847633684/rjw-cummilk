using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace RDF.Creatures
{
    /// <summary>
    /// Shared optional compatibility for RDF animal reproduction.
    ///
    /// Partner selection stays in RimWorld/RJW. This bridge only makes sure that once one
    /// of the supported RDF reproductive animals has selected a mate, the actual job is
    /// RJW_Mate rather than vanilla Mate. That applies equally to wild and tamed RDF
    /// animals and avoids duplicating RJW's job/animation/after-sex pipeline.
    /// </summary>
    public static class RDFRJWAnimalMatingUtility
    {
        private static readonly HashSet<string> SharedMatingRaces = new HashSet<string>
        {
            "RDF_RubberBitch",
            "RDF_Dollmare_NonSentient",
            "RDF_PillowKitten",
            "RDF_Plugtail",
            "RDF_Udderbeast",
            "RDF_Inflatail",
            "RDF_Siren",
            "RDF_Jellyray"
        };

        public static bool UsesSharedRJWMating(Pawn pawn)
        {
            if (pawn?.def == null || pawn.RaceProps == null || pawn.ageTracker == null)
                return false;

            if (!SharedMatingRaces.Contains(pawn.def.defName))
                return false;

            return pawn.ageTracker.CurLifeStage != null && pawn.ageTracker.CurLifeStage.reproductive;
        }
    }

    /// <summary>
    /// RJW itself patches JobGiver_Mate and already performs the futa partner search and
    /// normal animal eligibility checks. Running after RJW lets RDF convert any remaining
    /// vanilla Mate result to RJW_Mate, including wild RDF animals even when RJW's own
    /// tame/wild override choice would otherwise leave the vanilla job in place.
    /// </summary>
    [HarmonyPatch(typeof(JobGiver_Mate), "TryGiveJob")]
    [HarmonyAfter("rjw")]
    public static class Patch_JobGiver_Mate_RDFSharedRJWJob
    {
        public static void Postfix(Pawn pawn, ref Job __result)
        {
            if (!ModsConfig.IsActive(RDFRJWAnatomyUtility.RJWPackageId))
                return;
            if (!RDFRJWAnimalMatingUtility.UsesSharedRJWMating(pawn))
                return;
            if (__result == null || __result.def != JobDefOf.Mate)
                return;

            Pawn partner = __result.targetA.Thing as Pawn;
            if (partner == null || partner.Dead || partner.Downed)
                return;

            JobDef rjwMate = DefDatabase<JobDef>.GetNamedSilentFail("RJW_Mate");
            if (rjwMate == null)
                return;

            Job replacement = JobMaker.MakeJob(rjwMate, partner);
            replacement.playerForced = __result.playerForced;
            __result = replacement;
        }
    }

    /// <summary>
    /// Siren and Jellyray are mechanically intersex/female-presenting egg layers. Vanilla
    /// fertile-mate logic assumes ordinary male/female animals, so these two need the
    /// eligibility result relaxed. RJW still owns the mating job and calls CompEggLayer
    /// fertilization after successful same-species mating.
    /// </summary>
    [HarmonyPatch(typeof(PawnUtility), nameof(PawnUtility.FertileMateTarget))]
    public static class Patch_PawnUtility_FertileMateTarget_RDFIntersexEggLayers
    {
        public static void Postfix(Pawn male, Pawn female, ref bool __result)
        {
            if (!ModsConfig.IsActive(RDFRJWAnatomyUtility.RJWPackageId))
                return;

            if (TryAllowSirenPair(male, female) || TryAllowJellyrayPair(male, female))
                __result = true;
        }

        private static bool TryAllowSirenPair(Pawn a, Pawn b)
        {
            if (!IsAdultSameSpeciesPair(a, b, "RDF_Siren"))
                return false;
            if (!HasUnfertilizedEggLayer(a) && !HasUnfertilizedEggLayer(b))
                return false;
            return HasSirenIntersexAnatomy(a) && HasSirenIntersexAnatomy(b);
        }

        private static bool TryAllowJellyrayPair(Pawn a, Pawn b)
        {
            if (!IsAdultSameSpeciesPair(a, b, "RDF_Jellyray"))
                return false;
            if (!HasUnfertilizedEggLayer(a) && !HasUnfertilizedEggLayer(b))
                return false;
            return HasJellyrayIntersexAnatomy(a) && HasJellyrayIntersexAnatomy(b);
        }

        private static bool IsAdultSameSpeciesPair(Pawn a, Pawn b, string defName)
        {
            return a != null && b != null &&
                   a.def != null && b.def != null &&
                   a.def.defName == defName && b.def.defName == defName &&
                   a.def == b.def && a.kindDef == b.kindDef &&
                   !a.Dead && !b.Dead && !a.Downed && !b.Downed &&
                   a.ageTracker?.CurLifeStage != null && a.ageTracker.CurLifeStage.reproductive &&
                   b.ageTracker?.CurLifeStage != null && b.ageTracker.CurLifeStage.reproductive;
        }

        private static bool HasUnfertilizedEggLayer(Pawn pawn)
        {
            CompEggLayer eggLayer = pawn?.TryGetComp<CompEggLayer>();
            return eggLayer != null && !eggLayer.FullyFertilized;
        }

        private static bool HasSirenIntersexAnatomy(Pawn pawn)
        {
            bool hasPenis = false;
            bool hasVagina = false;
            foreach (Hediff hediff in pawn?.health?.hediffSet?.hediffs ?? new List<Hediff>())
            {
                string defName = hediff?.def?.defName;
                if (defName == "HorsePenis" || defName == "DragonPenis") hasPenis = true;
                if (defName == "HorseVagina" || defName == "DragonVagina") hasVagina = true;
                if (hasPenis && hasVagina) return true;
            }
            return false;
        }

        private static bool HasJellyrayIntersexAnatomy(Pawn pawn)
        {
            bool hasTentacles = false;
            bool hasVagina = false;
            foreach (Hediff hediff in pawn?.health?.hediffSet?.hediffs ?? new List<Hediff>())
            {
                string defName = hediff?.def?.defName;
                if (defName == "SlimeTentacles") hasTentacles = true;
                if (defName == "SlimeVagina") hasVagina = true;
                if (hasTentacles && hasVagina) return true;
            }
            return false;
        }
    }
}
