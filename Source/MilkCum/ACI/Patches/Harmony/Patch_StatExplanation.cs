using System;
using System.Reflection;
using MilkCum.ACI.Core.Mod;
using MilkCum.ACI.Systems.Royalty;
using HarmonyLib;
using RimWorld;
using Verse;

namespace MilkCum.ACI.Patches.Harmony;

[HarmonyPatch]
public static class Patch_StatExplanation
{
    private static MethodBase TargetMethod()
    {
        return AccessTools.Method(typeof(StatWorker), "GetExplanationUnfinalized", new Type[2]
        {
            typeof(StatRequest),
            typeof(ToStringNumberSense)
        }, (Type[])null);
    }

    [HarmonyPriority(200)]
    private static void Postfix(StatWorker __instance, StatRequest req, ref string __result)
    {
        if (!ModsConfig.RoyaltyActive)
        {
            return;
        }
        FieldInfo fieldInfo = AccessTools.Field(typeof(StatWorker), "stat");
        if (!(fieldInfo == null) && fieldInfo.GetValue(__instance) is StatDef statDef && statDef == StatDefOf.MeditationFocusStrength && req.Thing is Pawn pawn)
        {
            ACIModSettings settings = ACIMod.Settings;
            if (settings == null) return;
            string meditationBonusExplanation = MeditationCalculator.GetMeditationBonusExplanation(pawn, settings.enableMeditationModifiers, settings.selectedLoreTheme);
            if (!string.IsNullOrEmpty(meditationBonusExplanation))
            {
                __result = __result + "\n\n" + "ACI.BloodlineEffects".Translate() + ": " + meditationBonusExplanation;
            }
        }
    }
}
