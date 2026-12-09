using System;
using System.Reflection;
using HarmonyLib;
using MilkCum.Milk.Helpers;
using MilkCum.RJW;
using RimWorld;
using Verse;

namespace MilkCum.Milk.HarmonyPatches;

/// <summary>
/// 启动末尾轻量自检：核心补丁未挂上打 Warning；可选联动在目标 mod IsActive 但反射签名未命中时 WarningOnce。
/// 便于 RimWorld/RJW 1.7 上游改 API 时第一时间发现。见 记忆库/兼容.md。
/// </summary>
public static class HarmonyPatchSelfCheck
{
	const string HarmonyId = "com.akaster.rimworld.mod.milkcum";
	const string HarmonyIdRjw = "com.akaster.rimworld.mod.equalmilking.rjw";

	public static void RunCore(Harmony harmony)
	{
		if (harmony == null) return;
		try
		{
			CheckPatched(harmony,
				AccessTools.PropertyGetter(typeof(CompMilkable), "Active"),
				"CompMilkable.Active");

			MethodInfo getRelationsString = AccessTools.Method(typeof(SocialCardUtility), "GetRelationsString");
			CheckMethodExists(getRelationsString, "SocialCardUtility.GetRelationsString", core: true);
			CheckPatched(harmony, getRelationsString, "SocialCardUtility.GetRelationsString");
			Type entryType = AccessTools.Inner(typeof(SocialCardUtility), "CachedSocialTabEntry");
			if (entryType == null
				|| AccessTools.Field(entryType, "otherPawn") == null
				|| AccessTools.Field(entryType, "relations") == null)
			{
				Log.Warning("[MilkCum] SocialCardUtility.CachedSocialTabEntry fields otherPawn/relations missing; Chinese kinship labels may not apply.");
			}

			CheckMethodExists(
				AccessTools.Method(typeof(PawnRenderer), "GetDrawParms"),
				"PawnRenderer.GetDrawParms",
				core: true);

			CheckMethodExists(
				AccessTools.Method(typeof(ModsConfig), nameof(ModsConfig.IsActive), new[] { typeof(string) }),
				"ModsConfig.IsActive(string)",
				core: true);

			CheckMethodExists(
				AccessTools.Method(typeof(ThingMaker), nameof(ThingMaker.MakeThing), new[] { typeof(ThingDef), typeof(ThingDef) }),
				"ThingMaker.MakeThing(ThingDef,ThingDef)",
				core: true);

			WarnOptionalBridge(
				new[] { "RJW.GonadzReloaded" },
				() =>
				{
					var hormones = AccessTools.TypeByName("Gonadz.ITab_Pawn_Hormones");
					return AccessTools.Method(hormones, "CalculateEstrogenStatic", new[] { typeof(Pawn) });
				},
				"Gonadz.CalculateEstrogenStatic");

			WarnOptionalBridge(
				new[] { "abscon.privacy.please", "Abscon.Privacy.Please" },
				() =>
				{
					var t = AccessTools.TypeByName("Privacy_Please.PrivacyUtility");
					return AccessTools.Method(t, "PrivacyCheckForPawn", new[] { typeof(Pawn), typeof(float) });
				},
				"PrivacyPlease.PrivacyCheckForPawn");

			WarnOptionalBridge(
				new[] { "rjw.quirks" },
				() =>
				{
					foreach (var typeName in new[] { "rjw.QuirkUtility", "RJW_Quirks.QuirkUtility", "rjw.Modules.Quirks.QuirkUtility" })
					{
						var t = AccessTools.TypeByName(typeName);
						var m = AccessTools.Method(t, "HasQuirk", new[] { typeof(Pawn), typeof(string) });
						if (m != null) return m;
					}
					return null;
				},
				"RJW Quirks.HasQuirk(Pawn,string)");

			WarnOptionalBridge(
				new[] { "rjw.menstruation" },
				() =>
				{
					var util = AccessTools.TypeByName("RJW_Menstruation.MenstruationUtility");
					return AccessTools.Method(util, "GetFirstMenstruationComp", new[] { typeof(Pawn) })
						?? AccessTools.Method(util, "GetBreastComp", new[] { typeof(Pawn) });
				},
				"RJW_Menstruation MenstruationUtility");
		}
		catch (Exception ex)
		{
			Log.Warning($"[MilkCum] Harmony self-check failed: {ex.Message}");
		}
	}

