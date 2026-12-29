using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Fluids;

/// <summary>工单勾了特殊体液时，按营养折算选料；未勾选则走原版。</summary>
[HarmonyPatch(typeof(WorkGiver_DoBill), "TryFindBestBillIngredientsInSet")]
public static class WorkGiver_DoBill_FluidRecipe_Patch
{
    public static bool Prefix(List<Thing> availableThings, Bill bill, List<ThingCount> chosen, IntVec3 rootCell, bool alreadySorted, List<IngredientCount> missingIngredients, ref bool __result)
    {
        if (!FluidRecipeExtender.AllowsSpecialFluidUse(bill)) return true;
        __result = FluidRecipeExtender.TrySelectIngredients(availableThings, bill, chosen, rootCell, missingIngredients);
        return false;
    }
}

/// <summary>新建工单按设置决定是否默认勾选人乳、精液、潮吹液。读档工单不走这个构造。</summary>
[HarmonyPatch(typeof(Bill), MethodType.Constructor, typeof(RecipeDef), typeof(Precept_ThingStyle))]
public static class Bill_FluidRecipeDefaults_Patch
{
    public static void Postfix(Bill __instance)
    {
        FluidRecipeExtender.ApplyNewBillDefaults(__instance);
    }
}

/// <summary>总开关关闭或配方在黑名单时，特殊体液不能再被这张工单选用。</summary>
[HarmonyPatch(typeof(Bill), nameof(Bill.IsFixedOrAllowedIngredient), typeof(Thing))]
public static class Bill_IsFixedOrAllowedIngredient_FluidRecipe_Patch
{
    public static void Postfix(Bill __instance, Thing thing, ref bool __result)
    {
        if (!__result || thing?.def == null) return;
        if (FluidRecipeExtender.BlocksSpecialFluid(__instance?.recipe, thing.def))
            __result = false;
    }
}

/// <summary>与 Thing 过载同一闸门，挡住工单界面按 ThingDef 判断的特殊体液。</summary>
[HarmonyPatch(typeof(Bill), nameof(Bill.IsFixedOrAllowedIngredient), typeof(ThingDef))]
public static class Bill_IsFixedOrAllowedIngredientDef_FluidRecipe_Patch
{
    public static void Postfix(Bill __instance, ThingDef def, ref bool __result)
    {
        if (!__result || def == null) return;
        if (FluidRecipeExtender.BlocksSpecialFluid(__instance?.recipe, def))
            __result = false;
    }
}

/// <summary>合堆裁掉原料后，把扩展料理用过的体液写回名单，避免名称以外的饮食判定丢掉人乳。</summary>
[HarmonyPatch(typeof(CompIngredients), nameof(CompIngredients.PreAbsorbStack))]
public static class CompIngredients_FluidMealMerge_Patch
{
    public static void Postfix(CompIngredients __instance)
    {
        FluidRecipeExtender.RestoreMealFluidsAfterMerge(__instance);
    }
}
