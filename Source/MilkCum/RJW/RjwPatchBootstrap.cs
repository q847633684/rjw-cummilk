using System;
using System.Linq;
using HarmonyLib;
using MilkCum.Core;
using Verse;

namespace MilkCum.RJW;

/// <summary>RJW 补丁显式注册（主 Harmony）；无 StaticConstructor 自挂。</summary>
public static class RjwPatchBootstrap
{
    public static void Apply(Harmony harmony)
    {
        if (harmony == null) return;
        if (AccessTools.TypeByName("SexFluidDef") == null)
        {
            Log.Warning("[Equal Milking]: RJW version too old, aborting RJW patches.");
            return;
        }

        Log.Message("[Equal Milking]: RJW Loaded, Patching...");
        int before = CountPatched(harmony);
        PatchBootstrap.ApplyNamespaceBounded(harmony, typeof(RjwPatchBootstrap).Assembly,
            ns => ns == "MilkCum.RJW" || ns.StartsWith("MilkCum.RJW."));
        // rjwex 目录在 RJW/RjwEx，命名空间例外为 rjwex（Def 兼容）；若有 [HarmonyPatch] 一并挂
        PatchBootstrap.ApplyNamespaceBounded(harmony, typeof(RjwPatchBootstrap).Assembly,
            ns => ns == "rjwex" || ns.StartsWith("rjwex."));
        Log.Message($"[Equal Milking]: RJW patches applied (harmony methods now {CountPatched(harmony)}, was {before}).");
    }

    static int CountPatched(Harmony harmony)
    {
        try { return harmony.GetPatchedMethods()?.Count() ?? 0; }
        catch { return 0; }
    }
}
