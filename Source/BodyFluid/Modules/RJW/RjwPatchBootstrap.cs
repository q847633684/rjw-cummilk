using System;
using System.Linq;
using HarmonyLib;
using BodyFluid.Core;
using Verse;

namespace BodyFluid.RJW;

/// <summary>RJW 补丁显式注册（主 Harmony）；无 StaticConstructor 自挂。</summary>
public static class RjwPatchBootstrap
{
    public static void Apply(Harmony harmony, Type[] asmTypes = null)
    {
        if (harmony == null) return;
        if (AccessTools.TypeByName("SexFluidDef") == null)
        {
            Log.Warning("[BodyFluid] RJW version too old, aborting RJW patches.");
            return;
        }

        Type[] types = asmTypes ?? PatchBootstrap.GetAssemblyTypes(typeof(RjwPatchBootstrap).Assembly);
        BodyFluidLog.DevMessage("[BodyFluid] RJW Loaded, Patching...");
        int before = Prefs.DevMode ? CountPatched(harmony) : 0;
        PatchBootstrap.ApplyNamespaceBounded(harmony, types,
            ns => ns == "BodyFluid.RJW" || ns.StartsWith("BodyFluid.RJW."));
        // rjwex 目录在 RJW/RjwEx，命名空间例外为 rjwex（Def 兼容）；若有 [HarmonyPatch] 一并挂
        PatchBootstrap.ApplyNamespaceBounded(harmony, types,
            ns => ns == "BodyFluid.Gear" || ns.StartsWith("BodyFluid.Gear."));
        if (Prefs.DevMode)
            BodyFluidLog.DevMessage($"[BodyFluid] RJW patches applied (harmony methods now {CountPatched(harmony)}, was {before}).");
    }

    static int CountPatched(Harmony harmony)
    {
        try { return harmony.GetPatchedMethods()?.Count() ?? 0; }
        catch { return 0; }
    }
}
