using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.Integrations;

/// <summary>
/// Vanilla Milk Expanded 软桥：不引用 Building_Milk.dll，按类型名挂补丁。
/// 审查 3.2：旧 EqualMilking_VME_HarmonyPatch.dll 依赖已更名的 EqualMilking 程序集，已失效。
/// </summary>
[StaticConstructorOnStartup]
internal static class VmeBridge
{
	// LoadFolders / About 用大写；ModsConfig 通常不区分大小写，双检更稳（复审 N6）
	const string VmePackageId = "DRILLEDHEAD.MILKEXPANDED";
	const string VmePackageIdLower = "drilledhead.milkexpanded";

	static VmeBridge()
	{
		if (!ModsConfig.IsActive(VmePackageId) && !ModsConfig.IsActive(VmePackageIdLower))
			return;

		var harmony = new Harmony("TianTian.MilkCum.vme");
		try
		{
			PatchAssigningCandidates(harmony);
			PatchLayMilk(harmony);
			Log.Message("[MilkCum] Vanilla Milk Expanded bridge active.");
		}
		catch (Exception ex)
		{
			Log.Warning($"[MilkCum] VME bridge failed: {ex.Message}");
		}
	}

	static Type FindType(params string[] names)
	{
		foreach (string n in names)
		{
			Type t = AccessTools.TypeByName(n);
			if (t != null) return t;
		}
		return null;
	}

	static void PatchAssigningCandidates(Harmony harmony)
	{
		Type box = FindType("CompAssignableToPawn_Box", "Building_Milk.CompAssignableToPawn_Box");
		if (box == null)
		{
			Log.Message("[MilkCum] VME CompAssignableToPawn_Box not found; skip AssigningCandidates patch.");
			return;
		}
		MethodInfo getter = AccessTools.PropertyGetter(box, "AssigningCandidates");
		if (getter == null)
		{
			Log.Warning("[MilkCum] VME AssigningCandidates getter missing.");
			return;
		}
		harmony.Patch(getter,
			prefix: new HarmonyMethod(typeof(VmeBridge), nameof(AssigningCandidates_Prefix)));
	}

	static void PatchLayMilk(Harmony harmony)
	{
		Type giver = FindType("JobGiver_LayMilk", "Building_Milk.JobGiver_LayMilk", "VJobGiver_LayMilk");
		if (giver == null)
		{
			Log.Message("[MilkCum] VME JobGiver_LayMilk not found; skip TryGiveJob patch.");
			return;
		}
		MethodInfo tryGive = AccessTools.Method(giver, "TryGiveJob");
		if (tryGive == null)
		{
			Log.Warning("[MilkCum] VME TryGiveJob missing.");
			return;
		}
		harmony.Patch(tryGive,
			prefix: new HarmonyMethod(typeof(VmeBridge), nameof(TryGiveJob_Prefix)));
	}

	/// <summary>奶箱候选人：非人形床 → 本殖民地可挤且在泌乳的单位。</summary>
	public static bool AssigningCandidates_Prefix(ThingComp __instance, ref IEnumerable<Pawn> __result)
	{
		try
		{
			Thing parent = __instance?.parent;
			if (parent == null || !parent.Spawned || parent.Map == null)
			{
				__result = Enumerable.Empty<Pawn>();
				return false;
			}
			bool bedHumanlike = parent.def?.building?.bed_humanlike ?? false;
			if (!bedHumanlike)
			{
				// 物化：VME 分配 UI 可能对同一序列多次 Any/Count/枚举，避免反复 GetBreastPoolEntries。
				__result = ListerAsync.AllColonyPawns(parent.Map)
					.Where(p => p != null && p.IsMilkable() && p.IsLactating()
						&& p.GetBreastPoolEntries().Count > 0)
					.ToList();
				return false;
			}
			// 人形床：走原版逻辑
			return true;
		}
		catch (Exception ex)
		{
			Log.Warning($"[MilkCum] VME AssigningCandidates: {ex.Message}");
			__result = Enumerable.Empty<Pawn>();
			return false;
		}
	}

	/// <summary>仅对本 mod 可挤且 ActiveAndFull 的单位允许 LayMilk。</summary>
	public static bool TryGiveJob_Prefix(ref Job __result, Pawn pawn)
	{
		if (pawn == null || !pawn.IsMilkable())
		{
			__result = null;
			return false;
		}
		var comp = pawn.CompEquallyMilkable();
		if (comp?.ActiveAndFull != true)
		{
			__result = null;
			return false;
		}
		return true;
	}
}
