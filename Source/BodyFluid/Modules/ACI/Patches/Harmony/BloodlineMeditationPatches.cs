using HarmonyLib;
using RimWorld;
using Verse;

namespace BodyFluid.ACI;

public static class BloodlineMeditationPatches
{
    [HarmonyPatch(typeof(MeditationUtility), "PsyfocusGainPerTick")]
    public static class Patch_PsyfocusGainPerTick
    {
        private static void Postfix(Pawn pawn)
        {
            // 数值倍率已迁移至 StatPart_ACIBloodlineMeditation（MeditationFocusGain），此处仅保留 tick 心情副作用。
            if (!ModsConfig.RoyaltyActive || pawn == null) return;
            ACIModSettings settings = ACIMod.Settings;
            if (settings != null)
                MeditationCalculator.TryApplyThemeMoodletOnTick(pawn, settings.enableMeditationModifiers, settings.selectedLoreTheme);
        }
    }
}
