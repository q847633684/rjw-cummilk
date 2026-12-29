using System;
using System.Reflection;
using BodyFluid.ACI.Core.Mod;
using BodyFluid.ACI.Core.Utilities;
using BodyFluid.ACI.Systems.Ideology;
using BodyFluid.ACI.Systems.Relationships;
using HarmonyLib;
using RimWorld;
using Verse;

namespace BodyFluid.ACI.Patches.Harmony;

public static class RomanceCompatibilityPatches
{
    [HarmonyPatch(typeof(Pawn_RelationsTracker), "SecondaryRomanceChanceFactor")]
    public static class Patch_SecondaryRomanceChanceFactor
    {
        private static readonly FieldInfo pawnField = AccessTools.Field(typeof(Pawn_RelationsTracker), "pawn");

        public static void Postfix(Pawn_RelationsTracker __instance, Pawn otherPawn, ref float __result)
        {
            if (__result <= 0f)
            {
                return;
            }
            if (!(pawnField?.GetValue(__instance) is Pawn pawn))
            {
                LogUtility.Warning("Failed to get pawn from Pawn_RelationsTracker - romance calculation may be incorrect");
            }
            else
            {
                if (pawn?.story == null || otherPawn?.story == null || pawn?.relations == null || otherPawn?.relations == null)
                {
                    return;
                }
                if (!IsWithinWeatherRange(pawn, otherPawn))
                    __result *= 0.1f;
                bool num = FamilyUtility.AreRelatedByBlood(pawn, otherPawn);
                float originalResult = __result;
                if (num)
                {
                    ACIModSettings settings = ACIMod.Settings;
                    float num2 = romanceHelper.CalculateRomanceChanceFactor(pawn, otherPawn, settings.allowParentChild, settings.allowSiblings, settings.allowGrandparentChild, settings.allowUncleNephew);
                    __result *= num2;
                    return;
                }
                float nonFamilyIdeologyModifier = romanceHelper.GetNonFamilyIdeologyModifier(pawn, otherPawn);
                if (Math.Abs(nonFamilyIdeologyModifier - 1f) > 0.01f)
                {
                    __result = ApplyCooperativeModifier(__result, originalResult, nonFamilyIdeologyModifier);
                }
            }
        }

        private static bool IsWithinWeatherRange(Pawn pawn1, Pawn pawn2)
        {
            if (pawn1?.Map == null || pawn2?.Map == null || pawn1.Map != pawn2.Map)
            {
                return true;
            }
            float num = pawn1.Position.DistanceTo(pawn2.Position);
            float weatherMaxRangeCap = GetWeatherMaxRangeCap(pawn1.Map);
            if (weatherMaxRangeCap > 0f)
            {
                return !(num > weatherMaxRangeCap);
            }
            return true;
        }

        private static float GetWeatherMaxRangeCap(Map map)
        {
            return map.weatherManager?.CurWeatherMaxRangeCap ?? (-1f);
        }

        private static float ApplyCooperativeModifier(float currentResult, float originalResult, float ourModifier)
        {
            float num = 0.02f;
            if (compatibilityDetector.IsConservativeModeActive())
            {
                float num2 = 1f + (ourModifier - 1f) * 0.5f;
                return currentResult * num2;
            }
            if (Math.Abs(originalResult) > 0.001f && Math.Abs(currentResult - num) > 0.01f)
            {
                float num3 = (float)Math.Sqrt(currentResult / originalResult * ourModifier);
                return originalResult * num3;
            }
            return currentResult * ourModifier;
        }
    }

    [HarmonyPatch(typeof(InteractionWorker_RomanceAttempt), "RandomSelectionWeight")]
    public static class Patch_InteractionWorker_RomanceAttempt
    {
        public static void Postfix(Pawn initiator, Pawn recipient, ref float __result)
        {
            if (__result <= 0f || initiator?.story == null || recipient?.story == null || initiator?.relations == null || recipient?.relations == null)
            {
                return;
            }
            ACIModSettings settings = ACIMod.Settings;
            RelationshipValidator relationshipValidator = ACIMod.RelationshipValidator;
            if (relationshipValidator == null)
            {
                return;
            }
            bool flag = FamilyUtility.AreRelatedByBlood(initiator, recipient);
            bool flag2 = HasNonFamilyIdeologyEffects(initiator);
            if (!flag && !flag2)
            {
                return;
            }
            if (flag && !relationshipValidator.IsRelationshipAllowed(initiator, recipient, settings.allowParentChild, settings.allowSiblings, settings.allowGrandparentChild, settings.allowUncleNephew))
            {
                __result = 0f;
            }
            else
            {
                if (!PawnHelper.HasValidIdeology(initiator))
                {
                    return;
                }
                PreceptHandler preceptHandler = ACIMod.PreceptHandler;
                if (preceptHandler != null && preceptHandler.PawnHasPrecept(initiator, "ACI_Kin_Seeking_Favored") && !flag)
                {
                    float num = 0.25f;
                    if (compatibilityDetector.IsConservativeModeActive())
                    {
                        num = 1f + (num - 1f) * 0.5f;
                    }
                    __result *= num;
                }
            }
        }

