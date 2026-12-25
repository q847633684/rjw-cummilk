using System;
using Cumpilation.Common;
using HarmonyLib;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using rjw;
using Verse;

namespace MilkCum.Milk.HarmonyPatches;

/// <summary>
/// Hides RJW's native breast / genital / anus SexPart Hediff stickers on the health tab when replaced by
/// real MilkCum breast leaf parts or active Comp_PawnAnatomy fine anatomy nodes.
/// Callers needing the underlying visibility state must guard with <see cref="SuppressHide"/>.
/// </summary>
[HarmonyPatch(typeof(Hediff), nameof(Hediff.Visible), MethodType.Getter)]
public static class Patch_HideNativeSexPartHediff
{
    [ThreadStatic]
    internal static bool SuppressHide;

    public static void Postfix(Hediff __instance, ref bool __result)
    {
        if (!__result || SuppressHide) return;
        if (__instance is not ISexPartHediff || __instance.pawn == null) return;

        if (MilkCumSettings.hideNativeBreastHediff
            && PartUtility.IsBreasts(__instance)
            && __instance.pawn.HasRealBreastLeafParts())
        {
            __result = false;
            return;
        }

        if (MilkCumSettings.hideNativeGenitalHediff
            && __instance.pawn.RaceProps?.Humanlike == true
            && __instance.pawn.IsAdult()
            && (Genital_Helper.is_penis(__instance)
                || Genital_Helper.is_vagina(__instance)
                || Genital_Helper.is_anus(__instance))
            && __instance.pawn.GetAnatomyComp()?.HasActiveNodes == true)
        {
            __result = false;
        }
    }
}
