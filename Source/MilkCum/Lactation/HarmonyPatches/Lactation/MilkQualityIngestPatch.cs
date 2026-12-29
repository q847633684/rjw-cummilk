using HarmonyLib;
using MilkCum.Core;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;
using MilkCum.Compat;
using MilkCum.Milk.SiblingBond;

namespace MilkCum.Milk.HarmonyPatches;

/// <summary>食用低质/优质奶心情 + Ideology 人奶饮膳戒律。</summary>
[HarmonyPatch(typeof(Thing), nameof(Thing.Ingested))]
public static class MilkQualityIngestPatch
{
    [HarmonyPostfix]
    public static void Postfix(Thing __instance, Pawn ingester)
    {
        if (ingester == null || __instance == null) return;
        IdeoCompat.NotifyIngestedHumanMilkProduct(ingester, __instance);
        IdeoCompat.NotifyMilkProductProvided(ingester, __instance);
        MilkQualityHelper.ApplyIngestThoughtsFromThing(ingester, __instance);
        S16FoodIngestHelper.NotifyIngested(ingester, __instance);
        SiblingBondIngestGate.NotifyIngested(__instance, ingester);
        DubsBadHygieneCompat.RestoreThirstFromMilkIngest(ingester, __instance);
    }
}
