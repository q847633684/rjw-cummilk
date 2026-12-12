using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using MilkCum.Milk.World;
using RimWorld;
using rjw;
using UnityEngine;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.HarmonyPatches;
[HarmonyPatch(typeof(Need_Food))]
public static class Need_Food_Patch
{
    /// <summary>
    /// 饱食度悬停：原版饥饿倍率段（若尚未有）+ 泌乳 CurLevel 额外扣除（与 NeedInterval 补丁同口径）。
    /// </summary>
    [HarmonyPostfix]
    [HarmonyPatch(nameof(Need_Food.GetTipString))]
    public static void GetTipString_PostFix(Need_Food __instance, ref string __result)
    {
        try
        {
            if (__instance?.pawn is not Pawn pawn || !pawn.IsMilkable()) return;
            if (pawn.health?.hediffSet == null || pawn.needs?.food == null) return;

            string hungerLabel = Lang.HungerRate;
            bool alreadyHasHungerBlock = !string.IsNullOrEmpty(__result) && !string.IsNullOrEmpty(hungerLabel) && __result.Contains(hungerLabel);
            if (!alreadyHasHungerBlock)
            {
                __result += "\n" + hungerLabel + ": ";
                HungerCategory curCategory = pawn.needs.food.CurCategory;
                if (curCategory != HungerCategory.Fed)
                {
                    __result += "\n   -" + curCategory.Label() + ": x" + HungerLevelUtility.HungerMultiplier(curCategory).ToStringPercent();
                }
                foreach (Hediff hediff in pawn.health.hediffSet.hediffs)
                {
                    HediffStage curStage = hediff?.CurStage;
                    if (curStage == null) { continue; }
                    if (curStage.hungerRateFactor != 1f)
                    {
                        __result += "\n   -" + hediff.LabelCap + ": x" + hediff.CurStage.hungerRateFactor.ToStringPercent();
                    }
                    if (curStage.hungerRateFactorOffset != 0f)
                    {
                        if (curStage.hungerRateFactorOffset > 0f)
                            __result += "\n   -" + hediff.LabelCap + ": +" + hediff.CurStage.hungerRateFactorOffset.ToStringByStyle(ToStringStyle.PercentZero);
                        else
                            __result += "\n   -" + hediff.LabelCap + ": " + hediff.CurStage.hungerRateFactorOffset.ToStringByStyle(ToStringStyle.PercentZero);
                    }
                }
                __result += "\n" + "StatsReport_FinalValue".Translate() + " " + (pawn.health.hediffSet.GetHungerRateFactor() * HungerLevelUtility.HungerMultiplier(pawn.needs.food.CurCategory)).ToStringPercent();
            }

            // 泌乳额外：一行说清（瞬时/池满 + 灌满约计；有回缩再附带）
            if (pawn.IsLactating())
            {
                float applied = FoodEnergyHelper.GetAppliedLactationExtraNutritionPerDay(pawn, out _, out bool poolFull);
                float fillOnce = FoodEnergyHelper.GetFillCycleNutritionEstimate(pawn);
                string fillStr = fillOnce.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute);
                var milkable = pawn.CompMilkCumMilkable();
                float reabsorbed = milkable != null
                    ? milkable.GetReabsorbedNutritionPerDay() * FoodEnergyHelper.LactationExtraNutritionBasisFactor()
                    : 0f;
                if (poolFull)
                    __result += "\n" + "MilkCum.FoodTipLactationCompactFull".Translate(fillStr);
                else if (applied > 1E-5f)
                    __result += "\n" + "MilkCum.FoodTipLactationCompactFilling".Translate(
                        applied.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute),
                        fillStr);
                else if (fillOnce > 1E-5f)
                    __result += "\n" + "MilkCum.FoodTipLactationCompactIdle".Translate(fillStr);
                if (reabsorbed > 1E-5f)
                    __result += " · " + "MilkCum.FoodTipLactationReabsorbShort".Translate(
                        reabsorbed.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute));
            }
        }
        catch (Exception ex)
        {
            Log.Warning($"[MilkCum] Need_Food.GetTipString postfix: {ex.Message}");
        }
    }
}

