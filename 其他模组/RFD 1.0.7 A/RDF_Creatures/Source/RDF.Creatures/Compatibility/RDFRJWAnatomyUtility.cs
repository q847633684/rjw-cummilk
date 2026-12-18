using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Verse;

namespace RDF.Creatures
{
    /// <summary>
    /// Optional RJW anatomy bridge for RDF creatures.
    /// This class deliberately has no compile-time reference to RJW so RDF Creatures
    /// remains loadable when RimJobWorld is not installed.
    /// </summary>
    public static class RDFRJWAnatomyUtility
    {
        public const string RJWPackageId = "rim.job.world";

        private const string SexPartTypeName = "rjw.HediffDef_SexPart";
        private const string DogPenisDefName = "DogPenis";
        private const string DogVaginaDefName = "DogVagina";
        private const string AnusDefName = "Anus";
        private const string UdderBreastsDefName = "UdderBreasts";
        private const string BreastsDefName = "Breasts";

        private const string HorsePenisDefName = "HorsePenis";
        private const string HorseVaginaDefName = "HorseVagina";
        private const string DragonPenisDefName = "DragonPenis";
        private const string DragonVaginaDefName = "DragonVagina";
        private const string CatPenisDefName = "CatPenis";
        private const string CatVaginaDefName = "CatVagina";
        private const string SlimeTentaclesDefName = "SlimeTentacles";
        private const string SlimeVaginaDefName = "SlimeVagina";
        private const string SlimeAnusDefName = "SlimeAnus";
        private const string NeedlePenisDefName = "NeedlePenis";
        private const string NarrowVaginaDefName = "NarrowVagina";

        // The Rubber Bitch design calls for very small external anatomy.
        // RJW sex-part severity is its size value, so keep the initial value deliberately low.
        private const float RubberBitchMicroSeverity = 0.08f;
        private const float RubberBitchSmallUdderSeverity = 0.18f;

        // Living Display Doll fallback anatomy should mimic the approved RDF Genes setup:
        // massive male, micro female, micro anus, and very large/massive breasts.
        private const float LivingDisplayDollMassivePenisSeverity = 1.25f;
        private const float LivingDisplayDollMicroVaginaSeverity = 0.08f;
        private const float LivingDisplayDollMicroAnusSeverity = 0.08f;
        private const float LivingDisplayDollMassiveBreastsSeverity = 1.25f;

        public static string EnsureRubberBitchAnatomy(Pawn pawn)
        {
            if (pawn == null || pawn.health == null || pawn.RaceProps == null)
                return "RJW anatomy: pawn/health unavailable";

            if (!ModsConfig.IsActive(RJWPackageId))
                return "RJW anatomy: RJW not active";

            if (!IsAdult(pawn))
            {
                // Juveniles do not keep external RJW anatomy.
                // IMPORTANT: Gonads/Ovaries are intentionally NOT touched. The project
                // explicitly keeps ovaries as the internal reproductive organ.
                RemoveRJWSexPartsFromMount(pawn, "Chest");
                RemoveRJWSexPartsFromMount(pawn, "Genitals");
                RemoveRJWSexPartsFromMount(pawn, "Anus");
                return "RJW anatomy: juvenile external anatomy excluded; ovaries preserved";
            }

            BodyPartRecord chest = FindMount(pawn, "Chest");
            BodyPartRecord genitals = FindMount(pawn, "Genitals");
            BodyPartRecord anus = FindMount(pawn, "Anus");

            if (genitals == null && anus == null)
                return "RJW anatomy: Genitals + Anus mounts missing";
            if (genitals == null)
                return "RJW anatomy: Genitals mount missing";
            if (anus == null)
                return "RJW anatomy: Anus mount missing";

            HediffDef dogVagina = DefDatabase<HediffDef>.GetNamedSilentFail(DogVaginaDefName);
            HediffDef anusDef = DefDatabase<HediffDef>.GetNamedSilentFail(AnusDefName);
            HediffDef udderBreasts = DefDatabase<HediffDef>.GetNamedSilentFail(UdderBreastsDefName);

            if (dogVagina == null && anusDef == null)
                return "RJW anatomy: DogVagina + Anus defs missing";
            if (dogVagina == null)
                return "RJW anatomy: DogVagina def missing";
            if (anusDef == null)
                return "RJW anatomy: Anus def missing";

            EnsureSingleSexPart(pawn, genitals, dogVagina, RubberBitchMicroSeverity);
            EnsureSingleSexPart(pawn, anus, anusDef, RubberBitchMicroSeverity);

            // Replace the random humanoid GenericBreasts assignment with RJW's udder
            // anatomy when available. Ovaries live on Gonads and are never modified here.
            if (chest != null && udderBreasts != null)
                EnsureSingleSexPart(pawn, chest, udderBreasts, RubberBitchSmallUdderSeverity);

            if (chest == null)
                return "RJW anatomy: DogVagina + Anus (micro); Chest mount missing; ovaries preserved";
            if (udderBreasts == null)
                return "RJW anatomy: DogVagina + Anus (micro); UdderBreasts def missing; ovaries preserved";

            return "RJW anatomy: DogVagina + Anus (micro), UdderBreasts (small), ovaries preserved";
        }


