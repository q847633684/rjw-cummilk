using System;
using Cumpilation.Gathering;
using Cumpilation.Leaking;
using HarmonyLib;
using RimWorld;
using rjw;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Fluids;

/// <summary>
/// 本 Mod 已合并 Cumpilation：为精液物品打产主(producer)，食用规则与奶制品一致。
/// 已移除收集桶；集液与排泄产出的产主即为性交方或排泄者本人。
/// </summary>
public static class CumpilationIntegration
{
    [ThreadStatic]
    internal static Pawn CumProducerForNextSpawn;

    public static void ApplyPatches(Harmony harmony)
    {
        // SpawnCum 为 private，仍用 AccessTools；同程序集公开方法可直接 typeof。
        var spawnCumExtract = AccessTools.Method(typeof(Recipe_ExtractCum), "SpawnCum");
        if (spawnCumExtract != null)
        {
            harmony.Patch(spawnCumExtract,
                prefix: new HarmonyMethod(typeof(CumpilationIntegration), nameof(ExtractCum_SpawnCum_Prefix)),
                finalizer: new HarmonyMethod(typeof(CumpilationIntegration), nameof(ClearCumProducer_Finalizer)));
        }

        var makeThing = AccessTools.Method(typeof(ThingMaker), nameof(ThingMaker.MakeThing), new[] { typeof(ThingDef), typeof(ThingDef) });
        if (makeThing != null)
            harmony.Patch(makeThing, postfix: new HarmonyMethod(typeof(CumpilationIntegration), nameof(ThingMaker_MakeThing_Postfix)));
        else
            Log.Warning("[BodyFluid] ThingMaker.MakeThing(ThingDef, ThingDef) not found; cum producer tags skipped.");

        harmony.Patch(
            AccessTools.Method(typeof(GatheringUtility), nameof(GatheringUtility.HandleFluidGatherer)),
            prefix: new HarmonyMethod(typeof(CumpilationIntegration), nameof(Gathering_HandleFluidGatherer_Prefix)),
            finalizer: new HarmonyMethod(typeof(CumpilationIntegration), nameof(ClearCumProducer_Finalizer)));
    }

    /// <summary>集液：产主为性交方。</summary>
    static void Gathering_HandleFluidGatherer_Prefix(SexProps props)
    {
        CumProducerForNextSpawn = props?.pawn;
    }

    static void ExtractCum_SpawnCum_Prefix(Pawn pawn)
    {
        CumProducerForNextSpawn = pawn;
    }

    /// <summary>异常也不残留产主污染下一件 MakeThing。</summary>
    static void ClearCumProducer_Finalizer(Exception __exception)
    {
        CumProducerForNextSpawn = null;
    }

    static void ThingMaker_MakeThing_Postfix(Thing __result)
    {
        if (__result == null || CumProducerForNextSpawn == null) return;
        var show = __result.TryGetComp<Comp_ShowProducer>();
        if (show != null)
        {
            show.producer = CumProducerForNextSpawn;
            show.producerKind = CumProducerForNextSpawn.kindDef;
        }
        var donor = __result.TryGetComp<Comp_DonorSemen>();
        if (donor != null)
        {
            donor.donor = CumProducerForNextSpawn;
            donor.donorKind = CumProducerForNextSpawn.kindDef;
            float vitality = BodyFluid.Lactation.GenitalStateSync.ComputeSpermVitality(CumProducerForNextSpawn);
            HediffDef prepDef = DefDatabase<HediffDef>.GetNamedSilentFail(Recipe_HighVitalitySemenPrep.HediffDefName);
            if (vitality > 0.001f && prepDef != null && CumProducerForNextSpawn.health?.hediffSet?.HasHediff(prepDef) == true)
                vitality = UnityEngine.Mathf.Clamp01(UnityEngine.Mathf.Max(vitality + 0.18f, 0.95f));
            donor.vitality = vitality;
            donor.filledAtTick = Find.TickManager?.TicksGame ?? -1;
        }
    }
}
