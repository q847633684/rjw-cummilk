using System;
using HarmonyLib;
using RimWorld;
using Verse;

namespace MilkCum.Milk.HarmonyPatches;

/// <summary>
/// 仅兜底本程序集 StatWorker 的 ShouldShowFor 异常，避免信息卡崩溃。
/// 不再全局 Prefix「req.Pawn==null → false」——那会把武器/建筑/物品信息卡上的 Stat 整表抹掉（审查 3.1）。
/// 见 记忆库/要点.md。
/// </summary>
[HarmonyPatch(typeof(StatWorker))]
[HarmonyPatch(nameof(StatWorker.ShouldShowFor))]
public static class StatWorker_ShouldShowFor_Patch
{
    [HarmonyFinalizer]
    public static Exception Finalizer(StatWorker __instance, Exception __exception, ref bool __result)
    {
        if (__exception == null) return null;
        // 只吞本 Mod 自己的 StatWorker，不掩盖原版/其他 Mod
        if (__instance != null && __instance.GetType().Assembly == typeof(StatWorker_ShouldShowFor_Patch).Assembly)
        {
            __result = false;
            return null;
        }
        return __exception;
    }
}
