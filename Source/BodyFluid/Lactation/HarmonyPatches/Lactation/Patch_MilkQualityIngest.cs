using HarmonyLib;
using BodyFluid.ACI;
using BodyFluid.Bond;
using BodyFluid.Compat;
using BodyFluid.Fluids;
using BodyFluid.Gear;
using RimWorld;
using Verse;

namespace BodyFluid.Lactation;

/// <summary>Thing.Ingested 唯一 Hub：奶质/饮膳戒律、同胞共食与 ACI 家族共餐。</summary>
[HarmonyPatch(typeof(Thing), nameof(Thing.Ingested))]
public static class Patch_MilkQualityIngest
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

        if (ingester.Map == null || __instance.def?.IsNutritionGivingIngestible != true) return;

        if (SiblingBondUtility.TryGetAdultSiblingPartner(ingester, out Pawn partner)
            && partner.Spawned && partner.Map == ingester.Map
            && (partner.CurJob?.def == JobDefOf.Ingest || ingester.Position.InHorDistOf(partner.Position, 3.5f)))
        {
            SiblingBondMealHelper.OnAteWithPartner(ingester, partner);
        }

        if (ModsConfig.BiotechActive)
        {
            foreach (Pawn p in ingester.Map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer))
            {
                if (p == null || p == ingester || p.CurJob?.def != JobDefOf.Ingest) continue;
                if (!ingester.Position.InHorDistOf(p.Position, 4f)) continue;
                if (FamilyDailyUtility.Qualifies(ingester, p))
                    FamilyDailyEventService.OnSharedMeal(ingester, p);
            }
        }
    }
}
