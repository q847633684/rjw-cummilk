using System.Collections.Generic;
using Cumpilation.Leaking;
using Cumpilation.Reactions;
using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Core;

/// <summary>
/// 启动期单次遍历 DefDatabase&lt;ThingDef&gt;.AllDefs，合并原独立全表扫描：
/// Comp_BodyFluidMilkableInjector（经 ApplyToDef）、AddComp(SealCum)、ThingDefsDeflate(bucket/clean)、SightBlockerCache。
/// 任意相关静态构造函数先触发时均只执行一次。
/// </summary>
[StaticConstructorOnStartup]
public static class StartupThingDefScan
{
    private static bool _scanned;

    static StartupThingDefScan()
    {
        EnsureScanned();
    }

    public static void EnsureScanned()
    {
        if (_scanned) return;
        _scanned = true;

        using var _ = StartupProfiler.Scope(nameof(StartupThingDefScan));
        ThingDef defaultMilkDef = DefDatabase<ThingDef>.GetNamedSilentFail("Milk") ?? ThingDefOf.MealSimple;
        foreach (ThingDef def in DefDatabase<ThingDef>.AllDefs)
        {
            if (def == null) continue;

            if (def.race != null)
            {
                Comp_BodyFluidMilkableInjector.ApplyToDef(def, defaultMilkDef);
                if (def.race.Humanlike && def.thingClass != typeof(Corpse))
                    AddComp.ApplyToDef(def);
            }

            if (def.comps != null && def.comps.Count > 0)
                ThingDefsDeflate.CollectDef(def);

            if (def.modExtensions != null && def.modExtensions.Count > 0)
            {
                SightBlockerCache.CollectDef(def);
                ApparelVisualStyleRegistry.CollectDef(def);
            }
        }
    }
}
