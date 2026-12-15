using System;
using HarmonyLib;
using MilkCum.Core;
using Verse;

namespace MilkCum.ACI;

/// <summary>ACI Harmony 显式注册（仅 Biotech 时由 PatchBootstrap 调用）。</summary>
public static class AciPatchBootstrap
{
    public static void Apply(Harmony harmony, Type[] asmTypes = null)
    {
        if (harmony == null) return;
        Type[] types = asmTypes ?? PatchBootstrap.GetAssemblyTypes(typeof(AciPatchBootstrap).Assembly);
        PatchBootstrap.ApplyNamespaceBounded(harmony, types,
            ns => ns == "MilkCum.ACI" || ns.StartsWith("MilkCum.ACI."));
        MilkCumLog.DevMessage("[MilkCum] ACI Harmony patches applied.");
    }
}
