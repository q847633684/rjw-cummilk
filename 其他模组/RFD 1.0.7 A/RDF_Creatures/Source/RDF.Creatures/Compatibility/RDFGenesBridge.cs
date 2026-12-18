using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using RimWorld;
using Verse;

namespace RDF.Creatures
{
    /// <summary>
    /// Bridge to the integrated RDF Genes content (and the legacy standalone package when present).
    ///
    /// IMPORTANT PROJECT RULE:
    /// - Non-sapient RDF_RubberBitch animals never use RDF Biotech genes for appearance.
    /// - Their creature sprite/variant system is independent and remains visually fixed.
    /// - The gene package is activated only on a HUMANLIKE Sapient Rubber Bitch offspring.
    /// </summary>
    public static class RDFGenesBridge
    {
        public const string RDFGenesPackageId = "rdf.rubberdollfactory.modular.genes";
        public const string RDFGenesLegacyPackageId = "RDF.RubberDollFactory.Genes";
        public const string SentientRubberBitchXenotype = "RDF_SentientRubberBitch";
        public const string RubberBitchBodyGene = "RDF_Gene_Body_RubberBitch";
        public const string SentientDollmareXenotype = "RDF_Dollmare";
        public const string DollmareBodyGene = "RDF_Gene_Body_CentauressSentient";

        // Mirrors the finished RDF Genes v1.0 Sentient Rubber Bitch package.
        // Missing optional defs are skipped safely.
        private static readonly string[] SentientRubberBitchFallbackGenes =
        {
            "RDF_Gene_Internal_SentientRubberdollVariantController",
            "RDF_Gene_Body_RubberBitch",
            "RDF_Gene_LatexMetabolism",
            "RDF_Gene_RubberFlesh",
            "RDF_Gene_SelfSealingLatex",
            "RDF_Gene_SelfRepairingLatex",
            "RDF_Gene_RegenerativeDoll",
            "RDF_Gene_LatexCoatingRegeneration",
            "RDF_Gene_AgelessDoll",
            "RDF_Gene_SyntheticImmuneSystem",
            "RDF_Gene_ToxproofDoll",
            "RDF_Gene_ElasticLatexTissue",
            "RDF_Gene_VacuumProofDoll",
            "RDF_Gene_SoftSurface",
            "RDF_Gene_RepairHunger",
            "RDF_Gene_VariableRDFInheritance",
            "RDF_Gene_SyntheticGestation",
            "RDF_Gene_EnhancedRubberMilk",
            "RDF_Gene_EnhancedLatexSecretion",
            "RDF_Gene_SleeplessDoll",
            "RDF_Gene_FutaAnatomy",
            "RDF_Gene_RubberGenitalia",
            "rjw_genes_canine_genitalia",
            "rjw_genes_big_male_genitalia",
            "rjw_genes_tight_female_genitalia",
            "rjw_genes_big_breasts",
            "rjw_genes_tight_anus",
            "rjw_genes_bisexual",
            "rjw_genes_unbreakable",
            "rjw_genes_youth_fountain",
            "rjw_genes_inflatable",
            "KindInstinct",
            "ViolenceDisabled"
        };

        public static bool GenesModActive =>
            ModsConfig.IsActive(RDFGenesPackageId) ||
            ModsConfig.IsActive(RDFGenesLegacyPackageId) ||
            DefDatabase<GeneDef>.GetNamedSilentFail(RubberBitchBodyGene) != null;

        public static bool HasActiveGene(Pawn pawn, string defName)
        {
            if (pawn?.genes == null || string.IsNullOrEmpty(defName)) return false;
            return pawn.genes.GenesListForReading.Any(g => g?.def?.defName == defName && g.Active);
        }

        public static bool IsWildRubberBitch(Pawn pawn)
        {
            return pawn?.def?.defName == "RDF_RubberBitch";
        }

        /// <summary>
        /// Wild Rubber Bitches have no active RDF appearance genes by design.
        /// This method intentionally does nothing for them.
        /// </summary>
        public static string WildRubberBitchGeneStatus(Pawn pawn)
        {
            if (!IsWildRubberBitch(pawn)) return "RDF genes: not a wild Rubber Bitch";
            return GenesModActive
                ? "RDF genes: latent on animal; activate only on sapient humanlike offspring"
                : "RDF genes: latent template unavailable (RDF Genes not active)";
        }

