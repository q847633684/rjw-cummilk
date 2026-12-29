using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using BodyFluid.Core;
using RimWorld;
using rjw;
using UnityEngine;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>在 RJW 乳房行悬停（HediffComp_SexPart.CompTipStringExtra）后追加奶池块，保证「人类乳房」等 RJW 乳房 hediff 悬停时一定显示储量/流速。</summary>
[HarmonyPatch(typeof(HediffComp_SexPart), "get_CompTipStringExtra")]
public static class Patch_HediffComp_SexPart_CompTipStringExtra
{
    [HarmonyPostfix]
    public static void Postfix(HediffComp_SexPart __instance, ref string __result)
    {
        if (__instance?.parent == null) return;
        if (__instance.Def.genitalFamily != GenitalFamily.Breasts) return;
        Hediff parent = __instance.parent;
        if (parent?.pawn == null) return;
        try
        {
            Pawn pawn = parent.pawn;
            if (pawn.Comp_BodyFluidMilkable() == null || !pawn.IsLactating()) return;
            string poolKey = pawn.GetPoolKeyForBreastHediff(parent);
            if (string.IsNullOrEmpty(poolKey)) return;
            var entries = pawn.GetPoolEntriesForBreastHediff(parent);
            if (entries.Count == 0) return;
            string sectionLabel = parent.LabelCap;
            string block = BreastPoolTooltipHelper.BuildBreastPairBlock(sectionLabel, entries, poolKey, pawn);
            if (!string.IsNullOrEmpty(block))
                __result = (__result ?? "") + "\n" + block;
        }
        catch (Exception ex)
        {
            Log.Warning($"[BodyFluid] HediffComp_SexPart CompTipStringExtra breast pool append: {ex.Message}");
        }
    }
}

