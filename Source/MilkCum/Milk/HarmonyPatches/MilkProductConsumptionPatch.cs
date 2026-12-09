using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.HarmonyPatches;

/// <summary>
/// 强制进食再校验：在 TryMakePreToilReservations 返回 false，勿在 Notify_Starting 里 EndCurrentJob（复审 N2）。
/// 1.7 已无 WorkGiver_Ingest，食用限制只挂在 JobDriver_Ingest。
/// </summary>
public static class JobDriver_Ingest_MilkProductCheck
{
    static MethodBase GetTargetMethod()
    {
        var t = typeof(JobDriver_Ingest);
        return AccessTools.Method(t, "TryMakePreToilReservations")
            ?? AccessTools.Method(t, nameof(JobDriver.TryMakePreToilReservations));
    }

    public static void ApplyOptionalPatches(HarmonyLib.Harmony harmony)
    {
        var target = GetTargetMethod();
        if (target == null)
        {
            // 回退：MakeNewToils 末尾加 FailOn（仍避免 StartJob 内 EndCurrentJob）
            var makeToils = AccessTools.Method(typeof(JobDriver_Ingest), "MakeNewToils");
            if (makeToils == null)
            {
                Log.Warning("[MilkCum] JobDriver_Ingest reservation/toils not found; milk product ingest re-check skipped.");
                return;
            }
            harmony.Patch(makeToils, postfix: new HarmonyLib.HarmonyMethod(
                typeof(JobDriver_Ingest_MilkProductCheck), nameof(MakeNewToils_Postfix)));
            return;
        }
        harmony.Patch(target, postfix: new HarmonyLib.HarmonyMethod(
            typeof(JobDriver_Ingest_MilkProductCheck), nameof(TryMakePreToilReservations_Postfix)));
    }

    static void TryMakePreToilReservations_Postfix(JobDriver __instance, bool errorOnFailed, ref bool __result)
    {
        if (!__result || __instance?.pawn == null || __instance.job == null) return;
        Thing food = __instance.job.GetTarget(TargetIndex.A).Thing;
        if (food == null) return;
        if (__instance.pawn.CanConsumeMilkProduct(food)) return;
        __result = false;
    }

    static void MakeNewToils_Postfix(JobDriver __instance, ref IEnumerable<Toil> __result)
    {
        if (__instance?.pawn == null || __result == null) return;
        Pawn pawn = __instance.pawn;
        Job job = __instance.job;
        __result = WrapWithFailOn(__result, pawn, job);
    }

    static IEnumerable<Toil> WrapWithFailOn(IEnumerable<Toil> toils, Pawn pawn, Job job)
    {
        foreach (Toil toil in toils)
        {
            if (toil != null)
            {
                toil.FailOn(() =>
                {
                    Thing food = job?.GetTarget(TargetIndex.A).Thing;
                    return food != null && !pawn.CanConsumeMilkProduct(food);
                });
            }
            yield return toil;
        }
    }
}

/// <summary>7.5：食用者吃完带产主的奶/精液制品后，若食用者是产主的伴侣，给产主轻微正面记忆。</summary>
[HarmonyPatch(typeof(ThingComp), nameof(ThingComp.PostIngested))]
public static class Patch_PostIngested_PartnerAteMyProduct
{
    [HarmonyPostfix]
    static void Postfix(ThingComp __instance, Pawn ingester)
    {
        if (ingester == null || __instance?.parent == null) return;
        var comp = __instance.parent.TryGetComp<CompShowProducer>();
        if (comp?.producer == null || comp.producer == ingester) return;
        if (!comp.producer.relations?.DirectRelationExists(PawnRelationDefOf.Lover, ingester) ?? true) return;
        comp.producer.needs?.mood?.thoughts?.memories?.TryGainMemory(EMDefOf.EM_PartnerAteMyProduct);
    }
}