        /// <summary>
        /// Activates the finished Sentient Rubber Bitch gene package on a HUMANLIKE offspring.
        /// It is never called for the normal animal form.
        /// </summary>
        public static string ApplySentientRubberBitchGenes(Pawn pawn)
        {
            if (pawn == null) return "RDF Genes: pawn missing";
            if (pawn.RaceProps?.Humanlike != true) return "RDF Genes: skipped (offspring is not humanlike)";
            if (!GenesModActive) return "RDF Genes: mod not active";
            if (pawn.genes == null) return "RDF Genes: gene tracker unavailable";

            XenotypeDef xenotype = DefDatabase<XenotypeDef>.GetNamedSilentFail(SentientRubberBitchXenotype);
            bool xenotypeApplied = false;

            if (xenotype != null)
                xenotypeApplied = TrySetXenotypeReflective(pawn, xenotype);

            // Defensive fallback: if a support folder/mod configuration did not load the
            // XenotypeDef itself, install every available gene from the final package.
            int added = 0;
            foreach (string defName in SentientRubberBitchFallbackGenes)
            {
                GeneDef def = DefDatabase<GeneDef>.GetNamedSilentFail(defName);
                if (def == null) continue;
                if (pawn.genes.GenesListForReading.Any(g => g?.def == def)) continue;
                pawn.genes.AddGene(def, true);
                added++;
            }

            if (!HasActiveGene(pawn, RubberBitchBodyGene))
                return "RDF Genes: package applied, but Rubber Bitch body gene is not active";

            return xenotypeApplied
                ? "RDF Genes: Sentient Rubber Bitch xenotype active"
                : $"RDF Genes: fallback package active ({added} genes added)";
        }

        public static string ApplySentientDollmareGenes(Pawn pawn, string skinGeneDefName, string hairGeneDefName)
        {
            if (pawn == null) return "RDF Genes: pawn missing";
            if (pawn.RaceProps?.Humanlike != true) return "RDF Genes: skipped (offspring is not humanlike)";
            if (!GenesModActive) return "RDF Genes: mod not active";
            if (pawn.genes == null) return "RDF Genes: gene tracker unavailable";

            XenotypeDef xenotype = DefDatabase<XenotypeDef>.GetNamedSilentFail(SentientDollmareXenotype);
            if (xenotype != null) TrySetXenotypeReflective(pawn, xenotype);

            // Ensure the fixed Dollmare identity genes even when the optional RJW xenotype file is unavailable.
            string[] fixedGenes = { "RDF_Gene_Internal_SentientRubberdollVariantController", DollmareBodyGene, "RDF_Gene_HorseEars", "RDF_Gene_HorseTail", "RDF_Gene_LatexMetabolism" };
            foreach (string defName in fixedGenes) AddGeneIfAvailable(pawn, defName);

            // Replace only RDF skin/hair phenotype genes so the sentient form inherits the wild parent's hidden phenotype.
            RemoveGenesWithPrefix(pawn, "RDF_Skin_");
            RemoveGenesWithPrefix(pawn, "RDF_Hair_");
            AddGeneIfAvailable(pawn, skinGeneDefName);
            AddGeneIfAvailable(pawn, hairGeneDefName);

            return HasActiveGene(pawn, DollmareBodyGene)
                ? "RDF Dollmare genes active; hidden phenotype inherited"
                : "RDF Genes loaded, but Dollmare body gene is not active";
        }

        private static void AddGeneIfAvailable(Pawn pawn, string defName)
        {
            if (pawn?.genes == null || string.IsNullOrEmpty(defName)) return;
            GeneDef def = DefDatabase<GeneDef>.GetNamedSilentFail(defName);
            if (def == null) return;
            if (pawn.genes.GenesListForReading.Any(g => g?.def == def)) return;
            pawn.genes.AddGene(def, true);
        }

