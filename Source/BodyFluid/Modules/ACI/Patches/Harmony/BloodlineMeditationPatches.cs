using HarmonyLib;
using RimWorld;
using Verse;

namespace BodyFluid.ACI;

public static class BloodlineMeditationPatches
{
    [HarmonyPatch(typeof(MeditationUtility), "PsyfocusGainPerTick")]
    public static class Patch_PsyfocusGainPerTick
    {
        private static void Postfix(Pawn pawn, Thing focus, ref float __result)
        {
            if (ModsConfig.RoyaltyActive)
            {
                ACIModSettings settings = ACIMod.Settings;
                if (settings != null)
                {
                    __result *= MeditationCalculator.GetBloodlineMeditationMultiplier(pawn, settings.enableMeditationModifiers, settings.selectedLoreTheme);
                }
            }
        }
    }
}
