using System;
using HarmonyLib;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Helpers;

/// <summary>
/// ElToro Menstruation Fluids：漏奶图读原版 Charge/fullChargeAmount，对本 mod 双池不准。
/// 软 Prefix 其 MilkFullness 扩展，改为 Fullness/maxFullness。
/// </summary>
public static class MenstruationFluidsIntegration
{
	public static void ApplyPatches(Harmony harmony)
	{
		if (ModLister.GetModWithIdentifier("eltoro.rjw.menstruation.fluids") == null) return;
		try
		{
			var t = AccessTools.TypeByName("RJW_Menstruation_Fluids.Patch_Utility_DrawBreastIcon_MilkLeakOverlay");
			var m = t != null ? AccessTools.Method(t, "MilkFullness", new[] { typeof(Pawn) }) : null;
			if (m == null)
			{
				Log.WarningOnce("[MilkCum] Menstruation Fluids MilkFullness not found; milk drip overlay may ignore dual pools.", 0x464C5544);
				return;
			}
			harmony.Patch(m, prefix: new HarmonyMethod(typeof(MenstruationFluidsIntegration), nameof(MilkFullness_Prefix)));
		}
		catch (Exception ex)
		{
			Log.WarningOnce($"[MilkCum] Menstruation Fluids bridge failed: {ex.Message}", 0x464C5545);
		}
	}

	/// <summary>有双池时返回 0～1 满度比例，并跳过对方 Charge 算法。</summary>
	public static bool MilkFullness_Prefix(Pawn pawn, ref float __result)
	{
		if (!EqualMilkingSettings.enableMenstruationFluidsBridge || pawn == null) return true;
		var milk = pawn.CompEquallyMilkable();
		if (milk == null || !pawn.IsLactating()) return true;
		float maxF = Mathf.Max(0.01f, milk.maxFullness);
		__result = Mathf.Clamp01(milk.Fullness / maxF);
		return false;
	}
}
