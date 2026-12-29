using System;
using HarmonyLib;
using BodyFluid.Core;
using Verse;

namespace BodyFluid.ACI;

/// <summary>ACI Harmony 显式注册（仅 Biotech 时由 PatchBootstrap 调用）。</summary>
public static class AciPatchBootstrap
{
    public static void Apply(Harmony harmony, Type[] asmTypes = null)
    {
        if (harmony == null) return;
        Type[] types = asmTypes ?? PatchBootstrap.GetAssemblyTypes(typeof(AciPatchBootstrap).Assembly);
        PatchBootstrap.ApplyNamespaceBounded(harmony, types,
            ns => ns == "BodyFluid.ACI" || ns.StartsWith("BodyFluid.ACI."));
        BodyFluidLog.DevMessage("[BodyFluid] ACI Harmony patches applied.");
    }
}