        public static string EnsureSirenIntersexAnatomy(Pawn pawn, string familyKey)
        {
            if (pawn == null || pawn.health == null || pawn.RaceProps == null)
                return "RJW anatomy: pawn/health unavailable";

            if (!ModsConfig.IsActive(RJWPackageId))
                return "RJW anatomy: RJW not active";

            if (!IsAdult(pawn))
            {
                RemoveRJWSexPartsFromMount(pawn, "Genitals");
                RemoveRJWSexPartsFromMount(pawn, "Anus");
                return "RJW anatomy: juvenile Siren external anatomy excluded";
            }

            BodyPartRecord genitals = FindMount(pawn, "Genitals");
            BodyPartRecord anus = FindMount(pawn, "Anus");
            if (genitals == null && anus == null)
                return "RJW anatomy: Genitals + Anus mounts missing";
            if (genitals == null)
                return "RJW anatomy: Genitals mount missing";

            bool dragon = string.Equals(familyKey, "Dragon", StringComparison.OrdinalIgnoreCase);
            string penisName = dragon ? DragonPenisDefName : HorsePenisDefName;
            string vaginaName = dragon ? DragonVaginaDefName : HorseVaginaDefName;

            HediffDef penis = DefDatabase<HediffDef>.GetNamedSilentFail(penisName);
            HediffDef vagina = DefDatabase<HediffDef>.GetNamedSilentFail(vaginaName);
            HediffDef anusDef = DefDatabase<HediffDef>.GetNamedSilentFail(AnusDefName);

            if (penis == null || vagina == null)
                return "RJW anatomy: " + penisName + "/" + vaginaName + " defs missing";

            // Sirens are visually feminine but mechanically intersex. Remove RJW's random
            // genital assignment and keep one matched horse/dragon penis+vagina pair.
            // Sizes are seeded only when a part is first added so RJW/dev edits remain respected.
            EnsureFutaGenitalsPreserveSize(pawn, genitals, penis, vagina, 0.30f, 0.30f);

            if (anus != null && anusDef != null)
                EnsureSingleSexPart(pawn, anus, anusDef, 0.22f);

            string anusStatus = anus == null ? ", Anus mount missing" : (anusDef == null ? ", Anus def missing" : ", Anus");
            return "RJW anatomy: Siren intersex " + (dragon ? "Dragon" : "Horse") + " pair (" + penisName + " + " + vaginaName + ")" + anusStatus;
        }

