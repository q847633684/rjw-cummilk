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

/// <summary>泌乳灌满期间按 ExtraNutritionPerDay 施加额外饥饿；basis 控制倍率(150=1:1)。统一使用 comp.ExtraNutritionPerDay() 避免与 HediffComp 逻辑分叉。池满时 ExtraNutritionPerDay 已为 0，此处再按当前 Fullness 做一次满池判断，避免执行顺序导致多扣。回缩吸收：满池回缩时 GetReabsorbedNutritionPerDay &gt; 0，本补丁按同样 basis 将吸收量加回饱食度。设计原则 6：仅 Postfix 追加，不替换原版 NeedInterval 主逻辑。</summary>
[HarmonyPatch(typeof(Need_Food))]
[HarmonyPatch(nameof(Need_Food.NeedInterval))]
public static class Need_Food_LactatingNutrition_Patch
{
    /// <summary>Need_Food.NeedInterval 的调用间隔（tick），用于将每日流速折算为每间隔的饱食度变化。</summary>
    private const int NeedTicksInterval = 150;

    [HarmonyPostfix]
    public static void Postfix(Need_Food __instance)
    {
        Pawn pawn = __instance.pawn;
        if (pawn?.health?.hediffSet == null) return;
        if (pawn.LactatingHediffComp() == null) return;
        var milkable = pawn.CompEquallyMilkable();
        if (milkable == null) return;
        float factor = FoodEnergyHelper.LactationExtraNutritionBasisFactor();
        // 与饥饿条 Tooltip 同一数据源
        float appliedPerDay = FoodEnergyHelper.GetAppliedLactationExtraNutritionPerDay(pawn, out _, out _);
        if (appliedPerDay > 0f)
        {
            float extraFall = appliedPerDay * (NeedTicksInterval / 60000f);
            __instance.CurLevel = Mathf.Max(0f, __instance.CurLevel - extraFall);
        }
        // 回缩吸收：满池回缩时未溢出部分折算为营养，加回饱食度
        float reabsorbedPerDay = milkable.GetReabsorbedNutritionPerDay();
        if (reabsorbedPerDay > 0f)
        {
            float reabsorbedPerInterval = reabsorbedPerDay * factor * (NeedTicksInterval / 60000f);
            __instance.CurLevel = Mathf.Min(__instance.MaxLevel, __instance.CurLevel + reabsorbedPerInterval);
        }
    }
}

