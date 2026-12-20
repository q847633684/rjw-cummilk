using HarmonyLib;
using rjw;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cumpilation.Gathering;

[HarmonyPatch(typeof(SexUtility), nameof(SexUtility.SatisfyPersonal))] // Actual on orgasm method
public static class Patch_SatisfyPersonal_FillFluidGatherers
{
    [ThreadStatic]
    internal static bool SuppressFillFluidGatherers;

    public static void Postfix(SexProps props)
    {
        if (SuppressFillFluidGatherers) return;
        GatheringUtility.FillFluidGatherers(props);
    }
}
