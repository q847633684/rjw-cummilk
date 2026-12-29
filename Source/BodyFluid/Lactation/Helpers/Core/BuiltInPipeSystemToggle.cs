using System.Collections.Generic;
using BodyFluid.Core;
using RimWorld;
using Verse;

namespace BodyFluid.Lactation;

/// <summary>内置 VEF 奶管系统 UI 软开关：控制建造栏可见性与断管警报。</summary>
[StaticConstructorOnStartup]
public static class BuiltInPipeSystemToggle
{
    private static readonly string[] PipeDefNames =
    {
        "BodyFluid_MilkTap",
        "BodyFluid_MilkPipe",
        "BodyFluid_UndergroundMilkPipe",
        "BodyFluid_MilkValve",
        "BodyFluid_MilkContainer"
    };

    /// <summary>各建筑在补丁合并后的原始建造栏（可能是 BodyFluid_PipeNetworks 或 VCHE_PipeNetworks）。</summary>
    static readonly Dictionary<string, DesignationCategoryDef> _originalCategories = new();

    /// <summary>仅当 Integrations/PipeSystem 实际加载了奶管建筑时为 true（根目录 BodyFluid_PipeNetworks 分类始终存在，不能用来判断）。</summary>
    static readonly bool PipeSystemLoaded;

    static BuiltInPipeSystemToggle()
    {
        PipeSystemLoaded = DefDatabase<ThingDef>.GetNamedSilentFail("BodyFluid_MilkPipe") != null;
        CacheOriginalCategories();
        ApplyVisibility();
    }

    public static bool IsEnabled => BodyFluidSettings.enableBuiltInPipeSystem;

    public static bool IsPipeSystemLoaded => PipeSystemLoaded;

    static void CacheOriginalCategories()
    {
        if (_originalCategories.Count > 0) return;
        for (int i = 0; i < PipeDefNames.Length; i++)
        {
            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(PipeDefNames[i]);
            if (def?.designationCategory != null)
                _originalCategories[PipeDefNames[i]] = def.designationCategory;
        }
    }

    public static void ApplyVisibility()
    {
        if (!IsPipeSystemLoaded) return;
        CacheOriginalCategories();
        bool enabled = BodyFluidSettings.enableBuiltInPipeSystem;
        HashSet<DesignationCategoryDef> touched = new();
        for (int i = 0; i < PipeDefNames.Length; i++)
        {
            string name = PipeDefNames[i];
            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(name);
            if (def == null) continue;
            if (!_originalCategories.TryGetValue(name, out DesignationCategoryDef original) || original == null)
                continue;
            DesignationCategoryDef next = enabled ? original : null;
            if (def.designationCategory == next) continue;
            DesignationCategoryDef prev = def.designationCategory;
            def.designationCategory = next;
            if (prev != null) touched.Add(prev);
            if (next != null) touched.Add(next);
        }
        foreach (DesignationCategoryDef cat in touched)
            cat.ResolveReferences();
        if (MainButtonDefOf.Architect?.TabWindow is MainTabWindow_Architect arch)
            HarmonyLib.AccessTools.Method(typeof(MainTabWindow_Architect), "CacheDesPanels")?.Invoke(arch, null);
    }
}