        /// <summary>
        /// Removes RJW sex-part Hediffs from a species that is explicitly outside RJW scope.
        /// No compile-time RJW reference is required.
        /// </summary>
        public static void RemoveAllRJWSexParts(Pawn pawn)
        {
            if (pawn == null || pawn.health == null || !ModsConfig.IsActive(RJWPackageId))
                return;

            RemoveRJWSexPartsFromMount(pawn, "Chest");
            RemoveRJWSexPartsFromMount(pawn, "Genitals");
            RemoveRJWSexPartsFromMount(pawn, "Anus");
            RemoveRJWSexPartsFromMount(pawn, "Gonads");
        }

        public static string EnsureJellyrayIntersexAnatomy(Pawn pawn)
        {
            if (pawn == null || pawn.health == null || pawn.RaceProps == null)
                return "RJW anatomy: pawn/health unavailable";

            if (!ModsConfig.IsActive(RJWPackageId))
                return "RJW anatomy: RJW not active";

            if (!IsAdult(pawn))
            {
                RemoveRJWSexPartsFromMount(pawn, "Genitals");
                RemoveRJWSexPartsFromMount(pawn, "Anus");
                return "RJW anatomy: juvenile Jellyray external anatomy excluded";
            }

            BodyPartRecord genitals = FindMount(pawn, "Genitals");
            BodyPartRecord anus = FindMount(pawn, "Anus");
            if (genitals == null && anus == null)
                return "RJW anatomy: Genitals + Anus mounts missing";
            if (genitals == null)
                return "RJW anatomy: Genitals mount missing";

            HediffDef tentacles = DefDatabase<HediffDef>.GetNamedSilentFail(SlimeTentaclesDefName);
            HediffDef vagina = DefDatabase<HediffDef>.GetNamedSilentFail(SlimeVaginaDefName);
            HediffDef anusDef = DefDatabase<HediffDef>.GetNamedSilentFail(SlimeAnusDefName) ??
                                DefDatabase<HediffDef>.GetNamedSilentFail(AnusDefName);

            if (tentacles == null || vagina == null)
                return "RJW anatomy: SlimeTentacles/SlimeVagina defs missing";

            EnsureFutaGenitalsPreserveSize(pawn, genitals, tentacles, vagina, 0.24f, 0.24f);

            if (anus != null && anusDef != null)
                EnsureSingleSexPart(pawn, anus, anusDef, 0.20f);

            string anusStatus = anus == null ? ", Anus mount missing" : (anusDef == null ? ", Anus def missing" : ", Anus");
            return "RJW anatomy: Jellyray intersex pair (SlimeTentacles + SlimeVagina)" + anusStatus;
        }

        public static string EnsureDollmareAnatomy(Pawn pawn)
        {
            return EnsureSpeciesGenitalsAndAnus(pawn, HorsePenisDefName, HorseVaginaDefName, "horse");
        }

        public static string EnsurePillowKittenAnatomy(Pawn pawn)
        {
            return EnsureSpeciesGenitalsAndAnus(pawn, CatPenisDefName, CatVaginaDefName, "feline");
        }

        public static string EnsurePlugtailAnatomy(Pawn pawn)
        {
            return EnsureSpeciesGenitalsAndAnus(pawn, CatPenisDefName, CatVaginaDefName, "feline");
        }

        public static string EnsureInflatailAnatomy(Pawn pawn)
        {
            return EnsureSpeciesGenitalsAndAnus(pawn, DogPenisDefName, DogVaginaDefName, "canine");
        }

