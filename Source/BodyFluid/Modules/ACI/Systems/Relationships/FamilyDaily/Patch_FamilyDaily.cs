using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace BodyFluid.ACI.Systems.Relationships.FamilyDaily;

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

    [HarmonyPatch(typeof(Thing), nameof(Thing.Ingested))]
    [HarmonyPostfix]
    static void MealTogether(Thing __instance, Pawn ingester)
    {
        if (ingester?.Map == null || __instance?.def?.IsNutritionGivingIngestible != true) return;
        foreach (Pawn p in ingester.Map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer))
        {
            if (p == null || p == ingester || p.CurJob?.def != JobDefOf.Ingest) continue;
            if (!ingester.Position.InHorDistOf(p.Position, 4f)) continue;
            if (FamilyDailyUtility.Qualifies(ingester, p))
                FamilyDailyEventService.OnSharedMeal(ingester, p);
        }
    }

    [HarmonyPatch(typeof(JobDriver), nameof(JobDriver.EndJobWith))]
    [HarmonyPostfix]
    static void JobEnded(JobDriver __instance, JobCondition condition)
    {
        if (condition != JobCondition.Succeeded) return;
        Pawn worker = __instance.pawn;
        Job job = __instance.job;
        if (worker == null || job == null) return;
        if (job.def != JobDefOf.TendPatient && job.def != JobDefOf.Rescue) return;
        if (job.targetA.Thing is Pawn patient)
        {
            FamilyDailyEventService.OnCareComplete(worker, patient);
            FamilyDailyEventService.OnWoundedNearby(worker, patient);
        }
    }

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