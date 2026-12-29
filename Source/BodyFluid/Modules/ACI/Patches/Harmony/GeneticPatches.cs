using BodyFluid.ACI.Core.Mod;
using BodyFluid.ACI.Core.Utilities;
using BodyFluid.ACI.Systems.Genetics;
using BodyFluid.ACI.Systems.Reproduction;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using Verse;
using Verse.Noise;

namespace BodyFluid.ACI.Patches.Harmony;

public static class GeneticPatches
{
    [HarmonyPatch(typeof(Pawn_GeneTracker), "AddGene", new Type[]
    {
        typeof(GeneDef),
        typeof(bool)
    })]
    public static class Patch_Pawn_GeneTracker_AddGene
    {
        [HarmonyPrefix]
        public static bool Prefix(ref GeneDef geneDef)
        {
            if (geneDef?.defName != "Inbred")
            {
                return true;
            }
            ACIModSettings settings = ACIMod.Settings;
            if (settings == null || !settings.enableInbredGene)
            {
                return false;
            }
            GeneDef? replacement = BloodlineUtility.GetInbredGeneDef();
            if (replacement == null)
            {
                return false;
            }
            geneDef = replacement;
            return true;
        }
    }

    [HarmonyPatch(typeof(GeneUtility), nameof(GeneUtility.GenesInOrder), MethodType.Getter)]
    public static class Patch_GenesInOrder
    {
        public static void Postfix(ref List<GeneDef> __result)
        {
            __result?.RemoveAll((GeneDef g) => g?.defName == "Inbred");
        }
    }

    [HarmonyPatch(typeof(PawnGenerator), "GeneratePawn", new Type[] { typeof(PawnGenerationRequest) })]
    [HarmonyPriority(600)]
    public static class Patch_PawnGenerator_GeneratePawn
    {
        public static void Postfix(Pawn __result)
        {
            if (__result?.ageTracker != null && __result.ageTracker.AgeBiologicalYears == 0 && __result.ageTracker.AgeBiologicalTicks < 2500)
            {
                ACIMod.BirthManager?.RegisterNewBaby(__result);
            }
        }
    }

    [HarmonyPatch(typeof(HediffWithParents), "SetParents")]
    public static class Patch_HediffWithParents_SetParents
    {
        public static void Postfix(HediffWithParents __instance, Pawn father, GeneSet geneSet)
        {
            Pawn pawn = __instance.pawn;
            if (!(__instance is Hediff_Pregnant hediff_Pregnant) || pawn == null || father == null || geneSet == null)
            {
                return;
            }
            LogUtility.DebugInfo($"Calculating Biotech gene inheritance for the children of {pawn.LabelShort} and {father.LabelShort}");
            List<GeneDef> genesListForReading = geneSet.GenesListForReading;
            // 14.5：与 RJW 路径统一保留第三代基因（完整扫描后再移除重抽）
            var tier3Strong = DefDatabase<GeneDef>.GetNamed("ACI_Strong_Blood_Gen3", false);
            var tier3Inbred = DefDatabase<GeneDef>.GetNamed("ACI_Inbred_Gen3", false);
            GeneDef keptTier3 = null;
            for (int i = 0; i < genesListForReading.Count; i++)
            {
                GeneDef g = genesListForReading[i];
                if (g != null && (g == tier3Strong || g == tier3Inbred))
                {
                    keptTier3 = g;
                    break;
                }
            }
            genesListForReading.RemoveAll(BloodlineUtility.IsVanillaInbredGene);
            genesListForReading.RemoveAll(BloodlineUtility.IsBloodlineGeneDef);
            ACIModSettings settings = ACIMod.Settings;
            if (settings == null && keptTier3 == null)
            {
                return;
            }
            GeneDef bloodlineGeneToAssign = keptTier3
                ?? new InheritanceCalculator().GetBloodlineGeneToAssign(pawn, father, settings.enableInbredGene, settings.enableStrongBloodGene, settings.inheritanceMode, ACIMod.PreceptHandler);

            if (bloodlineGeneToAssign != null)
            {
                // Use GeneSet.AddGene so internal SortGenes()/DirtyCache() stay consistent
                geneSet.AddGene(bloodlineGeneToAssign);
                HediffComp_ACI_Bloodline hediffComp_ACI_Bloodline = hediff_Pregnant.TryGetComp<HediffComp_ACI_Bloodline>();
                if (hediffComp_ACI_Bloodline != null)
                {
                    hediffComp_ACI_Bloodline.inheritedBloodlineGene = bloodlineGeneToAssign;
                    LogUtility.DebugInfo("Assigned bloodline gene " + bloodlineGeneToAssign.defName + " to Biotech Pregnancy for pawn " + pawn.LabelShort);
                    return;
                }
                LogUtility.Warning("Failed to find HediffComp_ACI_Bloodline on pregnancy " + hediff_Pregnant.Label + " for pawn " + pawn.LabelShort + ". Bloodline gene may not be set correctly.");
            }
        }
    }

    [HarmonyPatch]
    public static class Patch_PregnancyUtility_GetInheritedGeneSet
    {
        [HarmonyTargetMethod]
        public static MethodBase TargetMethod()
        {
            return AccessTools.Method(typeof(PregnancyUtility), "GetInheritedGeneSet", new Type[3]
            {
                typeof(Pawn),
                typeof(Pawn),
                typeof(bool).MakeByRefType()
            }, (Type[])null);
        }

        public static bool Prepare()
        {
            return TargetMethod() != null;
        }

        public static void Postfix(ref GeneSet __result, Pawn father, Pawn mother)
        {
            if (__result != null && mother != null && father != null)
            {
                __result.GenesListForReading.RemoveAll(BloodlineUtility.IsVanillaInbredGene);
            }
        }
    }
}
