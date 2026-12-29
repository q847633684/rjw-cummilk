using HarmonyLib;
using BodyFluid.ACI.Systems.Ideology;
using BodyFluid.Core;
using RimWorld;
using System.Collections.Generic;
using Verse;
using UnityEngine;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Gear;

namespace BodyFluid.Bond;

[HarmonyPatch]
static class Patch_SiblingBondExpansion
{
    [HarmonyPatch(typeof(GenRecipe), nameof(GenRecipe.MakeRecipeProducts))]
    [HarmonyPostfix]
    static IEnumerable<Thing> RecipeProducts(IEnumerable<Thing> __result, Pawn worker)
    {
        if (__result == null) yield break;
        foreach (Thing t in __result)
        {
            if (worker != null && t?.def?.IsNutritionGivingIngestible == true)
                SiblingBondMealHelper.OnMealProduced(worker, t);
            yield return t;
        }
    }

    [HarmonyPatch(typeof(Thing), nameof(Thing.Ingested))]
    [HarmonyPostfix]
    static void AfterIngest(Thing __instance, Pawn ingester)
    {
        if (ingester?.Map == null || __instance?.def?.IsNutritionGivingIngestible != true) return;
        if (!SiblingBondUtility.TryGetAdultSiblingPartner(ingester, out Pawn partner)) return;
        if (!partner.Spawned || partner.Map != ingester.Map) return;
        if (partner.CurJob?.def == JobDefOf.Ingest || ingester.Position.InHorDistOf(partner.Position, 3.5f))
            SiblingBondMealHelper.OnAteWithPartner(ingester, partner);
    }

    [HarmonyPatch(typeof(InteractionWorker_RomanceAttempt), "RandomSelectionWeight")]
    [HarmonyPostfix]
    static void ClosedCircleRomance(Pawn initiator, Pawn recipient, ref float __result)
    {
        if (__result <= 0f) return;
        float f1 = SiblingBondIdeologyHelper.OutsiderMarriageRomanceFactor(initiator, recipient);
        float f2 = SiblingBondIdeologyHelper.OutsiderMarriageRomanceFactor(recipient, initiator);
        __result *= Mathf.Min(f1, f2);
    }

    [HarmonyPatch(typeof(WorkGiver_Tend), nameof(WorkGiver_Tend.HasJobOnThing))]
    [HarmonyPostfix]
    static void ExclusiveMedical(Pawn pawn, Thing t, ref bool __result)
    {
        if (!__result || pawn == null || t is not Pawn patient || pawn == patient) return;
        if (!SiblingExclusivityHelper.IsOutsiderBlocked(patient, pawn, SiblingExclusivityHelper.BlockContext.Medical))
            return;
        __result = false;
    }

    [HarmonyPatch(typeof(WorkGiver_FeedPatient), nameof(WorkGiver_FeedPatient.HasJobOnThing))]
    [HarmonyPostfix]
    static void SickFeedBlock(Pawn pawn, Thing t, ref bool __result)
    {
        if (!__result || pawn == null || t is not Pawn patient || pawn == patient) return;
        if (!patient.InBed()) return;
        float mood = patient.needs?.mood?.CurLevelPercentage ?? 1f;
        if (mood > 0.38f) return;
        if (!SiblingExclusivityHelper.IsOutsiderBlocked(patient, pawn, SiblingExclusivityHelper.BlockContext.IngestFluid))
            return;
        __result = false;
    }

    [HarmonyPatch(typeof(InteractionWorker_Insult), "RandomSelectionWeight")]
    [HarmonyPostfix]
    static void InsultBetweenSiblings(Pawn initiator, Pawn recipient, ref float __result)
    {
        if (__result <= 0f) return;
        __result *= SiblingBondAdultExtrasHelper.InsultChanceMultiplier(initiator, recipient);
    }

    [HarmonyPatch(typeof(Pawn), nameof(Pawn.ExitMap))]
    [HarmonyPrefix]
    static void PartnerExitMap_Prefix(Pawn __instance, out Map __state)
    {
        __state = __instance?.Map;
    }

    [HarmonyPatch(typeof(Pawn), nameof(Pawn.ExitMap))]
    [HarmonyPostfix]
    static void PartnerExitMap(Pawn __instance, Map __state)
    {
        if (__instance == null || __instance.Dead || __state == null) return;
        if (!SiblingBondUtility.TryGetAdultSiblingPartner(__instance, out Pawn partner)) return;
        if (!partner.Spawned || partner.Map != __state || partner.Destroyed) return;
        if (!SiblingBondState.IsContractActive(__instance, partner)) return;
        partner.needs?.mood?.thoughts?.memories?.TryGainMemory(BodyFluidDefOf.BodyFluid_SiblingPartnerLeaving, __instance);
        Messages.Message("BodyFluid.SiblingBond.PartnerLeaving".Translate(partner.LabelShort, __instance.LabelShort),
            partner, MessageTypeDefOf.NegativeEvent);
    }

    [HarmonyPatch(typeof(CompArt), nameof(CompArt.JustCreatedBy))]
    [HarmonyPostfix]
    static void ArtCreated(Pawn pawn, CompArt __instance)
    {
        if (pawn == null || __instance == null) return;
        if (!SiblingBondUtility.TryGetAdultSiblingPartner(pawn, out Pawn partner)) return;
        if (!SiblingBondEnvironmentHelper.SameRoom(pawn, partner)) return;
        pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(BodyFluidDefOf.BodyFluid_SiblingArtBond, partner);
        if (__instance.Active && __instance.CanShowArt && Rand.Chance(0.45f) && !__instance.Title.NullOrEmpty())
            __instance.Title = "BodyFluid.SiblingBond.ArtTitleSuffix".Translate(__instance.Title);
    }

    [HarmonyPatch(typeof(Need_Rest), nameof(Need_Rest.TickResting))]
    [HarmonyPrefix]
    static void CoSleepRestBoost(Pawn ___pawn, ref float restEffectiveness)
    {
        if (___pawn == null || restEffectiveness <= 0f) return;
        restEffectiveness *= SiblingBondEnvironmentHelper.CoSleepRestMultiplier(___pawn);
    }

}