using System.Reflection;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Gear;
using HarmonyLib;
using RimWorld;
using Verse;

namespace BodyFluid.Lactation;

/// <summary>
/// Unified CompRottable.TickInterval patch:
/// - Freezes rot while stored in an active cryo semen bank.
/// - Halves rot speed for fungoid-origin milk products.
/// </summary>
[HarmonyPatch]
public static class Patch_CompRottable_Unified
{
    static MethodBase TargetMethod()
        => AccessTools.Method(typeof(CompRottable), "TickInterval", new[] { typeof(int) });

    static bool Prepare() => TargetMethod() != null;

    [HarmonyPrefix]
    static bool Prefix(CompRottable __instance, out float __state)
    {
        if (Building_CryoSemenBank.IsInActiveCryoBank(__instance.parent))
        {
            __state = -1f;
            return false;
        }
        __state = __instance.RotProgress;
        return true;
    }

    [HarmonyPostfix]
    static void Postfix(CompRottable __instance, float __state)
    {
        if (__state < 0f) return;
        var show = __instance.parent?.TryGetComp<Comp_ShowProducer>();
        if (show?.flavorOrigin != MilkFlavorOrigin.Fungoid) return;
        float delta = __instance.RotProgress - __state;
        if (delta <= 0f) return;
        __instance.RotProgress = __state + delta * 0.5f;
    }
}
