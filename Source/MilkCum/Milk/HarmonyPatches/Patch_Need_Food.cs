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

            // 泌乳额外：常驻 / Charge 净 / 池净 三行，合计=真实掉饿
            if (pawn.IsLactating())
            {
                FoodEnergyHelper.GetLactationHungerBreakdown(pawn,
                    out float resident, out float chargeNet, out float poolNet, out float reabsorb, out bool dualFull);
                float fillOnce = FoodEnergyHelper.GetFillCycleNutritionEstimate(pawn);
                string fillStr = fillOnce.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute);
                float total = Mathf.Max(0f, resident + chargeNet + poolNet - reabsorb);
                if (dualFull && total <= 1E-5f)
                    __result += "\n" + "MilkCum.FoodTipLactationCompactFull".Translate(fillStr);
                else
                {
                    if (resident > 1E-5f)
                        __result += "\n" + "MilkCum.FoodTipHungerResident".Translate(
                            resident.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute));
                    if (chargeNet > 1E-5f)
                        __result += "\n" + "MilkCum.FoodTipHungerCharge".Translate(
                            chargeNet.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute));
                    if (poolNet > 1E-5f)
                        __result += "\n" + "MilkCum.FoodTipHungerPool".Translate(
                            poolNet.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute));
                    if (reabsorb > 1E-5f)
                        __result += "\n" + "MilkCum.FoodTipLactationReabsorbShort".Translate(
                            reabsorb.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute));
                    if (total > 1E-5f)
                        __result += "\n" + "MilkCum.FoodTipHungerTotal".Translate(
                            total.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute),
                            fillStr);
                    else if (fillOnce > 1E-5f)
                        __result += "\n" + "MilkCum.FoodTipLactationCompactIdle".Translate(fillStr);
                }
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

/// <summary>泌乳连吃过滤：非药物、一次限 1 份的正餐/瓶装奶（单份营养≥0.45），且有胃扩容。</summary>
static class LactationMealIngest
{
    public static bool AllowsMultiMeal(Pawn ingester, ThingDef def, float singleFoodNutrition)
    {
        if (ingester?.needs?.food == null || def?.ingestible == null) return false;
        if (def.IsDrug) return false;
        if (def.ingestible.maxNumToIngestAtOnce != 1) return false;
        if (singleFoodNutrition < 0.45f) return false;
        var milkable = ingester.CompMilkCumMilkable();
        return milkable != null && milkable.LactationFoodMaxBonus > 1E-4f;
    }
}

/// <summary>找食物：突破 maxNumToIngestAtOnce=1，可抱走多份。</summary>
[HarmonyPatch(typeof(FoodUtility), nameof(FoodUtility.WillIngestStackCountOf))]
public static class FoodUtility_WillIngestStackCountOf_Patch
{
    [HarmonyPostfix]
    public static void Postfix(Pawn ingester, ThingDef def, float singleFoodNutrition, ref int __result)
    {
        if (!LactationMealIngest.AllowsMultiMeal(ingester, def, singleFoodNutrition)) return;
        int wanted = Mathf.FloorToInt(ingester.needs.food.NutritionWanted / singleFoodNutrition);
        __result = Mathf.Max(__result, Mathf.Clamp(wanted, 1, PoolModelConstants.LactationMaxMealsAtOnce));
    }
}

/// <summary>
/// 坐下结算：原版 IngestedCalculateAmounts 会再 Min(numTaken, maxNumToIngestAtOnce)，
/// 不补则抱走 2~3 份却只吃 1 份、余量扔桌上。
/// </summary>
[HarmonyPatch(typeof(Thing), "IngestedCalculateAmounts")]
public static class Thing_IngestedCalculateAmounts_Patch
{
    [HarmonyPostfix]
    public static void Postfix(Thing __instance, Pawn ingester, float nutritionWanted, ref int numTaken, ref float nutritionIngested)
    {
        if (__instance?.def == null) return;
        float single = __instance.def.ingestible?.CachedNutrition ?? 0f;
        if (!LactationMealIngest.AllowsMultiMeal(ingester, __instance.def, single)) return;
        int allowed = Mathf.Min(__instance.stackCount,
            Mathf.Clamp(Mathf.FloorToInt(nutritionWanted / single), 1, PoolModelConstants.LactationMaxMealsAtOnce));
        if (allowed <= numTaken) return;
        numTaken = allowed;
        nutritionIngested = numTaken * single;
    }
}
