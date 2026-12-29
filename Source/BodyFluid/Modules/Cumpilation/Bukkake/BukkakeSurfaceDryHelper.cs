using System.Collections.Generic;
using System.Linq;
using Cumpilation.Gathering;
using RimWorld;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace Cumpilation.Bukkake;

/// <summary>覆精 DUR 表层湿光：只刷新湿润度，不减 Splash Severity（洗净才清）。</summary>
public static class BukkakeSurfaceDryHelper
{
    public static void NotifySplash(Pawn pawn, bool head, bool body, HediffDef splashDef)
    {
        if (pawn?.health?.hediffSet == null || splashDef == null) return;
        var (fluid, _) = BukkakeUtility.SplashToFluidAmount(splashDef, 1f, 1f);
        string controller = fluid?.defName == SplashCoatingWalkFilthHelper.GirlCumFluidDefName
            ? "Cumpilation_Hediff_GirlcumkakeController"
            : "Cumpilation_Hediff_BukkakeController";
        GetSurfaceWetComp(pawn, controller)?.MarkFresh(head, body);
    }

    /// <summary>洗澡、水槽或 DBH 卫生突升时：清除 DUR 表层、脚边渍，并卸掉身上可见溅层（成人；无水槽擦拭仍走渐进 Job）。</summary>
    public static void TryAdultFullBodyWashVisibleFluids(Pawn pawn, Building fluidSink = null)
    {
        TryClearDryingTopLayerOnBodyWash(pawn);
        if (fluidSink != null && !fluidSink.Destroyed && fluidSink.Spawned)
            ClearAdultVisibleSplashCoatingsToFluidSink(pawn, fluidSink);
        else
            ClearAdultVisibleSplashCoatings(pawn);
    }

    /// <summary>洗澡或清洗身体时清除正在风干的最上层精斑（仅成人；不减 Severity）。</summary>
    public static void TryClearDryingTopLayerOnBodyWash(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null) return;
        GetSurfaceWetComp(pawn, "Cumpilation_Hediff_BukkakeController")?.ClearDryingTopLayer();
        GetSurfaceWetComp(pawn, "Cumpilation_Hediff_GirlcumkakeController")?.ClearDryingTopLayer();
        SplashCoatingWalkFilthHelper.ClearGirlCumTrailOnBodyWash(pawn);
    }

    /// <summary>卸掉全部 Splash hediff（精液/奶/潮吹液等可见挂液），并回算控制器 Severity。</summary>
    public static void ClearAdultVisibleSplashCoatings(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null) return;
        List<Hediff> splashes = BukkakeUtility.SplashesOnPawn(pawn).ToList();
        for (int i = 0; i < splashes.Count; i++)
            pawn.health.RemoveHediff(splashes[i]);
        RecalculateCoverageControllers(pawn);
    }

    public static void ClearAdultVisibleSplashCoatingsToFluidSink(Pawn pawn, Building fluidSink)
    {
        if (pawn?.health?.hediffSet == null || fluidSink == null) return;
        List<Hediff> splashes = BukkakeUtility.SplashesOnPawn(pawn).ToList();
        if (splashes.Count == 0) return;

        float sewageTotal = 0f;
        CumpilationIntegration.CumProducerForNextSpawn = pawn;
        try
        {
            for (int i = 0; i < splashes.Count; i++)
            {
                Hediff splash = splashes[i];
                var (fluid, amount) = BukkakeUtility.SplashToFluidAmount(splash.def, splash.Severity, pawn.BodySize);
                if (fluid != null && amount > 0f)
                {
                    GatheringUtility.AddFluidToSink(fluid, amount, fluidSink);
                    sewageTotal += amount;
                }
                pawn.health.RemoveHediff(splash);
            }
        }
        finally
        {
            CumpilationIntegration.CumProducerForNextSpawn = null;
        }

        if (sewageTotal > 0f)
            BodyFluid.Compat.DubsBadHygieneCompat.TryPushSewageToBuilding(fluidSink, Mathf.Max(0.5f, sewageTotal));

        RecalculateCoverageControllers(pawn);
    }

    static void RecalculateCoverageControllers(Pawn pawn)
    {
        List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
        for (int i = 0; i < hediffs.Count; i++)
        {
            if (hediffs[i] is Hediff_CoverageController controller)
                controller.CalculateSeverity();
        }
    }

    static HediffComp_BukkakeSurfaceWet GetSurfaceWetComp(Pawn pawn, string controllerDefName)
    {
        var ctrl = pawn.health.hediffSet.GetFirstHediffOfDef(
            DefDatabase<HediffDef>.GetNamedSilentFail(controllerDefName));
        return ctrl?.TryGetComp<HediffComp_BukkakeSurfaceWet>();
    }
}