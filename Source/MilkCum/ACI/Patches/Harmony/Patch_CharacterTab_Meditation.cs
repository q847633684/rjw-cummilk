using System.Reflection;
using MilkCum.ACI.Core.Mod;
using MilkCum.ACI.Systems.Royalty;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.ACI.Patches.Harmony;

[HarmonyPatch(typeof(ITab_Pawn_Character), "FillTab")]
[HarmonyPriority(200)]
public static class Patch_CharacterTab_Meditation
{
    private static readonly PropertyInfo? selPawnProperty;

    static Patch_CharacterTab_Meditation()
    {
        selPawnProperty = typeof(ITab).GetProperty("SelPawn", BindingFlags.Instance | BindingFlags.Public);
    }

    public static void Postfix(ITab_Pawn_Character __instance)
    {
        if (!ModsConfig.RoyaltyActive || selPawnProperty == null)
        {
            return;
        }
        Pawn pawn = selPawnProperty.GetValue(__instance) as Pawn;
        if (pawn?.psychicEntropy != null)
        {
            ACIModSettings settings = ACIMod.Settings;
            string meditationBonusExplanation = MeditationCalculator.GetMeditationBonusExplanation(pawn, settings.enableMeditationModifiers, settings.selectedLoreTheme);
            if (!string.IsNullOrEmpty(meditationBonusExplanation))
            {
                TooltipHandler.TipRegion(new Rect(0f, 0f, 100f, 20f), meditationBonusExplanation);
            }
        }
    }
}