        public static string EnsureUdderbeastIntersexAnatomy(Pawn pawn)
        {
            if (pawn == null || pawn.health == null || pawn.RaceProps == null)
                return "RJW anatomy: pawn/health unavailable";
            if (!ModsConfig.IsActive(RJWPackageId))
                return "RJW anatomy: RJW not active";

            if (!IsAdult(pawn))
            {
                RemoveRJWSexPartsFromMount(pawn, "Chest");
                RemoveRJWSexPartsFromMount(pawn, "Genitals");
                RemoveRJWSexPartsFromMount(pawn, "Anus");
                return "RJW anatomy: juvenile Udderbeast external anatomy excluded";
            }

            BodyPartRecord chest = FindMount(pawn, "Chest");
            BodyPartRecord genitals = FindMount(pawn, "Genitals");
            BodyPartRecord anus = FindMount(pawn, "Anus");
            if (genitals == null)
                return "RJW anatomy: Udderbeast Genitals mount missing";

            HediffDef penis = DefDatabase<HediffDef>.GetNamedSilentFail(NeedlePenisDefName);
            HediffDef vagina = DefDatabase<HediffDef>.GetNamedSilentFail(NarrowVaginaDefName);
            HediffDef anusDef = DefDatabase<HediffDef>.GetNamedSilentFail(AnusDefName);
            HediffDef udders = DefDatabase<HediffDef>.GetNamedSilentFail(UdderBreastsDefName);

            if (penis == null || vagina == null)
                return "RJW anatomy: Udderbeast NeedlePenis/NarrowVagina defs missing";

            // Bovine animals in RJW use the Needle/Narrow family. Udderbeasts are deliberately
            // female-presenting but mechanically intersex, so keep both. Size is seeded only
            // when missing and otherwise left to RJW/dev tools.
            EnsureFutaGenitalsPreserveSize(pawn, genitals, penis, vagina, 0.28f, 0.28f);
            if (anus != null && anusDef != null)
                EnsureSingleSexPart(pawn, anus, anusDef, 0.22f);
            if (chest != null && udders != null)
                EnsureSingleSexPart(pawn, chest, udders, 0.65f);

            return "RJW anatomy: Udderbeast intersex bovine pair + Anus + UdderBreasts";
        }


        public static string EnsureDollQueenFutaAnatomy(Pawn pawn)
        {
            return EnsureLivingDisplayDollFutaAnatomy(pawn);
        }


        public static string EnsureLivingDisplayDollFutaAnatomy(Pawn pawn)
        {
            if (pawn == null || pawn.health == null || pawn.RaceProps == null)
                return "RDF anatomy: pawn/health unavailable";

            if (!ModsConfig.IsActive(RJWPackageId))
                return "RDF anatomy: RDF genes applied if available; RJW not active";

            BodyPartRecord chest = FindMount(pawn, "Chest");
            BodyPartRecord genitals = FindMount(pawn, "Genitals");
            BodyPartRecord anus = FindMount(pawn, "Anus");
            if (genitals == null)
                return "RDF anatomy: Genitals mount missing";

            HediffDef penis = DefDatabase<HediffDef>.GetNamedSilentFail("Penis");
            HediffDef vagina = DefDatabase<HediffDef>.GetNamedSilentFail("Vagina");
            HediffDef anusDef = DefDatabase<HediffDef>.GetNamedSilentFail("Anus");
            HediffDef breasts = DefDatabase<HediffDef>.GetNamedSilentFail(BreastsDefName);

            EnsureFutaGenitalsForced(pawn, genitals, penis, vagina,
                LivingDisplayDollMassivePenisSeverity, LivingDisplayDollMicroVaginaSeverity);
            if (anus != null && anusDef != null)
                EnsureSingleSexPartForced(pawn, anus, anusDef, LivingDisplayDollMicroAnusSeverity);
            if (chest != null && breasts != null)
                EnsureSingleSexPartForced(pawn, chest, breasts, LivingDisplayDollMassiveBreastsSeverity);

            string chestStatus = chest == null ? "Chest mount missing" : (breasts == null ? "Breasts def missing" : "Breasts massive");
            string anusStatus = anus == null ? "Anus mount missing" : (anusDef == null ? "Anus def missing" : "Anus micro");
            string genitalStatus = penis == null || vagina == null ? "Penis/Vagina def missing" : "Penis massive, Vagina micro";
            return "RDF anatomy: " + genitalStatus + ", " + anusStatus + ", " + chestStatus;
        }

