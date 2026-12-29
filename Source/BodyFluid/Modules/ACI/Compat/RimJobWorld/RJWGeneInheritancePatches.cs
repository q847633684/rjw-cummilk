using BodyFluid.ACI.Core.Mod;
using BodyFluid.ACI.Core.Utilities;
using BodyFluid.ACI.Systems.Genetics;
using HarmonyLib;
using RimWorld;
using rjw;
using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace BodyFluid.ACI.Compat.RimJobWorld;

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

                GeneDef keptTier3 = null;
                GeneDef bloodlineGeneToAssign = null;
                var tier3BloodlineGeneDef = DefDatabase<GeneDef>.GetNamed("ACI_Strong_Blood_Gen3", false);
                var tier3InbredGeneDef = DefDatabase<GeneDef>.GetNamed("ACI_Inbred_Gen3", false);

                // 14.5：清理前先完整扫描全部基因，只要存在任意 Gen3 基因即保留（修复仅看第一个 gene 的漏判）
                foreach (var gene in baby.genes.GenesListForReading.ToList())
                {
                    if (BloodlineUtility.IsBloodlineGeneDef(gene.def) || BloodlineUtility.IsVanillaInbredGene(gene.def))
                    {
                        if (keptTier3 == null && (gene.def == tier3BloodlineGeneDef || gene.def == tier3InbredGeneDef))
                            keptTier3 = gene.def;
                        baby.genes.RemoveGene(gene);
                        LogUtility.DebugInfo("Removed bloodline gene " + gene + " from RJW Pregnancy for pawn " + baby.LabelShort);
                    }
                }

                // Determine the bloodline gene to assign
                if (keptTier3 != null)
                {
                    bloodlineGeneToAssign = keptTier3;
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