        private static void RemoveGenesWithPrefix(Pawn pawn, string prefix)
        {
            if (pawn?.genes == null) return;
            List<Gene> remove = pawn.genes.GenesListForReading
                .Where(g => g?.def?.defName != null && g.def.defName.StartsWith(prefix, StringComparison.Ordinal))
                .ToList();
            foreach (Gene gene in remove) pawn.genes.RemoveGene(gene);
        }

        public static string ActiveGeneDefNameWithPrefix(Pawn pawn, string prefix)
        {
            if (pawn?.genes == null || string.IsNullOrEmpty(prefix)) return null;
            Gene gene = pawn.genes.GenesListForReading
                .FirstOrDefault(g => g?.def?.defName != null &&
                                     g.Active &&
                                     g.def.defName.StartsWith(prefix, StringComparison.Ordinal));
            return gene?.def?.defName;
        }

        /// <summary>
        /// Big & Small-style carrier inheritance for a normal humanlike child of a
        /// Sentient Dollmare: preserve the normal child, then add only the established
        /// equine carrier features. No Dollmare body/xenotype is installed here.
        /// </summary>
        public static string ApplyHorseEarsAndTail(Pawn pawn)
        {
            if (pawn == null) return "RDF Genes: pawn missing";
            if (pawn.RaceProps?.Humanlike != true) return "RDF Genes: skipped (offspring is not humanlike)";
            if (!GenesModActive) return "RDF Genes: mod not active";
            if (pawn.genes == null) return "RDF Genes: gene tracker unavailable";

            AddGeneIfAvailable(pawn, "RDF_Gene_HorseEars");
            AddGeneIfAvailable(pawn, "RDF_Gene_HorseTail");
            pawn.Drawer?.renderer?.SetAllGraphicsDirty();

            bool ears = HasActiveGene(pawn, "RDF_Gene_HorseEars");
            bool tail = HasActiveGene(pawn, "RDF_Gene_HorseTail");
            return ears && tail
                ? "RDF Genes: Horse Ears + Horse Tail carrier traits active"
                : "RDF Genes: carrier traits requested, but one or both gene defs are unavailable";
        }

        /// <summary>
        /// Removes only RDF-prefixed genes from an explicitly normal RDF-cross result.
        /// Vanilla and other-mod genes generated by RJW / Better Gene Inheritance are
        /// intentionally left untouched. The Dollmare carrier branch adds ears/tail after
        /// this cleanup.
        /// </summary>
        public static void RemoveRDFGenesFromPawn(Pawn pawn)
        {
            if (pawn?.genes == null) return;
            List<Gene> remove = pawn.genes.GenesListForReading
                .Where(g => g?.def?.defName != null &&
                            g.def.defName.StartsWith("RDF_", StringComparison.Ordinal))
                .ToList();
            foreach (Gene gene in remove) pawn.genes.RemoveGene(gene);
            pawn.Drawer?.renderer?.SetAllGraphicsDirty();
        }

        private static bool TrySetXenotypeReflective(Pawn pawn, XenotypeDef xenotype)
        {
            try
            {
                object tracker = pawn.genes;
                Type type = tracker.GetType();

                // RimWorld versions/frameworks have used slightly different helpers.
                MethodInfo oneArg = type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    .FirstOrDefault(m =>
                    {
                        if (m.Name != "SetXenotype" && m.Name != "SetXenotypeDirect") return false;
                        ParameterInfo[] p = m.GetParameters();
                        return p.Length == 1 && p[0].ParameterType == typeof(XenotypeDef);
                    });

                if (oneArg != null)
                {
                    oneArg.Invoke(tracker, new object[] { xenotype });
                    return true;
                }

                MethodInfo twoArg = type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    .FirstOrDefault(m =>
                    {
                        if (m.Name != "SetXenotype" && m.Name != "SetXenotypeDirect") return false;
                        ParameterInfo[] p = m.GetParameters();
                        return p.Length == 2 && p[0].ParameterType == typeof(XenotypeDef) && p[1].ParameterType == typeof(bool);
                    });

                if (twoArg != null)
                {
                    twoArg.Invoke(tracker, new object[] { xenotype, true });
                    return true;
                }
            }
            catch (Exception ex)
            {
                Log.Warning("[RDF Creatures] Could not set Sentient Rubber Bitch xenotype directly: " + ex.Message);
            }

            return false;
        }
    }
}
