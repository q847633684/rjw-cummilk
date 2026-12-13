using HarmonyLib;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Data;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;

namespace MilkCum.Milk.HarmonyPatches;

/// <summary>双库：AddedNutritionPerDay 非 virtual；CanActivate 用合计营养。</summary>
[HarmonyPatch]
public static class Patch_LactatingDualStore
{
    [HarmonyPostfix]
    [HarmonyPatch(typeof(HediffComp_Lactating), nameof(HediffComp_Lactating.AddedNutritionPerDay))]
    public static void AddedNutritionPerDay_Postfix(HediffComp_Lactating __instance, ref float __result)
    {
        if (__instance is not HediffComp_MilkCumLactating lact) return;
        __result = LactatingAddedNutrition.ComputeEffective(lact, __result);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(HediffComp_Chargeable), nameof(HediffComp_Chargeable.CanActivate), MethodType.Getter)]
    public static void CanActivate_Postfix(HediffComp_Chargeable __instance, ref bool __result)
    {
        if (__instance is not HediffComp_MilkCumLactating lact) return;
        var milk = lact.Pawn?.CompMilkCumMilkable();
        if (milk == null) return;
        if (!milk.HasSuckleSource())
        {
            __result = false;
            return;
        }
        float min = lact.Props?.minChargeToActivate ?? 0.248f;
        __result = milk.TotalNutrition() + DualMilkStoreMath.Epsilon >= min;
    }
}
