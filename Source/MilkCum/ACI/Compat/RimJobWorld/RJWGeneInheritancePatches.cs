using MilkCum.ACI.Core.Mod;
using MilkCum.ACI.Core.Utilities;
using MilkCum.ACI.Systems.Genetics;
using HarmonyLib;
using RimWorld;
using rjw;
using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace MilkCum.ACI.Compat.RimJobWorld
{
    [HarmonyPatch(typeof(Hediff_BasePregnancy), "Initialize")]
    public static class RJWGeneInheritancePatches
    {
        [HarmonyPostfix]
        public static void AddGenes(Pawn mother, Pawn dad, ref Hediff_BasePregnancy __instance)
        {
            if (__instance?.babies == null) return;
            LogUtility.DebugInfo($"Calculating RJW gene inheritance for the children of {mother?.LabelShort ?? "null"} and {dad?.LabelShort ?? "null"}");
            foreach (Pawn baby in __instance.babies)
            {
                if (baby?.RaceProps?.Humanlike == true)
                {
                    if (baby.genes == null)
                    {
                        baby.genes = new Pawn_GeneTracker(baby);
                    }

                    GeneDef preexistingGene = null;
                    GeneDef bloodlineGeneToAssign = null;

                    // Cleanup preexisting bloodline genes
                    foreach (var gene in baby.genes.GenesListForReading.ToList())
                    {
                        if (BloodlineUtility.IsBloodlineGeneDef(gene.def) || BloodlineUtility.IsVanillaInbredGene(gene.def))
                        {
                            if (preexistingGene == null)
                                preexistingGene = gene.def;
                            baby.genes.RemoveGene(gene);
                            LogUtility.DebugInfo("Removed bloodline gene " + gene + " from RJW Pregnancy for pawn " + baby.LabelShort);
                        }
                    }

                    var tier3BloodlineGeneDef = DefDatabase<GeneDef>.GetNamed("ACI_Strong_Blood_Gen3", false);
                    var tier3InbredGeneDef = DefDatabase<GeneDef>.GetNamed("ACI_Inbred_Gen3", false);

                    // Determine the bloodline gene to assign
                    if (tier3BloodlineGeneDef != null && preexistingGene == tier3BloodlineGeneDef)
                    {
                        bloodlineGeneToAssign = tier3BloodlineGeneDef;
                    }
                    else if (tier3InbredGeneDef != null && preexistingGene == tier3InbredGeneDef)
                    {
                        bloodlineGeneToAssign = tier3InbredGeneDef;
                    }
                    else
                    {
                        InheritanceCalculator inheritanceCalculator = new InheritanceCalculator();
                        ACIModSettings settings = ACIMod.Settings;
                        if (settings != null)
                            bloodlineGeneToAssign = inheritanceCalculator.GetBloodlineGeneToAssign(mother, dad, settings.enableInbredGene, settings.enableStrongBloodGene, settings.inheritanceMode, ACIMod.PreceptHandler);
                    }

                    // Assign the gene
                    if (bloodlineGeneToAssign != null)
                    {
                        baby.genes.AddGene(bloodlineGeneToAssign, false);
                        LogUtility.DebugInfo("Assigned bloodline gene " + bloodlineGeneToAssign.defName + " to RJW Pregnancy for pawn " + (mother?.LabelShort ?? "null"));
                    }
                }
            }
        }
    }
}