        private static string EnsureSpeciesGenitalsAndAnus(Pawn pawn, string maleDefName, string femaleDefName, string label)
        {
            if (pawn == null || pawn.health == null || pawn.RaceProps == null)
                return "RJW anatomy: pawn/health unavailable";

            if (!ModsConfig.IsActive(RJWPackageId))
                return "RJW anatomy: RJW not active";

            if (!IsAdult(pawn))
            {
                RemoveRJWSexPartsFromMount(pawn, "Genitals");
                RemoveRJWSexPartsFromMount(pawn, "Anus");
                return "RJW anatomy: juvenile genital anatomy excluded";
            }

            BodyPartRecord genitals = FindMount(pawn, "Genitals");
            BodyPartRecord anus = FindMount(pawn, "Anus");
            if (genitals == null)
                return "RJW anatomy: Genitals mount missing";

            string targetName = pawn.gender == Gender.Male ? maleDefName : femaleDefName;
            HediffDef target = DefDatabase<HediffDef>.GetNamedSilentFail(targetName);
            HediffDef anusDef = DefDatabase<HediffDef>.GetNamedSilentFail(AnusDefName);

            if (target == null)
                return "RJW anatomy: " + targetName + " def missing";

            // Keep species-correct genital + anus anatomy on the same canonical mounts for
            // every standard RDF mammal. Existing sizes are preserved after first assignment.
            EnsureSingleSexPart(pawn, genitals, target, 0.22f);
            if (anus != null && anusDef != null)
                EnsureSingleSexPart(pawn, anus, anusDef, 0.20f);

            string anusStatus = anus == null ? ", Anus mount missing" : (anusDef == null ? ", Anus def missing" : ", Anus");
            return "RJW anatomy: " + label + " " + targetName + anusStatus;
        }

        private static bool IsAdult(Pawn pawn)
        {
            if (pawn?.ageTracker == null)
                return true;

            // Keep anatomy eligibility identical to the confirmed shared mating/RJW
            // eligibility rules. RDF synthetic creatures may be biologically age 0 while
            // already occupying their reproductive adult life stage.
            if (pawn.ageTracker.CurLifeStage != null)
                return pawn.ageTracker.CurLifeStage.reproductive;

            return pawn.ageTracker.Adult;
        }

        private static BodyPartRecord FindMount(Pawn pawn, string defName)
        {
            if (pawn.RaceProps.body == null || pawn.RaceProps.body.AllParts == null)
                return null;

            return pawn.RaceProps.body.AllParts
                .FirstOrDefault(p => p != null && p.def != null && p.def.defName == defName);
        }

        private static bool IsRJWSexPartDef(HediffDef def)
        {
            if (def == null)
                return false;

            // Do not use AccessTools.TypeByName here: avoiding Harmony/RJW reflection calls
            // keeps this bridge harmless if RJW is missing. Walking the loaded def type chain
            // is sufficient to recognize HediffDef_SexPart and subclasses.
            Type type = def.GetType();
            while (type != null)
            {
                if (type.FullName == SexPartTypeName)
                    return true;
                type = type.BaseType;
            }
            return false;
        }

        private static void RemoveRJWSexPartsFromMount(Pawn pawn, string mountDefName)
        {
            BodyPartRecord part = FindMount(pawn, mountDefName);
            if (part == null)
                return;

            List<Hediff> remove = pawn.health.hediffSet.hediffs
                .Where(h => h != null && h.Part == part && IsRJWSexPartDef(h.def))
                .ToList();

            foreach (Hediff hediff in remove)
                pawn.health.RemoveHediff(hediff);
        }


