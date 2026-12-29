using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using BodyFluid.Core;
using RimWorld;
using rjw;
using UnityEngine;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>
/// 禁用原版 CompMilkable.Active，并将 Gathered 重定向到 Comp_BodyFluidMilkable。
/// RimWorld 1.7：Active 在 CompMilkable 上 override；Gathered 只声明在 CompHasGatherableBodyResource。
/// 不走 PatchAll（属性/继承槽易成 null）；由 ApplyPatches 手动挂接。
/// </summary>
public static class Patch_CompMilkable
{
    public static void ApplyPatches(Harmony harmony)
    {
        if (harmony == null) return;
        try
        {
            // 1.7：CompMilkable override Active；先挂子类，再兜底基类虚属性
            var active = AccessTools.PropertyGetter(typeof(CompMilkable), "Active")
                ?? AccessTools.PropertyGetter(typeof(CompHasGatherableBodyResource), "Active");
            if (active != null)
            {
                harmony.Patch(active,
                    prefix: new HarmonyMethod(typeof(Patch_CompMilkable), nameof(Get_Active_Prefix)) { priority = Priority.First });
            }
            else
                Log.Warning("[BodyFluid] CompMilkable.Active getter not found; skip Active patch.");

            // 1.7：Gathered 仅在 CompHasGatherableBodyResource；勿对 CompMilkable 取继承槽
            var gathered = AccessTools.Method(typeof(CompHasGatherableBodyResource), nameof(CompHasGatherableBodyResource.Gathered), new[] { typeof(Pawn) });
            if (gathered != null)
            {
                harmony.Patch(gathered,
                    prefix: new HarmonyMethod(typeof(Patch_CompMilkable), nameof(Gathered_Prefix)) { priority = Priority.First });
            }
            else
                Log.Warning("[BodyFluid] CompHasGatherableBodyResource.Gathered not found; skip Gathered redirect.");
        }
        catch (Exception ex)
        {
            Log.Error($"[BodyFluid] Patch_CompMilkable.ApplyPatches failed: {ex.Message}");
        }
    }

    public static bool Get_Active_Prefix(CompHasGatherableBodyResource __instance, ref bool __result)
    {
        // 仅压掉原版 CompMilkable 本类；本模 Comp_BodyFluidMilkable 与其它模组自定义子类放行
        if (__instance.GetType() == typeof(CompMilkable))
        {
            __result = false;
            return false;
        }
        return true;
    }

    /// <summary>
    /// Comp_BodyFluidMilkable.Gathered 为 new 隐藏：月经 UI LactateSelf 等经 CompMilkable 引用调用时会打到基类。
    /// </summary>
    public static bool Gathered_Prefix(CompHasGatherableBodyResource __instance, Pawn doer)
    {
        if (__instance is Comp_BodyFluidMilkable eq && !eq.UseVanillaAnimalTrack)
        {
            eq.Gathered(doer);
            return false;
        }
        return true;
    }
}

