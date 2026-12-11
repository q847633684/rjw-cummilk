using System;
using System.Reflection;
using ACI.Core.Mod;
using ACI.Systems.Royalty;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ACI.Patches.Harmony;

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

	[HarmonyPatch(typeof(JobDriver_Meditate), "MeditationTick")]
	[HarmonyPriority(600)]
	public static class Patch_MeditationTick
	{
		private static FieldInfo? psyfocusPerTickField;

		static Patch_MeditationTick()
		{
			psyfocusPerTickField = typeof(JobDriver_Meditate).GetField("psyfocusPerTick", BindingFlags.Instance | BindingFlags.NonPublic);
		}

		public static void Prefix(JobDriver_Meditate __instance)
		{
			if (!ModsConfig.RoyaltyActive)
			{
				return;
			}
			Pawn pawn = __instance.pawn;
			if (pawn?.psychicEntropy != null)
			{
				ACIModSettings settings = ACIMod.Settings;
				float bloodlineMeditationMultiplier = MeditationCalculator.GetBloodlineMeditationMultiplier(pawn, settings.enableMeditationModifiers, settings.selectedLoreTheme);
				if (Math.Abs(bloodlineMeditationMultiplier - 1f) > 0.01f && psyfocusPerTickField != null)
				{
					float num = (float)(psyfocusPerTickField.GetValue(__instance) ?? ((object)0f)) * bloodlineMeditationMultiplier;
					psyfocusPerTickField.SetValue(__instance, num);
				}
			}
		}
	}
}
