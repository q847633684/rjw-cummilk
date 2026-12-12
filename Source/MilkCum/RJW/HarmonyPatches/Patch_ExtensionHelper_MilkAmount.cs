using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MilkCum.Core;
using MilkCum.Milk.Helpers;
using rjw;
using rjw.Modules.Interactions;
using UnityEngine;
using Verse;

namespace MilkCum.RJW;

/// <summary>RJW 乳房 FluidMultiplier 乘入挤奶量；Fluid.consumable 可覆盖奶 Def（基因/异种优先）。</summary>
[HarmonyPatch]
public static class Patch_ExtensionHelper_MilkAmount
{
    [HarmonyPostfix]
    [HarmonyPatch(typeof(PawnMilkQueryExtensions), nameof(PawnMilkQueryExtensions.MilkAmount))]
    public static void MilkAmount_Postfix(Pawn pawn, ref float __result)
    {
        IEnumerable<ISexPartHediff> breasts = BreastsOf(pawn);
        if (breasts.EnumerableNullOrEmpty()) return;

        float multiplier = 0f;
        float rawSum = 0f;
        int n = 0;
        foreach (var b in breasts)
        {
            float m = b?.GetPartComp()?.FluidMultiplier ?? 0f;
            rawSum += m;
            multiplier += Mathf.Clamp(m, 0.1f, 3f);
            n++;
        }
        if (n <= 0) return;
        if (rawSum <= 0f)
            Alert_FluidMultiplier.Culprits.Add(pawn);
        else
            Alert_FluidMultiplier.Culprits.Remove(pawn);
        __result *= multiplier;
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(PawnMilkQueryExtensions), nameof(PawnMilkQueryExtensions.MilkDef))]
    public static bool MilkDef_Prefix(Pawn pawn, ref ThingDef __result)
    {
        if (ModsConfig.AnomalyActive && pawn.IsEntity && MilkCumDefOf.MilkCum_AlienMilk != null)
            return true;
        if (pawn.genes?.GenesListForReading.Any(x => x.Active && x.def.defName.StartsWith(Constants.MILK_TYPE_PREFIX)) == true)
            return true;

        __result = null;
        IEnumerable<ISexPartHediff> breasts = BreastsOf(pawn);
        if (breasts.EnumerableNullOrEmpty()) return true;

        foreach (ISexPartHediff breast in breasts)
        {
            if (breast.GetPartComp()?.Fluid?.consumable is ThingDef consumable && consumable.defName != "Milk")
            {
                __result = consumable;
                return false;
            }
        }
        return true;
    }

    static IEnumerable<ISexPartHediff> BreastsOf(Pawn pawn)
    {
        var breasts = pawn?.GetLewdParts()?.Breasts;
        if (breasts == null) yield break;
        foreach (var breast in breasts)
            if (breast?.SexPart != null) yield return breast.SexPart;
    }
}
