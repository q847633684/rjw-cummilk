using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using BodyFluid.Core;
using RimWorld;
using Verse;

namespace BodyFluid.Lactation;

/// <summary>
/// 原版恋爱年龄改跟人形成年线。硬门槛从设置线开始；成功率按原版两年爬升，
/// 只是把 16～18 整段平移到「设置线～设置线+2」。
/// </summary>
public static class Patch_RomanceAgeGate
{
    public static float RomanceMinYears() => BodyFluidSettings.HumanlikeAdultMinYears;

    public static float RomanceRampEndYears() => BodyFluidSettings.HumanlikeAdultMinYears + 2f;

    public static IEnumerable<CodeInstruction> ReplaceFloat(IEnumerable<CodeInstruction> instructions, float from, int expected, string label)
        => ReplaceFloat(instructions, from, expected, label, nameof(RomanceMinYears));

    public static IEnumerable<CodeInstruction> ReplaceFloat(IEnumerable<CodeInstruction> instructions, float from, int expected, string label, string getterName)
    {
        var getter = AccessTools.Method(typeof(Patch_RomanceAgeGate), getterName);
        int replaced = 0;
        foreach (CodeInstruction ins in instructions)
        {
            if (ins.opcode == OpCodes.Ldc_R4 && ins.operand is float years && years == from)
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
            Log.Warning($"[BodyFluid] Romance age transpiler replaced {replaced}×{from} in {label}, expected {expected}.");
    }

    static bool UnderRomanceLine(Pawn pawn)
        => pawn?.RaceProps?.Humanlike == true
           && pawn.ageTracker != null
           && pawn.ageTracker.AgeBiologicalYearsFloat < BodyFluidSettings.HumanlikeAdultMinYears;

    static AcceptanceReport TooYoung(Pawn pawn, bool initiator, bool forOpinionExplanation)
    {
        if (!forOpinionExplanation) return false;
        float minYears = BodyFluidSettings.HumanlikeAdultMinYears;
        return initiator
            ? "BodyFluid.RomanceTooYoungInitiator".Translate(pawn.Named("PAWN"), minYears.ToString("0"))
            : "BodyFluid.RomanceTooYoungTarget".Translate(pawn.Named("PAWN"), minYears.ToString("0"));
    }

    [HarmonyPatch(typeof(RelationsUtility), nameof(RelationsUtility.RomanceEligible))]
    public static class Eligible
    {
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            => ReplaceFloat(instructions, 16f, 1, nameof(RelationsUtility.RomanceEligible));

        public static void Postfix(Pawn pawn, bool initiator, bool forOpinionExplanation, ref AcceptanceReport __result)
        {
            if (!UnderRomanceLine(pawn)) return;
            if (__result.Accepted || forOpinionExplanation)
                __result = TooYoung(pawn, initiator, forOpinionExplanation);
        }
    }

    [HarmonyPatch(typeof(RelationsUtility), nameof(RelationsUtility.RomanceEligiblePair))]
    public static class EligiblePair
    {
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            => ReplaceFloat(instructions, 16f, 1, nameof(RelationsUtility.RomanceEligiblePair));

        public static void Postfix(Pawn initiator, Pawn target, bool forOpinionExplanation, ref AcceptanceReport __result)
        {
            if (UnderRomanceLine(initiator) && (__result.Accepted || (forOpinionExplanation && __result.Reason.NullOrEmpty())))
            {
                __result = TooYoung(initiator, initiator: true, forOpinionExplanation);
                return;
            }
            if (!UnderRomanceLine(target)) return;
            if (__result.Accepted
                || (forOpinionExplanation && __result.Reason == "CantRomanceTargetYoung".Translate()))
            {
                __result = TooYoung(target, initiator: false, forOpinionExplanation);
            }
        }
    }

    [HarmonyPatch(typeof(SocialCardUtility), "CanDrawTryRomance")]
    public static class DrawTryRomanceAge
    {
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            => ReplaceFloat(instructions, 16f, 1, "SocialCardUtility.CanDrawTryRomance");
    }

    [HarmonyPatch(typeof(Pawn_RelationsTracker), nameof(Pawn_RelationsTracker.SecondaryLovinChanceFactor))]
    public static class LovinChanceAgeFloor
    {
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            => ReplaceFloat(instructions, 16f, 2, nameof(Pawn_RelationsTracker.SecondaryLovinChanceFactor));
    }

    [HarmonyPatch(typeof(Pawn_RelationsTracker), nameof(Pawn_RelationsTracker.LovinAgeFactor))]
    public static class LovinAgeRamp
    {
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> start = new(ReplaceFloat(instructions, 16f, 2, nameof(Pawn_RelationsTracker.LovinAgeFactor)));
            return ReplaceFloat(start, 18f, 2, nameof(Pawn_RelationsTracker.LovinAgeFactor), nameof(RomanceRampEndYears));
        }
    }
}