	/// <summary>RJW 程序集补丁跑完后调用。</summary>
	public static void RunRjw()
	{
		try
		{
			if (!ModsConfig.IsActive("rim.job.world")) return;
			var after = RJWSexAndFertility.FindAftersexMethod();
			var end = RJWSexAndFertility.FindSexEndFallbackMethod();
			if (after == null && end == null)
			{
				Log.Warning("[MilkCum] RJW sex finish hook missing: SexUtility.Aftersex and JobDriver_SexBaseInitiator.End not found. Post-sex lactation/letdown bridges disabled until RJW API matches.");
			}

			var fert = AccessTools.Method(AccessTools.TypeByName("rjw.PawnCapacityWorker_Fertility"), "CalculateCapacityLevel");
			if (fert == null)
				Log.WarningOnce("[MilkCum] RJW PawnCapacityWorker_Fertility.CalculateCapacityLevel not found; lactation fertility factor bridge inactive.", 0x524A5746);
		}
		catch (Exception ex)
		{
			Log.Warning($"[MilkCum] RJW self-check failed: {ex.Message}");
		}
	}

	static void CheckMethodExists(MethodBase method, string label, bool core)
	{
		if (method != null) return;
		if (core)
			Log.Warning($"[MilkCum] Core API missing: {label}. Related Harmony patches may be inactive after an upstream update.");
		else
			Log.WarningOnce($"[MilkCum] Optional API missing: {label}.", Gen.HashCombineInt(label.GetHashCode(), 0x53454C46));
	}

	static void CheckPatched(Harmony harmony, MethodBase method, string label)
	{
		if (method == null)
		{
			Log.Warning($"[MilkCum] Core patch target missing: {label}");
			return;
		}
		var info = Harmony.GetPatchInfo(method);
		if (info == null)
		{
			Log.Warning($"[MilkCum] Core patch not applied: {label} (no PatchInfo)");
			return;
		}
		bool ours = false;
		foreach (var p in info.Prefixes)
			if (IsOurs(p.owner)) { ours = true; break; }
		if (!ours)
			foreach (var p in info.Postfixes)
				if (IsOurs(p.owner)) { ours = true; break; }
		if (!ours)
			foreach (var p in info.Transpilers)
				if (IsOurs(p.owner)) { ours = true; break; }
		if (!ours)
			Log.Warning($"[MilkCum] Core patch not applied by this mod: {label}");
	}

	static bool IsOurs(string owner)
	{
		if (string.IsNullOrEmpty(owner)) return false;
		return owner.IndexOf(HarmonyId, StringComparison.OrdinalIgnoreCase) >= 0
			|| owner.IndexOf(HarmonyIdRjw, StringComparison.OrdinalIgnoreCase) >= 0
			|| owner.IndexOf("equalmilking", StringComparison.OrdinalIgnoreCase) >= 0
			|| owner.IndexOf("milkcum", StringComparison.OrdinalIgnoreCase) >= 0;
	}

	static void WarnOptionalBridge(string[] packageIds, Func<MethodBase> resolve, string label)
	{
		bool active = false;
		foreach (string id in packageIds)
		{
			if (!string.IsNullOrEmpty(id) && ModsConfig.IsActive(id))
			{
				active = true;
				break;
			}
		}
		if (!active) return;
		MethodBase m = null;
		try { m = resolve(); }
		catch { /* ignore */ }
		if (m == null)
			Log.WarningOnce(
				$"[MilkCum] Optional mod is active but bridge API missing: {label}. Soft bridge disabled until signatures match.",
				Gen.HashCombineInt(label.GetHashCode(), 0x4F505442));
	}
}
