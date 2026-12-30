using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace BodyFluid.ACI;

[HarmonyPatch]
static class Patch_FamilyDaily
{
    static FieldInfo _cachedSocialTabOtherPawnField;

    static FieldInfo CachedSocialTabOtherPawnField =>
        _cachedSocialTabOtherPawnField ??= AccessTools.Field(
            AccessTools.Inner(typeof(SocialCardUtility), "CachedSocialTabEntry"), "otherPawn");

    [HarmonyPatch(typeof(InteractionWorker), nameof(InteractionWorker.Interacted))]
    [HarmonyPostfix]
    static void AfterInteraction(Pawn initiator, Pawn recipient)
        => FamilyDailyEventService.OnKinInteraction(initiator, recipient);

    [HarmonyPatch(typeof(IncidentWorker), nameof(IncidentWorker.TryExecute))]
    [HarmonyPostfix]
    static void CrisisPost(IncidentParms parms, IncidentWorker __instance, bool __result)
    {
        if (!__result || parms?.target is not Map map) return;
        string t = __instance?.def?.defName ?? "";
        if (t.Contains("Raid") || t.Contains("Fire") || t.Contains("Infestation"))
            FamilyDailyEventService.OnColonyCrisisEased(map);
    }

    [HarmonyPatch(typeof(SocialCardUtility), "GetPawnRowTooltip")]
    [HarmonyPostfix]
    static void TooltipAtmosphere(object entry, Pawn selPawnForSocialInfo, ref string __result)
    {
        if (selPawnForSocialInfo == null || entry == null) return;
        if (CachedSocialTabOtherPawnField?.GetValue(entry) is not Pawn other) return;
        string line = FamilyDailyThoughtHelper.AtmosphereLine(selPawnForSocialInfo, other);
        if (line.NullOrEmpty()) return;
        __result = string.IsNullOrEmpty(__result) ? line : __result + "\n" + line;
    }
}