        private static void EnsureFutaGenitalsForced(Pawn pawn, BodyPartRecord part,
            HediffDef penisDef, HediffDef vaginaDef, float penisSeverity, float vaginaSeverity)
        {
            if (pawn == null || pawn.health == null || part == null)
                return;

            List<Hediff> existing = pawn.health.hediffSet.hediffs
                .Where(h => h != null && h.Part == part && IsRJWSexPartDef(h.def))
                .ToList();

            bool keptPenis = false;
            bool keptVagina = false;
            foreach (Hediff hediff in existing)
            {
                if (hediff.def == penisDef && !keptPenis)
                {
                    keptPenis = true;
                    continue;
                }
                if (hediff.def == vaginaDef && !keptVagina)
                {
                    keptVagina = true;
                    continue;
                }

                // Remove random/conflicting anatomy and duplicate copies of either
                // intended part. The finished pawn should have exactly one of each.
                pawn.health.RemoveHediff(hediff);
            }

            if (penisDef != null)
                EnsureSexPartPresent(pawn, part, penisDef, penisSeverity);
            if (vaginaDef != null)
                EnsureSexPartPresent(pawn, part, vaginaDef, vaginaSeverity);
        }

        private static void EnsureFutaGenitalsPreserveSize(Pawn pawn, BodyPartRecord part,
            HediffDef penisDef, HediffDef vaginaDef, float penisSeverity, float vaginaSeverity)
        {
            if (pawn == null || pawn.health == null || part == null)
                return;

            List<Hediff> existing = pawn.health.hediffSet.hediffs
                .Where(h => h != null && h.Part == part && IsRJWSexPartDef(h.def))
                .ToList();

            bool keptPenis = false;
            bool keptVagina = false;
            foreach (Hediff hediff in existing)
            {
                if (hediff.def == penisDef && !keptPenis)
                {
                    keptPenis = true;
                    continue;
                }
                if (hediff.def == vaginaDef && !keptVagina)
                {
                    keptVagina = true;
                    continue;
                }

                // Remove random/conflicting anatomy and duplicate copies of either
                // intended part. The finished pawn should have exactly one of each.
                pawn.health.RemoveHediff(hediff);
            }

            EnsureSexPartPresentInitial(pawn, part, penisDef, penisSeverity);
            EnsureSexPartPresentInitial(pawn, part, vaginaDef, vaginaSeverity);
        }

        private static void EnsureSexPartPresentInitial(Pawn pawn, BodyPartRecord part, HediffDef targetDef, float targetSeverity)
        {
            if (pawn == null || pawn.health == null || part == null || targetDef == null)
                return;

            Hediff target = pawn.health.hediffSet.hediffs
                .FirstOrDefault(h => h != null && h.Part == part && h.def == targetDef);

            if (target != null)
                return;

            pawn.health.AddHediff(targetDef, part);
            target = pawn.health.hediffSet.hediffs
                .LastOrDefault(h => h != null && h.Part == part && h.def == targetDef);

            if (target != null && targetSeverity > 0f)
                SetRJWPartSeverity(target, targetSeverity);
        }

        private static void EnsureSexPartPresent(Pawn pawn, BodyPartRecord part, HediffDef targetDef, float targetSeverity)
        {
            if (pawn == null || pawn.health == null || part == null || targetDef == null)
                return;

            Hediff target = pawn.health.hediffSet.hediffs
                .FirstOrDefault(h => h != null && h.Part == part && h.def == targetDef);

            if (target == null)
            {
                pawn.health.AddHediff(targetDef, part);
                target = pawn.health.hediffSet.hediffs
                    .LastOrDefault(h => h != null && h.Part == part && h.def == targetDef);
            }

            if (target != null && targetSeverity > 0f)
                SetRJWPartSeverity(target, targetSeverity);
        }

