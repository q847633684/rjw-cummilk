using HarmonyLib;
using Verse;

namespace Cumpilation.Bukkake.Visuals;

[HarmonyPatch(typeof(Hediff_CoverageController), nameof(Hediff_CoverageController.CalculateSeverity))]
static class Patch_CoverageController_CalculateSeverity_BukkakeVisuals
{
    static void Postfix(Hediff_CoverageController __instance)
    {
        if (__instance?.pawn != null)
            BukkakeTierCache.Refresh(__instance.pawn, __instance);
    }
}

[HarmonyPatch(typeof(Hediff), nameof(Hediff.PostRemoved))]
static class Patch_Hediff_PostRemoved_BukkakeVisuals
{
    static void Postfix(Hediff __instance)
    {
        if (__instance?.pawn == null || __instance.def == null) return;
        if (__instance is Hediff_CoverageController ctrl)
        {
            BukkakeTierCache.Remove(__instance.pawn, ctrl.def);
            return;
        }

        var ctrlProp = __instance.def.CompProps<HediffCompProperties_SpawnOrAdjustControllerHediff>();
        if (ctrlProp?.controller == null) return;

        Hediff matched = __instance.pawn.health?.hediffSet?.GetFirstHediffOfDef(ctrlProp.controller);
        if (matched is Hediff_CoverageController parentCtrl)
            BukkakeTierCache.Refresh(__instance.pawn, parentCtrl);
        else
            BukkakeTierCache.Remove(__instance.pawn, ctrlProp.controller);
    }
}

[HarmonyPatch(typeof(Verse.Profile.MemoryUtility), nameof(Verse.Profile.MemoryUtility.ClearAllMapsAndWorld))]
static class Patch_BukkakeVisuals_ClearCacheOnReset
{
    static void Postfix() => BukkakeTierCache.Clear();
}