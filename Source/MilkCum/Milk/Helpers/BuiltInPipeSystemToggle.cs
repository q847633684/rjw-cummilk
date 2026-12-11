using MilkCum.Core;
using RimWorld;
using Verse;

namespace MilkCum.Milk.Helpers;

/// <summary>内置 VEF 奶管系统 UI 软开关：控制建造栏可见性与断管警报。</summary>
[StaticConstructorOnStartup]
public static class BuiltInPipeSystemToggle
{
	private static readonly string[] PipeDefNames =
	{
		"EM_MilkTap",
		"EM_HumanMilkTap",
		"EM_MilkPipe",
		"EM_UndergroundMilkPipe",
		"EM_MilkValve",
		"EM_MilkContainer"
	};

	static BuiltInPipeSystemToggle()
	{
		ApplyVisibility();
	}

	public static bool IsEnabled => EqualMilkingSettings.enableBuiltInPipeSystem;

	public static bool IsPipeSystemLoaded =>
		DefDatabase<DesignationCategoryDef>.GetNamedSilentFail("EM_PipeNetworks") != null;

	public static void ApplyVisibility()
	{
		DesignationCategoryDef cat = DefDatabase<DesignationCategoryDef>.GetNamedSilentFail("EM_PipeNetworks");
		if (cat == null) return;
		DesignationCategoryDef targetCat = EqualMilkingSettings.enableBuiltInPipeSystem ? cat : null;
		for (int i = 0; i < PipeDefNames.Length; i++)
		{
			ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(PipeDefNames[i]);
			if (def != null)
				def.designationCategory = targetCat;
		}
		cat.ResolveReferences();
		if (MainButtonDefOf.Architect?.TabWindow is MainTabWindow_Architect arch)
			HarmonyLib.AccessTools.Method(typeof(MainTabWindow_Architect), "CacheDesPanels")?.Invoke(arch, null);
	}
}