        private static void EnsureSingleSexPart(Pawn pawn, BodyPartRecord part, HediffDef targetDef, float targetSeverity)
        {
            if (pawn == null || pawn.health == null || part == null || targetDef == null)
                return;

            List<Hediff> existing = pawn.health.hediffSet.hediffs
                .Where(h => h != null && h.Part == part && IsRJWSexPartDef(h.def))
                .ToList();

            Hediff target = existing.FirstOrDefault(h => h.def == targetDef);

            // Remove conflicting/random anatomy generated for this same mount point.
            foreach (Hediff hediff in existing)
            {
                if (hediff != target)
                    pawn.health.RemoveHediff(hediff);
            }

            if (target == null)
            {
                pawn.health.AddHediff(targetDef, part);
                target = pawn.health.hediffSet.hediffs
                    .LastOrDefault(h => h != null && h.Part == part && h.def == targetDef);

                // Only set the project-defined micro size on first assignment. Once present,
                // RJW/dev tools are allowed to alter it without this compatibility check
                // constantly resetting the user's chosen size.
                if (target != null && targetSeverity > 0f)
                    SetRJWPartSeverity(target, targetSeverity);
            }
        }


        private static void EnsureSingleSexPartForced(Pawn pawn, BodyPartRecord part, HediffDef targetDef, float targetSeverity)
        {
            if (pawn == null || pawn.health == null || part == null || targetDef == null)
                return;

            List<Hediff> existing = pawn.health.hediffSet.hediffs
                .Where(h => h != null && h.Part == part && IsRJWSexPartDef(h.def))
                .ToList();

            Hediff target = existing.FirstOrDefault(h => h.def == targetDef);

            foreach (Hediff hediff in existing)
            {
                if (hediff != target)
                    pawn.health.RemoveHediff(hediff);
            }

            if (target == null)
            {
                pawn.health.AddHediff(targetDef, part);
                target = pawn.health.hediffSet.hediffs
                    .LastOrDefault(h => h != null && h.Part == part && h.def == targetDef);
            }

            if (target != null && targetSeverity > 0f)
                SetRJWPartSeverity(target, targetSeverity);
        }

        /// <summary>
        /// Assign an RJW sex-part severity through RJW's own HediffComp_SexPart when it is
        /// present. In RJW 6.0.3, writing Hediff.Severity directly while the game is running
        /// does not necessarily update the comp's baseSize, so a later RJW sync can overwrite
        /// the intended RDF size. Reflection keeps this bridge optional and avoids a hard RJW
        /// assembly dependency.
        /// </summary>
        private static void SetRJWPartSeverity(Hediff target, float targetSeverity)
        {
            if (target == null || targetSeverity <= 0f)
                return;

            try
            {
                FieldInfo compsField = null;
                Type current = target.GetType();
                while (current != null && compsField == null)
                {
                    compsField = current.GetField("comps", BindingFlags.Instance | BindingFlags.Public |
                        BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                    current = current.BaseType;
                }

                System.Collections.IEnumerable comps = compsField?.GetValue(target) as System.Collections.IEnumerable;
                if (comps != null)
                {
                    foreach (object comp in comps)
                    {
                        Type compType = comp?.GetType();
                        if (compType == null || compType.FullName != "rjw.HediffComp_SexPart")
                            continue;

                        MethodInfo setSeverity = compType.GetMethod("SetSeverity",
                            BindingFlags.Instance | BindingFlags.Public, null,
                            new[] { typeof(float), typeof(bool) }, null);
                        if (setSeverity != null)
                        {
                            setSeverity.Invoke(comp, new object[] { targetSeverity, true });
                            return;
                        }

                        MethodInfo updateSeverity = compType.GetMethod("UpdateSeverity",
                            BindingFlags.Instance | BindingFlags.Public, null,
                            new[] { typeof(float) }, null);
                        if (updateSeverity != null)
                        {
                            updateSeverity.Invoke(comp, new object[] { targetSeverity });
                            return;
                        }
                    }
                }
            }
            catch
            {
                // Optional compatibility must never make pawn generation fail. Fall through
                // to Verse's ordinary severity setter if RJW changes its internal comp shape.
            }

            target.Severity = targetSeverity;
        }
    }
}
