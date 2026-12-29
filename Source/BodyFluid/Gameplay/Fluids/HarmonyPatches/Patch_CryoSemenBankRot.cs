using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Fluids;

/// <summary>冻精罐通电或余冷期间，格内样品不推进腐败。</summary>
[HarmonyPatch]
public static class Patch_CryoSemenBankRot
{
    static MethodBase TargetMethod()
        => AccessTools.Method(typeof(CompRottable), "TickInterval", new[] { typeof(int) });

    static bool Prepare() => TargetMethod() != null;

    [HarmonyPrefix]
    static bool Prefix(CompRottable __instance)
    {
        return !Building_CryoSemenBank.IsInActiveCryoBank(__instance.parent);
    }
}
