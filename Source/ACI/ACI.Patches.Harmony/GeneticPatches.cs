using ACI.Core.Mod;
using ACI.Core.Utilities;
using ACI.Systems.Genetics;
using ACI.Systems.Reproduction;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using Verse;
using Verse.Noise;

namespace ACI.Patches.Harmony;

public static class GeneticPatches
{
    [HarmonyPatch(typeof(Pawn_GeneTracker), "AddGene", new Type[]
    {
        typeof(GeneDef),
        typeof(bool)
    })]
    public static class Patch_Pawn_GeneTracker_AddGene
    {
        private static GeneDef? SwapInbredGene(GeneDef originalGeneDef)
        {
            if (originalGeneDef?.defName != "Inbred")
            {
                return originalGeneDef;
            }
            ACIModSettings settings = ACIMod.Settings;
            if (settings == null)
            {
                return null;
            }
            if (!settings.enableInbredGene)
            {
                return null;
            }
            return BloodlineUtility.GetInbredGeneDef();
        }

        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            bool patched = false;
            foreach (CodeInstruction instruction in instructions)
            {
                if (!patched && instruction.opcode == OpCodes.Ldarg_1)
                {
                    yield return new CodeInstruction(OpCodes.Ldarg_1, (object)null);
                    yield return new CodeInstruction(OpCodes.Call, (object)AccessTools.Method(typeof(Patch_Pawn_GeneTracker_AddGene), "SwapInbredGene", (Type[])null, (Type[])null));
                    yield return new CodeInstruction(OpCodes.Starg_S, (object)1);
                    yield return new CodeInstruction(OpCodes.Ldarg_1, (object)null);
                    patched = true;
                }
                else
                {
                    yield return instruction;
                }
            }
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

    [HarmonyPatch(typeof(World), MethodType.Constructor)]
    public static class Patch_World_Constructor
    {
        public static void Postfix(World __instance)
        {
            if (__instance.GetComponent<BloodlineGeneWorldData>() == null)
            {
                __instance.components.Add(new BloodlineGeneWorldData(__instance));
            }
        }
    }

    [HarmonyPatch(typeof(Pawn), "Destroy")]
    public static class Patch_Pawn_Destroy
    {
        public static void Postfix(Pawn __instance)
        {
            Find.World?.GetComponent<BloodlineGeneWorldData>()?.DeregisterPawn(__instance);
        }
    }

    [HarmonyPatch(typeof(Game), "FinalizeInit")]
    [HarmonyPriority(700)]
    public static class GameInitializationPatch
    {
        public static void Postfix(Game __instance)
        {
            if (__instance.GetComponent<BirthProcessorComponent>() == null)
            {
                __instance.components.Add(new BirthProcessorComponent(__instance));
            }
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
            genesListForReading.RemoveAll(BloodlineUtility.IsVanillaInbredGene);
            genesListForReading.RemoveAll(BloodlineUtility.IsBloodlineGeneDef);
            InheritanceCalculator inheritanceCalculator = new InheritanceCalculator();
            ACIModSettings settings = ACIMod.Settings;
            GeneDef bloodlineGeneToAssign = inheritanceCalculator.GetBloodlineGeneToAssign(pawn, father, settings.enableInbredGene, settings.enableStrongBloodGene, settings.inheritanceMode, ACIMod.PreceptHandler);

            if (bloodlineGeneToAssign != null)
            {
                // This is the vanilla logic for Biotech
                genesListForReading.Add(bloodlineGeneToAssign);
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

        public static void Postfix(ref GeneSet __result, Pawn father, Pawn mother)
        {
            if (__result != null && mother != null && father != null)
            {
                __result.GenesListForReading.RemoveAll(BloodlineUtility.IsVanillaInbredGene);
            }
        }
    }
}