using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.HarmonyPatches;

/// <summary>
/// RJW Holokey 默认没有右键「收进随身物品栏」菜单，导致无法把掉落的钥匙交由持钥人随身携带。
/// 补上 TakeInventory 选项（无论是否征召均可直接右键收进背包）。
/// </summary>
[HarmonyPatch(typeof(ThingWithComps), nameof(ThingWithComps.GetFloatMenuOptions))]
public static class Patch_HolokeyPickup
{
    public static IEnumerable<FloatMenuOption> Postfix(
        IEnumerable<FloatMenuOption> __result,
        ThingWithComps __instance,
        Pawn selPawn)
    {
        foreach (FloatMenuOption opt in __result)
            yield return opt;

        if (__instance == null || !__instance.Spawned || __instance.def?.defName != "Holokey")
            yield break;
        if (selPawn == null || selPawn.Faction != Faction.OfPlayer || selPawn.inventory == null)
            yield break;
        if (!selPawn.CanReach(__instance, PathEndMode.ClosestTouch, Danger.Deadly))
            yield break;
        if (!selPawn.CanReserve(__instance))
            yield break;

        yield return new FloatMenuOption("MilkCum.Holokey.PickUp".Translate(), () =>
        {
            Job job = JobMaker.MakeJob(JobDefOf.TakeInventory, __instance);
            job.count = 1;
            selPawn.jobs?.TryTakeOrderedJob(job, JobTag.Misc);
        });
    }
}
