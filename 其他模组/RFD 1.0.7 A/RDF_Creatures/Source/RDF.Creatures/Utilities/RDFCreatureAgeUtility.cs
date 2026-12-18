using System.Collections.Generic;
using Verse;

namespace RDF.Creatures
{
    public static class RDFCreatureAgeUtility
    {
        // Vanilla Core 1.6 conditions supplied by OrganicStandard's random-age/birthday givers.
        private static readonly HashSet<string> VanillaAgeDegenerationDefs = new HashSet<string>
        {
            "HeartAttack",
            "Carcinoma",
            "BadBack",
            "Frail",
            "Cataract",
            "HearingLoss",
            "Dementia",
            "Alzheimers",
            "Asthma",
            "HeartArteryBlockage"
        };

        public static bool IsRDFAgeless(Pawn pawn)
        {
            return pawn?.def?.GetModExtension<RDFAgelessExtension>()?.ageless == true;
        }

        /// <summary>
        /// Removes vanilla age/birthday degeneration that may already exist on an RDF creature
        /// from an older save. New instances are prevented at the race HediffGiverSet level.
        /// </summary>
        public static void RemoveVanillaAgeDegeneration(Pawn pawn)
        {
            if (!IsRDFAgeless(pawn) || pawn.health?.hediffSet?.hediffs == null)
                return;

            List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
            for (int i = hediffs.Count - 1; i >= 0; i--)
            {
                Hediff hediff = hediffs[i];
                if (hediff?.def != null && VanillaAgeDegenerationDefs.Contains(hediff.def.defName))
                    pawn.health.RemoveHediff(hediff);
            }
        }
    }

    public class RDFAgelessExtension : DefModExtension
    {
        public bool ageless = true;
    }
}
