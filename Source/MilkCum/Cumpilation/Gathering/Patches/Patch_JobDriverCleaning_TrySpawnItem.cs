using System.Reflection;
using HarmonyLib;
using MilkCum.Milk.HarmonyPatches;
using RimWorld;
using Verse;
using Verse.AI;

namespace Cumpilation.Gathering;

[HarmonyPatch(typeof(JobDriver), nameof(JobDriver.Cleanup))]
public class Patch_JobDriverCleaning_TrySpawnItem
{
    /// <summary>清理成功时按概率刷收集物；有 FilthProducerRegistry 记录则盖产主。</summary>
    public static void Postfix(JobDriver __instance, JobCondition condition)
    {
        if (!Settings.EnableFluidGatheringWhileCleaning) return;
        if (condition != JobCondition.Succeeded) return;
        if (__instance is not JobDriver_CleanFilth cleanJob) return;

        var property = cleanJob.GetType().GetProperty("Filth", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.IgnoreCase);
        if (property == null) return;
        if (property.GetValue(cleanJob, null) is not Filth filth) return;

        var gDef = GatheringUtility.LookupGatheringDef(filth.def);
        if (gDef == null || gDef.filthNecessaryForOneUnit <= 0) return;
        if (!Rand.Chance(1.0f / gDef.filthNecessaryForOneUnit)) return;

        // 清污完成时 Filth 可能已 Despawn；用 MapHeld/PositionHeld + 清扫者地图兜底。
        Map map = filth.MapHeld ?? __instance.pawn?.Map;
        IntVec3 cell = filth.PositionHeld;
        Pawn producer = map != null
            ? FilthProducerRegistry.GetAndRemove(map, cell, filth.def)
            : null;

        CumpilationIntegration.CumProducerForNextSpawn = producer;
        try
        {
            Thing result = ThingMaker.MakeThing(gDef.thingDef);
            result.stackCount = 1;
            GenPlace.TryPlaceThing(result, __instance.pawn.PositionHeld, __instance.pawn.Map, ThingPlaceMode.Direct, out _);
        }
        finally
        {
            CumpilationIntegration.CumProducerForNextSpawn = null;
        }
    }
}
