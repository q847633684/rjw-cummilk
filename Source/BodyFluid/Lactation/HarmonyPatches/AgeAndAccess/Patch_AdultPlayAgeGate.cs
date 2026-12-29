using HarmonyLib;
using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>爱语、世界生成恋人、同床 lovin 跟人形成年线。</summary>
public static class Patch_AdultPlayAgeGate
{
    [HarmonyPatch(typeof(CompAbilityEffect_WordOfLove), nameof(CompAbilityEffect_WordOfLove.ValidateTarget))]
    public static class WordOfLove
    {
        public static void Postfix(LocalTargetInfo target, bool showMessages, CompAbilityEffect_WordOfLove __instance, ref bool __result)
        {
            if (!__result) return;
            Pawn caster = __instance.parent?.pawn;
            Pawn victim = target.Pawn;
            if (Reject(caster, showMessages) || Reject(victim, showMessages))
                __result = false;
        }

        static bool Reject(Pawn pawn, bool showMessages)
        {
            if (!AdultSurgeryAge.TooYoung(pawn)) return false;
            if (showMessages)
                Messages.Message(AdultSurgeryAge.TooYoungReport().Reason, pawn, MessageTypeDefOf.RejectInput, false);
            return true;
        }
    }

    [HarmonyPatch(typeof(LovePartnerRelationUtility), nameof(LovePartnerRelationUtility.LovePartnerRelationGenerationChance))]
    public static class GeneratedLovers
    {
        public static void Postfix(Pawn generated, Pawn other, ref float __result)
        {
            if (__result <= 0f) return;
            if (AdultSurgeryAge.TooYoung(generated) || AdultSurgeryAge.TooYoung(other))
                __result = 0f;
        }
    }

    [HarmonyPatch(typeof(LovePartnerRelationUtility), nameof(LovePartnerRelationUtility.GetLovinMtbHours))]
    public static class LovinMtb
    {
        public static void Postfix(Pawn pawn, Pawn partner, ref float __result)
        {
            if (__result <= 0f) return;
            if (AdultSurgeryAge.TooYoung(pawn) || AdultSurgeryAge.TooYoung(partner))
                __result = -1f;
        }
    }
}
