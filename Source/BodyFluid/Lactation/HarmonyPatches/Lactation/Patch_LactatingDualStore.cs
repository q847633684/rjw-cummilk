using HarmonyLib;
using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>双库：AddedNutritionPerDay 非 virtual；CanActivate 用合计营养。</summary>
[HarmonyPatch]
public static class Patch_LactatingDualStore
{
    [HarmonyPostfix]
    [HarmonyPatch(typeof(HediffComp_Lactating), nameof(HediffComp_Lactating.AddedNutritionPerDay))]
    public static void AddedNutritionPerDay_Postfix(HediffComp_Lactating __instance, ref float __result)
    {
        if (__instance is not HediffComp_BodyFluidLactating lact) return;
        __result = LactatingAddedNutrition.ComputeEffective(lact, __result);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(HediffComp_Chargeable), nameof(HediffComp_Chargeable.CanActivate), MethodType.Getter)]
    public static void CanActivate_Postfix(HediffComp_Chargeable __instance, ref bool __result)
    {
        if (__instance is not HediffComp_BodyFluidLactating lact) return;
        var milk = lact.Pawn?.Comp_BodyFluidMilkable();
        if (milk == null || milk.UseVanillaAnimalTrack) return;
        if (!milk.HasSuckleSource())
        {
            __result = false;
            return;
        }
        float baseMin = lact.Props?.minChargeToActivate ?? 0.248f;
        float poolMaxNut = DualMilkStoreMath.ComputePoolNutrition(milk.maxFullness, MilkNutrition.PerPoolUnit(lact.Pawn), milk.IsNonFoodMilk());
        float min = DualMilkStoreMath.ComputeDynamicSuckleMinNutrition(baseMin, poolMaxNut);
        __result = milk.TotalNutrition() + DualMilkStoreMath.Epsilon >= min;
    }
}
