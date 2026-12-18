using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace RDF.Creatures
{
    /// <summary>
    /// Optional compatibility with c0ffee's Rimworld Animations framework.
    ///
    /// RDF creatures keep their real RimWorld race category. This bridge only aliases
    /// selected RDF races while the animation framework evaluates PawnTest_Humanlike or
    /// PawnTest_Race. That lets existing animation packs treat the RDF creature like the
    /// closest vanilla animation family without changing RaceProps, AI, anatomy or RJW's
    /// interaction selection.
    /// </summary>
    public static class RDFRJWAnimationFamilyUtility
    {
        public const string AnimationsPackageId = "c0ffee.rimworld.animations";

        private static readonly HashSet<string> HumanlikeAnimationRaces = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "RDF_LivingDisplayDoll",
            "RDF_DollQueen",
            "RDF_Siren"
        };

        private static readonly HashSet<string> CanineAnimationRaces = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "RDF_RubberBitch",
            "RDF_Inflatail"
        };

        private static readonly HashSet<string> EquineAnimationRaces = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "RDF_Dollmare_NonSentient"
        };

        private static readonly HashSet<string> FelineAnimationRaces = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "RDF_PillowKitten",
            "RDF_Plugtail"
        };

        private static readonly HashSet<string> BovineAnimationRaces = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "RDF_Udderbeast"
        };

        // Canines Animations uses these vanilla/mod canine race lists. A broad feral pack
        // also contains Warg/wolves, so broad feral lists are rejected below to keep the
        // Rubber Bitch/Inflatail on the dedicated canine family whenever available.
        private static readonly HashSet<string> CanineMarkers = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Husky",
            "LabradorRetriever",
            "Warg",
            "Wolf_Timber",
            "Wolf_Arctic",
            "Wolf_Great",
            "BogHound",
            "AEXP_Rottweiler",
            "AEXP_GermanShepherd",
            "AEXP_GreatDane"
        };

        private static FieldInfo raceListField;

        public static void SetRaceListField(FieldInfo field)
        {
            raceListField = field;
        }

        public static bool UsesHumanlikeAnimationFamily(Pawn pawn)
        {
            return pawn?.def != null && HumanlikeAnimationRaces.Contains(pawn.def.defName);
        }

        public static bool MatchesAliasedRaceFamily(object pawnTest, Pawn pawn)
        {
            if (pawnTest == null || pawn?.def == null || raceListField == null)
                return false;

            IEnumerable rawRaces;
            try
            {
                rawRaces = raceListField.GetValue(pawnTest) as IEnumerable;
            }
            catch
            {
                return false;
            }

            if (rawRaces == null)
                return false;

            HashSet<string> listed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (object entry in rawRaces)
            {
                if (entry is ThingDef def && !string.IsNullOrEmpty(def.defName))
                    listed.Add(def.defName);
            }

            if (listed.Count == 0)
                return false;

            string rdfRace = pawn.def.defName;

            // Some animation packs use an explicit Human race test instead of the generic
            // Humanlike test. Treat the three requested RDF humanoid-shaped animal races as
            // Human for animation matching only.
            if (HumanlikeAnimationRaces.Contains(rdfRace) && listed.Contains("Human"))
                return true;

            if (CanineAnimationRaces.Contains(rdfRace) && IsDedicatedCanineList(listed))
                return true;

            // Chief Cheese's 1.6 feral pack includes Horse/Cougar/Cow in its animal race
            // whitelist. Matching those markers gives the RDF animals the same animation
            // choices the corresponding vanilla animal receives.
            if (EquineAnimationRaces.Contains(rdfRace) && listed.Contains("Horse"))
                return true;

            if (FelineAnimationRaces.Contains(rdfRace) && listed.Contains("Cougar"))
                return true;

            if (BovineAnimationRaces.Contains(rdfRace) && listed.Contains("Cow"))
                return true;

            return false;
        }

        private static bool IsDedicatedCanineList(HashSet<string> listed)
        {
            bool hasCanine = false;
            foreach (string marker in CanineMarkers)
            {
                if (listed.Contains(marker))
                {
                    hasCanine = true;
                    break;
                }
            }

            if (!hasCanine)
                return false;

            // The generic feral animation list contains these species together with wolves.
            // Reject that broad list so the requested canine RDF races prefer actual canine
            // animation definitions rather than becoming generic feral aliases.
            return !listed.Contains("Horse") && !listed.Contains("Cow") && !listed.Contains("Cougar");
        }
    }

    public static class Patch_RJWAnimations_RDFHumanlikeFamily
    {
        public static void Postfix(Pawn pawn, ref bool __result)
        {
            if (!__result && RDFRJWAnimationFamilyUtility.UsesHumanlikeAnimationFamily(pawn))
                __result = true;
        }
    }

    public static class Patch_RJWAnimations_RDFRaceFamily
    {
        public static void Postfix(object __instance, Pawn pawn, ref bool __result)
        {
            if (!__result && RDFRJWAnimationFamilyUtility.MatchesAliasedRaceFamily(__instance, pawn))
                __result = true;
        }
    }

    /// <summary>
    /// Late installer so RDF never creates a compile-time or hard runtime dependency on
    /// Rimworld Animations. If the animation framework is absent, this class does nothing.
    /// </summary>
    [StaticConstructorOnStartup]
    public static class RDFRJWAnimationFamilyBootstrap
    {
        private const string HarmonyId = "rdf.creatures.rjw.animationfamilies";

        static RDFRJWAnimationFamilyBootstrap()
        {
            if (!ModsConfig.IsActive(RDFRJWAnimationFamilyUtility.AnimationsPackageId))
                return;

            try
            {
                Type humanlikeTestType = AccessTools.TypeByName("Rimworld_Animations.PawnTest_Humanlike");
                Type raceTestType = AccessTools.TypeByName("Rimworld_Animations.PawnTest_Race");
                if (humanlikeTestType == null || raceTestType == null)
                {
                    Log.Warning("[RDF Creatures] RJW animation-family bridge skipped: Rimworld Animations pawn tests not found.");
                    return;
                }

                MethodInfo humanlikeTarget = AccessTools.Method(humanlikeTestType, "PawnTest", new[] { typeof(Pawn) });
                MethodInfo raceTarget = AccessTools.Method(raceTestType, "PawnTest", new[] { typeof(Pawn) });
                MethodInfo humanlikePostfix = AccessTools.Method(typeof(Patch_RJWAnimations_RDFHumanlikeFamily), nameof(Patch_RJWAnimations_RDFHumanlikeFamily.Postfix));
                MethodInfo racePostfix = AccessTools.Method(typeof(Patch_RJWAnimations_RDFRaceFamily), nameof(Patch_RJWAnimations_RDFRaceFamily.Postfix));
                FieldInfo racesField = AccessTools.Field(raceTestType, "races");

                if (humanlikeTarget == null || raceTarget == null || humanlikePostfix == null || racePostfix == null || racesField == null)
                {
                    Log.Warning("[RDF Creatures] RJW animation-family bridge skipped: expected 1.6 animation test members were not found.");
                    return;
                }

                RDFRJWAnimationFamilyUtility.SetRaceListField(racesField);

                Harmony harmony = new Harmony(HarmonyId);
                harmony.Patch(humanlikeTarget, postfix: new HarmonyMethod(humanlikePostfix));
                harmony.Patch(raceTarget, postfix: new HarmonyMethod(racePostfix));

                Log.Message("[RDF Creatures] RJW animation-family bridge installed: Rubber Bitch/Inflatail=canine, Dollmare=horse, Pillow Kitten/Plugtail=feline-feral, Udderbeast=bovine-feral, Display Doll/Queen/Siren=humanlike.");
            }
            catch (Exception ex)
            {
                Log.Error("[RDF Creatures] Failed to install RJW animation-family bridge: " + ex);
            }
        }
    }
}
