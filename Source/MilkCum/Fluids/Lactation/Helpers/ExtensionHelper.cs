using MilkCum.Core;
using MilkCum.Fluids.Lactation.Comps;
using RimWorld;
using Verse;

namespace MilkCum.Fluids.Lactation.Helpers;

/// <summary>
/// 仅保留非 Pawn 的扩展入口：CompEquallyMilkable（ThingWithComps）、Set（CompProperties_Milkable）。
/// 与 Pawn 相关扩展已拆到 PawnMilkStateExtensions、MilkPermissionExtensions、PawnMilkPoolExtensions，见 记忆库/design。
/// </summary>
public static class ExtensionHelper
{
    public static void Set(this CompProperties_Milkable comp, RaceMilkType value)
    {
        if (comp == null || value == null) return;
        // 不可挤或未配产物时 milkTypeDefName 常为 null；勿用 GetNamed(..., errorOnFail:true)
        ThingDef milkDef = null;
        if (!string.IsNullOrEmpty(value.milkTypeDefName))
            milkDef = DefDatabase<ThingDef>.GetNamedSilentFail(value.milkTypeDefName);
        milkDef ??= DefDatabase<ThingDef>.GetNamedSilentFail("Milk") ?? MilkCumDefOf.EM_HumanMilk;
        if (milkDef != null)
            comp.milkDef = milkDef;
        comp.milkIntervalDays = 1;
        comp.milkFemaleOnly = false;
    }

    /// <summary>
    /// 取得乳池 Comp。仅当种族已有 <see cref="CompProperties_Milkable"/> 时才惰性补建；
    /// 禁止向无 Milkable 的 Pawn 强塞 Comp（进图全员注入曾与原生硬崩同窗，见 记忆库/docs/报错修复记录）。
    /// 补建走 <see cref="MilkCum.Harmony.ThingWithComps_Patch.EnsureSingleEqualMilkableComp"/>，避免未 Initialize 的双 Comp。
    /// </summary>
    public static CompEquallyMilkable CompEquallyMilkable(this ThingWithComps thing)
    {
        if (thing is not Pawn pawn) return null;
        CompEquallyMilkable comp = pawn.TryGetComp<CompEquallyMilkable>();
        if (comp != null) return comp;

        CompProperties_Milkable props = pawn.def?.GetCompProperties<CompProperties_Milkable>();
        if (props == null) return null;

        props.compClass = typeof(CompEquallyMilkable);
        MilkCum.Harmony.ThingWithComps_Patch.EnsureSingleEqualMilkableComp(pawn, props);
        return pawn.TryGetComp<CompEquallyMilkable>();
    }
}