        private static bool HasNonFamilyIdeologyEffects(Pawn pawn)
        {
            if (PawnHelper.HasValidIdeology(pawn))
            {
                return ACIMod.PreceptHandler?.PawnHasPrecept(pawn, "ACI_Kin_Seeking_Favored") ?? false;
            }
            return false;
        }
    }

    [HarmonyPatch(typeof(LovePartnerRelationUtility), "LovePartnerRelationGenerationChance")]
    public static class Patch_LovePartnerRelationGenerationChance
    {
        public static void Postfix(Pawn generated, Pawn other, ref float __result)
        {
            if (!(__result <= 0f) && generated?.story != null && other?.story != null && generated?.relations != null && other?.relations != null && FamilyUtility.AreRelatedByBlood(generated, other))
            {
                ACIModSettings settings = ACIMod.Settings;
                float num = romanceHelper.CalculateRomanceChanceFactor(generated, other, settings.allowParentChild, settings.allowSiblings, settings.allowGrandparentChild, settings.allowUncleNephew);
                if (compatibilityDetector.IsConservativeModeActive())
                {
                    num = 1f + (num - 1f) * 0.7f;
                }
                __result *= num;
            }
        }
    }

    [HarmonyPatch(typeof(RelationsUtility), "RomanceEligiblePair")]
    public static class Patch_RomanceEligiblePair
    {
        public static void Postfix(Pawn initiator, Pawn target, ref AcceptanceReport __result)
        {
            if (__result.Accepted && initiator?.story != null && target?.story != null && initiator?.relations != null && target?.relations != null && FamilyUtility.AreRelatedByBlood(initiator, target))
            {
                ACIModSettings settings = ACIMod.Settings;
                AcceptanceReport acceptanceReport = romanceHelper.IsRomanceEligible(initiator, target, settings.allowParentChild, settings.allowSiblings, settings.allowGrandparentChild, settings.allowUncleNephew);
                if (!acceptanceReport.Accepted)
                {
                    __result = acceptanceReport;
                }
            }
        }
    }

    private static readonly RomanceHelper romanceHelper = new RomanceHelper();

    private static readonly ModCompatibilityDetector compatibilityDetector = new ModCompatibilityDetector();

    sealed class RomanceHelper
    {
        RelationshipValidator RelationshipValidator => ACIMod.RelationshipValidator;
        PreceptHandler PreceptHandler => ACIMod.PreceptHandler;

        public float CalculateRomanceChanceFactor(Pawn initiator, Pawn target, bool allowParentChild, bool allowSiblings, bool allowGrandparent, bool allowUncle)
        {
            if (initiator == null || target == null) return 1f;
            var validator = RelationshipValidator;
            if (validator == null || !validator.IsRelationshipAllowed(initiator, target, allowParentChild, allowSiblings, allowGrandparent, allowUncle)) return 0f;
            if (!FamilyUtility.AreRelatedByBlood(initiator, target)) return 1f;
            var preceptHandler = PreceptHandler;
            if (!PawnHelper.HasValidIdeology(initiator) || preceptHandler == null) return 0.25f;
            if (preceptHandler.PawnHasPrecept(initiator, "ACI_Kin_Seeking_Favored")) return 1f;
            if (preceptHandler.PawnHasPrecept(initiator, "ACI_Kin_Seeking_Common")) return 0.85f;
            if (preceptHandler.PawnHasPrecept(initiator, "ACI_Kin_Seeking_Uncommon")) return 0.5f;
            if (preceptHandler.PawnHasPrecept(initiator, "ACI_Kin_Seeking_Rare")) return 0.25f;
            return 0.25f;
        }

        public float GetNonFamilyIdeologyModifier(Pawn initiator, Pawn target)
        {
            var preceptHandler = PreceptHandler;
            if (!PawnHelper.HasValidIdeology(initiator) || preceptHandler == null) return 1f;
            if (preceptHandler.PawnHasPrecept(initiator, "ACI_Kin_Seeking_Favored") && !FamilyUtility.AreRelatedByBlood(initiator, target))
                return 0.25f;
            return 1f;
        }

        public AcceptanceReport IsRomanceEligible(Pawn initiator, Pawn target, bool allowParentChild, bool allowSiblings, bool allowGrandparent, bool allowUncle)
        {
            var validator = RelationshipValidator;
            if (validator == null || !validator.IsRelationshipAllowed(initiator, target, allowParentChild, allowSiblings, allowGrandparent, allowUncle))
            {
                if (FamilyUtility.AreRelatedByBlood(initiator, target))
                    return new AcceptanceReport("ACI.RomanceForbiddenKinship".Translate());
                return new AcceptanceReport("ACI.RomanceForbiddenColony".Translate());
            }
            return AcceptanceReport.WasAccepted;
        }
    }
}
