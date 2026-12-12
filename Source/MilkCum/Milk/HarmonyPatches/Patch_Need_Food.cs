using System;
using HarmonyLib;
using MilkCum.Milk.Helpers;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.HarmonyPatches;

[HarmonyPatch(typeof(Need_Food))]
public static class Need_Food_Patch
{
    /// <summary>
    /// 饱食度悬停：原版饥饿倍率段（若尚未有）+ 泌乳实测额外扣除（与 UpdateMilkPools 结算同口径）。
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

            var milkable = pawn.CompMilkCumMilkable();
            float stomachBonus = milkable?.LactationFoodMaxBonus ?? 0f;
            if (stomachBonus > 1E-4f)
            {
                __result += "\n" + "MilkCum.FoodTipLactationStomachBonus".Translate(
                    stomachBonus.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute));
            }

            // 泌乳额外：读池步进实测日速率（与实扣 1:1）
            if (pawn.IsLactating())
            {
                float applied = FoodEnergyHelper.GetAppliedLactationExtraNutritionPerDay(pawn, out _, out bool poolFull);
                float fillOnce = FoodEnergyHelper.GetFillCycleNutritionEstimate(pawn);
                string fillStr = fillOnce.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute);
                float reabsorbed = milkable?.GetReabsorbedNutritionPerDay() ?? 0f;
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

    /// <summary>泌乳期胃容量按乳房基础可容纳营养动态扩容（O(1) 读缓存）。</summary>
    [HarmonyPostfix]
    [HarmonyPatch(nameof(Need_Food.MaxLevel), MethodType.Getter)]
    public static void MaxLevel_Postfix(Need_Food __instance, ref float __result)
    {
        if (__instance?.pawn is not Pawn pawn) return;
        var milkable = pawn.CompMilkCumMilkable();
        if (milkable == null || milkable.LactationFoodMaxBonus <= 1E-4f) return;
        __result += milkable.LactationFoodMaxBonus;
    }

    /// <summary>扩容后饥饿线钳到绝对值锚点，避免 MaxLevel 抬高后百分比饥饿线过晚触发。</summary>
    [HarmonyPostfix]
    [HarmonyPatch(nameof(Need_Food.PercentageThreshHungry), MethodType.Getter)]
    public static void PercentageThreshHungry_Postfix(Need_Food __instance, ref float __result)
    {
        if (__instance?.pawn is not Pawn pawn) return;
        var milkable = pawn.CompMilkCumMilkable();
        if (milkable == null || milkable.LactationFoodMaxBonus <= 1E-4f) return;
        __result = Mathf.Min(__result, PoolModelConstants.LactationHungryAbsoluteThreshold / Mathf.Max(0.01f, __instance.MaxLevel));
    }

    /// <summary>扩容后极度饥饿线锚 0.15/MaxLevel，保证永远低于饥饿线（避免 MaxLevel&gt;4 时 8% 饥饿 &lt; 10% 极度饥饿倒挂）。</summary>
    [HarmonyPostfix]
    [HarmonyPatch(nameof(Need_Food.PercentageThreshUrgentlyHungry), MethodType.Getter)]
    public static void PercentageThreshUrgentlyHungry_Postfix(Need_Food __instance, ref float __result)
    {
        if (__instance?.pawn is not Pawn pawn) return;
        var milkable = pawn.CompMilkCumMilkable();
        if (milkable == null || milkable.LactationFoodMaxBonus <= 1E-4f) return;
        __result = Mathf.Min(__result, PoolModelConstants.EmergencyHungerTriggerLevel / Mathf.Max(0.01f, __instance.MaxLevel));
    }
}

/// <summary>泌乳扩容时突破原版熟食 maxNumToIngestAtOnce=1，单次可连吃多份填胃（不含酒/药/零食）。</summary>
[HarmonyPatch(typeof(FoodUtility), nameof(FoodUtility.WillIngestStackCountOf))]
public static class FoodUtility_WillIngestStackCountOf_Patch
{
    [HarmonyPostfix]
    public static void Postfix(Pawn ingester, ThingDef def, float singleFoodNutrition, ref int __result)
    {
        if (ingester?.needs?.food == null || def?.ingestible == null) return;
        // 仅正餐/瓶装奶：排除药物与酒水；原版限制一次 1 份且单份营养够一顿
        if (def.IsDrug) return;
        if (def.ingestible.maxNumToIngestAtOnce != 1) return;
        if (singleFoodNutrition < 0.45f) return;
        var milkable = ingester.CompMilkCumMilkable();
        if (milkable == null || milkable.LactationFoodMaxBonus <= 1E-4f) return;
        int wanted = Mathf.FloorToInt(ingester.needs.food.NutritionWanted / singleFoodNutrition);
        __result = Mathf.Max(__result, Mathf.Clamp(wanted, 1, PoolModelConstants.LactationMaxMealsAtOnce));
    }
}
