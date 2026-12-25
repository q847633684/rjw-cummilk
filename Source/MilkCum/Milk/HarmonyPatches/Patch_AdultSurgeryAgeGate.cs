using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using MilkCum.Core;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;

namespace MilkCum.Milk.HarmonyPatches;

/// <summary>原版取卵、节育环、胚胎植入的年龄判断直接改读人形成年线，不再先按 16 岁判一次。</summary>
public static class Patch_AdultSurgeryAgeGate
{
    public static int FertilityMinAgeYears()
        => (int)MilkCumSettings.HumanlikeAdultMinYears;

    public static int SurgeryMinAgeYears(RecipeDef recipe)
    {
        if (recipe?.defName == "ExtractOvum")
            return FertilityMinAgeYears();
        return recipe?.minAllowedAge ?? -1;
    }

    static bool IsGatedSurgery(RecipeDef recipe)
        => recipe?.defName is "ExtractOvum" or "ImplantIUD" or "ImplantEmbryo";

    static IEnumerable<CodeInstruction> ReplaceMinAllowedAge(IEnumerable<CodeInstruction> instructions, string label)
    {
        var field = AccessTools.Field(typeof(RecipeDef), nameof(RecipeDef.minAllowedAge));
        var getter = AccessTools.Method(typeof(Patch_AdultSurgeryAgeGate), nameof(SurgeryMinAgeYears));
        int replaced = 0;
        foreach (CodeInstruction ins in instructions)
        {
            if (ins.opcode == OpCodes.Ldfld && ins.operand is System.Reflection.FieldInfo loaded && loaded == field)
            {
                CodeInstruction replacement = new(OpCodes.Call, getter);
                replacement.labels.AddRange(ins.labels);
                replacement.blocks.AddRange(ins.blocks);
                replaced++;
                yield return replacement;
                continue;
            }
            yield return ins;
        }
        if (replaced == 0)
            Log.Warning($"[MilkCum] Fertility age transpiler found no minAllowedAge in {label}.");
    }

    static IEnumerable<CodeInstruction> ReplaceAgeSixteen(IEnumerable<CodeInstruction> instructions, int expected, string label)
    {
        var getter = AccessTools.Method(typeof(Patch_AdultSurgeryAgeGate), nameof(FertilityMinAgeYears));
        int replaced = 0;
        foreach (CodeInstruction ins in instructions)
        {
            if (IsIntSixteen(ins))
            {
                CodeInstruction replacement = new(OpCodes.Call, getter);
                replacement.labels.AddRange(ins.labels);
                replacement.blocks.AddRange(ins.blocks);
                replaced++;
                yield return replacement;
                continue;
            }
            yield return ins;
        }
        if (replaced != expected)
            Log.Warning($"[MilkCum] Fertility age transpiler replaced {replaced}×16 in {label}, expected {expected}.");
    }

    static bool IsIntSixteen(CodeInstruction ins)
    {
        if (ins.opcode == OpCodes.Ldc_I4_S && ins.operand is sbyte s && s == 16) return true;
        if (ins.opcode == OpCodes.Ldc_I4 && ins.operand is int n && n == 16) return true;
        return false;
    }

    [HarmonyPatch(typeof(Recipe_ExtractOvum), nameof(Recipe_ExtractOvum.AvailableReport))]
    public static class ExtractOvum
    {
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            => ReplaceMinAllowedAge(instructions, "Recipe_ExtractOvum.AvailableReport");
    }

    [HarmonyPatch(typeof(Recipe_Surgery), nameof(Recipe_Surgery.AvailableOnNow))]
    public static class SurgeryAvailableOnNow
    {
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            => ReplaceMinAllowedAge(instructions, "Recipe_Surgery.AvailableOnNow");
    }

    [HarmonyPatch(typeof(Recipe_ImplantIUD), nameof(Recipe_ImplantIUD.AvailableOnNow))]
    public static class ImplantIud
    {
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            => ReplaceAgeSixteen(instructions, 1, "Recipe_ImplantIUD.AvailableOnNow");
    }

    [HarmonyPatch(typeof(RecipeWorker), nameof(RecipeWorker.AvailableReport))]
    public static class ImplantIudReport
    {
        public static void Postfix(RecipeWorker __instance, Thing thing, ref AcceptanceReport __result)
        {
            if (__instance?.recipe?.defName != "ImplantIUD") return;
            if (thing is Pawn pawn && AdultSurgeryAge.TooYoung(pawn))
                __result = AdultSurgeryAge.TooYoungReport();
        }
    }

    [HarmonyPatch(typeof(HumanEmbryo), "CanImplantReport")]
    public static class ImplantEmbryo
    {
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            => ReplaceAgeSixteen(instructions, 2, "HumanEmbryo.CanImplantReport");
    }

    [HarmonyPatch(typeof(Recipe_ImplantEmbryo), nameof(Recipe_ImplantEmbryo.ApplyOnPawn))]
    public static class ImplantEmbryoApply
    {
        public static bool Prefix(Pawn pawn)
            => !AdultSurgeryAge.TooYoung(pawn);
    }

    [HarmonyPatch(typeof(Bill), nameof(Bill.PawnAllowedToStartAnew))]
    public static class SurgeryBillStart
    {
        public static void Postfix(Bill __instance, ref bool __result)
        {
            if (!__result || __instance is not Bill_Medical med) return;
            if (!IsGatedSurgery(med.recipe)) return;
            if (AdultSurgeryAge.TooYoung(med.GiverPawn))
                __result = false;
        }
    }
}
