using System.Collections.Generic;
using BodyFluid.Core;
using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>
/// BUG-02：启动期向所有种族 ThingDef.comps 注入 CompProperties_BodyFluidMilkable，
/// 替代运行期 pawn.AllComps.Add 绕过组件生命周期（Initialize/PostSpawnSetup）的做法。
/// 原 Patch_ThingWithComps（全局 InitializeComps 补丁）与 PawnBodyUtilExtensions 的
/// 运行期兜底已一并移除；谁可挤奶仍由 IsMilkable()/namesToProducts 等既有开关决定。
/// </summary>
public static class CompBodyFluidMilkableInjector
{
    public static void Apply()
    {
        using var _ = StartupProfiler.Scope(nameof(CompBodyFluidMilkableInjector));
        ThingDef defaultMilkDef = DefDatabase<ThingDef>.GetNamedSilentFail("Milk") ?? ThingDefOf.MealSimple;
        foreach (ThingDef race in DefDatabase<ThingDef>.AllDefs)
        {
            if (race?.race == null) continue;
            ApplyToDef(race, defaultMilkDef);
        }
    }

    internal static void ApplyToDef(ThingDef race, ThingDef defaultMilkDef)
    {
        CompProperties_Milkable existing = null;
        if (race.comps != null)
        {
            for (int i = 0; i < race.comps.Count; i++)
            {
                if (race.comps[i] is CompProperties_Milkable milkable)
                {
                    existing = milkable;
                    break;
                }
            }
        }
        if (race.race.Humanlike)
            EnsurePawnAnatomyComp(race);

        if (existing != null)
        {
            // 保底：其它 Mod 在补丁窗口外构造的 props 也统一 compClass（与 CompProperties_Milkable_Patch 一致）。
            if (existing.compClass != typeof(CompBodyFluidMilkable))
                existing.compClass = typeof(CompBodyFluidMilkable);
            return;
        }
        race.comps ??= new List<CompProperties>();
        race.comps.Add(new CompProperties_Milkable
        {
            compClass = typeof(CompBodyFluidMilkable),
            milkDef = defaultMilkDef,
            milkAmount = 1,
            milkIntervalDays = 1,
            milkFemaleOnly = !race.race.Humanlike
        });
    }

    static void EnsurePawnAnatomyComp(ThingDef race)
    {
        race.comps ??= new List<CompProperties>();
        for (int i = 0; i < race.comps.Count; i++)
        {
            if (race.comps[i] is CompProperties_PawnAnatomy)
                return;
        }
        race.comps.Add(new CompProperties_PawnAnatomy());
    }
}
