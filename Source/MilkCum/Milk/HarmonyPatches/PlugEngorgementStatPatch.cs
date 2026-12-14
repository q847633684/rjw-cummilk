using System.Reflection;
using HarmonyLib;
using MilkCum.Milk.Helpers;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.HarmonyPatches;

/// <summary>塞子×胀奶：移动轻惩罚；舒适走心情（无独立 Comfort 人物 Stat）。</summary>
[HarmonyPatch]
public static class PlugEngorgementStatPatch
{
    static MethodBase TargetMethod()
        => AccessTools.Method(typeof(StatExtension), nameof(StatExtension.GetStatValue),
            new[] { typeof(Thing), typeof(StatDef), typeof(bool), typeof(int) });

    /// <summary>目标重载不存在（未来版本变动）时静默跳过补丁。</summary>
    static bool Prepare() => TargetMethod() != null;

    [HarmonyPostfix]
    public static void Postfix(Thing thing, StatDef stat, ref float __result)
    {
        if (stat != StatDefOf.MoveSpeed) return;
        if (thing is not Pawn pawn || !pawn.RaceProps.Humanlike) return;
        float off = PlugEngorgementHelper.GetMovingOffset(pawn);
        if (off == 0f) return;
        __result = Mathf.Max(0.1f, __result * (1f + off));
    }
}
