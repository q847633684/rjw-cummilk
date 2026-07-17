using System;
using System.Reflection;
using HarmonyLib;
using MilkCum.CattleConditioning;
using MilkCum.Core.Settings;
using MilkCum.Fluids.Shared.Comps;
using MilkCum.Integration;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Integration.Onahole;

/// <summary>
/// Optional compatibility for RimJobWorld Onahole Extension:
/// - keep Lactating charge synced after machine tick
/// - mark produced milk with producer metadata
/// - emit MC machine-milking social/history hook on stored human milk
/// </summary>
internal static class OnaholeMilkingCompat
{
    public static void ApplyIfPossible(HarmonyLib.Harmony harmony)
    {
        if (harmony == null || !ModIntegrationGates.OnaholeActive)
        {
            Log.Message("[MilkCum][OnaholeCompat] Skipped: Onahole mod not active.");
            return;
        }

        Type milkingCompType = AccessTools.TypeByName("RJW_Onahole.Hediffs.HediffComp_MilkingMachine");
        MethodInfo doEffects = AccessTools.Method(milkingCompType, "DoEffects");
        if (doEffects != null)
        {
            harmony.Patch(doEffects, postfix: new HarmonyMethod(typeof(OnaholeMilkingCompat), nameof(DoEffects_Postfix)));
            Log.Message("[MilkCum][OnaholeCompat] Patched HediffComp_MilkingMachine.DoEffects.");
        }
        else
        {
            Log.Warning("[MilkCum][OnaholeCompat] Target not found: HediffComp_MilkingMachine.DoEffects");
        }

        Type bedType = AccessTools.TypeByName("RJW_Onahole.Building_OnaholeBed");
        MethodInfo tryStore = AccessTools.Method(bedType, "TryStore", new[] { typeof(Thing) });
        if (tryStore != null)
        {
            harmony.Patch(tryStore, postfix: new HarmonyMethod(typeof(OnaholeMilkingCompat), nameof(TryStore_Postfix)));
            Log.Message("[MilkCum][OnaholeCompat] Patched Building_OnaholeBed.TryStore(Thing).");
        }
        else
        {
            Log.Warning("[MilkCum][OnaholeCompat] Target not found: Building_OnaholeBed.TryStore(Thing)");
        }
    }

    private static void DoEffects_Postfix(object __instance)
    {
        Pawn pawn = Traverse.Create(__instance).Property("Pawn").GetValue<Pawn>();
        if (pawn == null)
        {
            return;
        }

        pawn.LactatingHediffComp()?.SyncChargeFromPool();
    }

    private static void TryStore_Postfix(object __instance, Thing thing, bool __result)
    {
        if (!__result || thing == null)
        {
            return;
        }

        Pawn pawn = Traverse.Create(__instance).Property("Pawn").GetValue<Pawn>();
        if (pawn == null || !pawn.RaceProps.Humanlike)
        {
            return;
        }

        ThingDef milkDef = pawn.MilkDef();
        if (milkDef == null || thing.def != milkDef)
        {
            return;
        }

        CompShowProducer comp = thing.TryGetComp<CompShowProducer>();
        if (comp != null && comp.producer == null)
        {
            comp.producer = pawn;
            comp.producerKind = pawn.kindDef;
        }

        if (MilkCumSettings.cattleConditioningSystemEnabled && MilkCumSettings.cattleConditioningMachineMilkSocial)
        {
            // 池单位≈瓶数；Onahole 扣池在外部，此处按产出量推进畜化。
            CattleConditioningUtility.NotifyPoolDrained(pawn, Mathf.Max(1f, thing.stackCount));
            McHandMilkingSocial.NotifyAfterMachineMilking(null, pawn);
        }
    }
}
