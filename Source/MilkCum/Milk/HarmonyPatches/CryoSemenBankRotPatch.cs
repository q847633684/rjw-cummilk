using System.Reflection;
using HarmonyLib;
using MilkCum.Milk.Buildings;
using RimWorld;
using Verse;

namespace MilkCum.Milk.HarmonyPatches;

/// <summary>冻精罐通电或余冷期间，格内样品腐败速率为 0。</summary>
[HarmonyPatch]
public static class CryoSemenBankRotPatch
{
    static MethodBase TargetMethod()
        => AccessTools.Method(typeof(CompRottable), "RotRateAtTemperature");

    static bool Prepare() => TargetMethod() != null;

    [HarmonyPostfix]
    static void Postfix(CompRottable __instance, ref float __result)
    {
        if (__result <= 0f) return;
        if (Building_CryoSemenBank.IsInActiveCryoBank(__instance.parent))
            __result = 0f;
    }
}
