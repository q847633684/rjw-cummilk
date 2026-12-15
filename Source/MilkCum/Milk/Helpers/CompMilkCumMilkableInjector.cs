using System.Collections.Generic;
using System.Linq;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using RimWorld;
using Verse;

namespace MilkCum.Milk.Helpers;

/// <summary>
/// BUG-02：启动期向所有种族 ThingDef.comps 注入 CompProperties_MilkCumMilkable，
/// 替代运行期 pawn.AllComps.Add 绕过组件生命周期（Initialize/PostSpawnSetup）的做法。
/// 原 Patch_ThingWithComps（全局 InitializeComps 补丁）与 PawnBodyUtilExtensions 的
/// 运行期兜底已一并移除；谁可挤奶仍由 IsMilkable()/namesToProducts 等既有开关决定。
/// </summary>
[StaticConstructorOnStartup]
public static class CompMilkCumMilkableInjector
{
    static CompMilkCumMilkableInjector()
    {
        // 首次随 StartupThingDefScan 单次全表扫描执行；并在 PostLoadLong 再补一次，覆盖其它 Mod 后续注入的情况（幂等）。
        EventHelper.OnPostLoadLong += Apply;
        StartupThingDefScan.EnsureScanned();
    }

    public static void Apply()
    {
        ThingDef defaultMilkDef = DefDatabase<ThingDef>.GetNamedSilentFail("Milk") ?? ThingDefOf.MealSimple;
        foreach (ThingDef race in DefDatabase<ThingDef>.AllDefs)
        {
            if (race?.race == null) continue;
            ApplyToDef(race, defaultMilkDef);
        }
    }

    internal static void ApplyToDef(ThingDef race, ThingDef defaultMilkDef)
    {
        CompProperties_Milkable existing = race.comps?.OfType<CompProperties_Milkable>().FirstOrDefault();
        if (existing != null)
        {
            // 保底：其它 Mod 在补丁窗口外构造的 props 也统一 compClass（与 CompProperties_Milkable_Patch 一致）。
            if (existing.compClass != typeof(CompMilkCumMilkable))
                existing.compClass = typeof(CompMilkCumMilkable);
            return;
        }
        race.comps ??= new List<CompProperties>();
        race.comps.Add(new CompProperties_Milkable
        {
            compClass = typeof(CompMilkCumMilkable),
            milkDef = defaultMilkDef,
            milkAmount = 1,
            milkIntervalDays = 1,
            milkFemaleOnly = false
        });
    }
}
