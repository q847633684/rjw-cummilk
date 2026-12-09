using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;
using System.Reflection;

namespace Cumpilation.Gathering
{
    [HarmonyPatch(typeof(JobDriver), nameof(JobDriver.Cleanup))]
    public class Patch_JobDriverCleaning_TrySpawnItem
    {
        /// <summary>仅在清理成功完成时刷收集物；征召/打断勿刷。</summary>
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
            float chance = 1.0f / gDef.filthNecessaryForOneUnit;

            if (Rand.Chance(chance))
            {
                var result = ThingMaker.MakeThing(gDef.thingDef);
                result.stackCount = 1;
                GenPlace.TryPlaceThing(result, __instance.pawn.PositionHeld, __instance.pawn.Map, ThingPlaceMode.Direct, out _);
            }
        }
    }
}
