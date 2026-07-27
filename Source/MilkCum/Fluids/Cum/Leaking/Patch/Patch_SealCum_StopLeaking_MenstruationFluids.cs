using System;
using HarmonyLib;
using MilkCum.Fluids.Cum.Common;
using MilkCum.Fluids.Cum.Leaking;
using Verse;

namespace MilkCum.Fluids.Cum.Leaking.Patch;

/// <summary>
/// 月经周期模组中子宫内 <c>RJW_Menstruation.Cum</c> 的自然衰减：密封时不应按泄漏系数衰减。
/// 不使用 HarmonyPatch 特性声明目标类型，以免 MilkCum.dll 对 RJW_Menstruation 产生编译期 typeref；由 ApplyIfPossible 在运行时解析后再打补丁。
/// </summary>
internal static class Patch_SealCum_StopLeaking_MenstruationFluids
{
    internal static void ApplyIfPossible(HarmonyLib.Harmony harmony)
    {
        try
        {
            RjwMenstruationCoreReflection.TryResolve();
            var cumType = RjwMenstruationCoreReflection.CumType ?? AccessTools.TypeByName("RJW_Menstruation.Cum");
            if (cumType == null) return;
            var m = AccessTools.Method(cumType, "DismishNatural");
            if (m == null) return;
            harmony.Patch(m, prefix: new HarmonyMethod(typeof(Patch_SealCum_StopLeaking_MenstruationFluids), nameof(PrefixDismishNatural)));
        }
        catch (Exception ex)
        {
            Log.Warning($"[MilkCum] Menstruation seal cum patch skipped: {ex.Message}");
        }
    }

    public static bool PrefixDismishNatural(object __instance, ref float leakfactor, object comp, float antisperm = 0f)
    {
        var instPawn = RjwMenstruationCoreReflection.GetCumPawn(__instance);
        if (instPawn == null)
            return true;

        Comp_SealCum seal = instPawn.TryGetComp<Comp_SealCum>();
        if (seal != null && seal.IsSealed())
        {
            ModLog.Debug("seal stopped leaking");
            leakfactor = 0f;
            return true;
        }

        ModLog.Debug("seal did not stop leaking");
        return true;
    }
}
