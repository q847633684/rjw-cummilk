using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>
/// 真菌风味制品腐败进度增速减半。挂私有 TickInterval，覆盖 Rare 与 Interval（背包/远行队同路径）。
/// 见 记忆库/逻辑.md §12.16。
/// </summary>
[HarmonyPatch]
public static class Patch_MilkFlavorRot
{
    static MethodBase TargetMethod()
        => AccessTools.Method(typeof(CompRottable), "TickInterval", new[] { typeof(int) });

    static bool Prepare() => TargetMethod() != null;

    [HarmonyPrefix]
    static void Prefix(CompRottable __instance, out float __state)
    {
        __state = __instance.RotProgress;
    }

    [HarmonyPostfix]
    static void Postfix(CompRottable __instance, float __state)
    {
        var show = __instance.parent?.TryGetComp<Comp_ShowProducer>();
        if (show?.flavorOrigin != MilkFlavorOrigin.Fungoid) return;
        float delta = __instance.RotProgress - __state;
        if (delta <= 0f) return;
        __instance.RotProgress = __state + delta * 0.5f;
    }
}
