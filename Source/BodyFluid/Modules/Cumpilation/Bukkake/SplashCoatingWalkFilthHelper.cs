using Cumpilation.Gathering;
using Cumpilation.Leaking;
using Settings = Cumpilation.Settings;
using RimWorld;
using rjw;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace Cumpilation.Bukkake;

/// <summary>体表覆液走路留渍：与精液覆层同一套（污物、吸收内裤、洗浴清挂渍层）；本文件 tick 仅挂潮吹液。</summary>
public static class SplashCoatingWalkFilthHelper
{
    internal const string GirlCumFluidDefName = "GirlCum";
    const float CoatSeverityThreshold = 0.25f;
    const float DripPerCellFactor = 0.11f;
    const float TrailRefreshCoatFactor = 0.9f;
    const float TrailSpendPerCell = 0.14f;

    static SexFluidDef _girlCumFluid;

    static SexFluidDef GirlCumFluid =>
        _girlCumFluid ??= DefDatabase<SexFluidDef>.GetNamedSilentFail(GirlCumFluidDefName);

    public static void TickGirlCum(Pawn pawn, Comp_BodyFluidMilkable milk)
    {
        if (!CanRunWalkFilth(pawn)) return;

        float coat = SumSplashSeverityForFluid(pawn, GirlCumFluidDefName);
        if (coat >= CoatSeverityThreshold)
            milk.girlCumCoatTrail01 = Mathf.Max(milk.girlCumCoatTrail01, Mathf.Clamp01(coat) * TrailRefreshCoatFactor);

        if (milk.girlCumCoatTrail01 < CoatSeverityThreshold * 0.65f) return;
        if (!IsWalking(pawn)) return;

        IntVec3 cell = pawn.Position;
        if (cell == milk.lastGirlCumCoatWalkCell) return;
        milk.lastGirlCumCoatWalkCell = cell;

        var fluid = GirlCumFluid;
        if (fluid?.filth == null) return;

        float intensity = Mathf.Clamp01(milk.girlCumCoatTrail01);
        float fluidAmount = 2.5f * DripPerCellFactor * intensity;
        fluidAmount = ApparelFluidHelper.AbsorbGenitalLeakAmount(pawn, fluidAmount);
        if (fluidAmount <= 1e-5f) return;

        DepositFluidFilth(pawn, fluid, fluidAmount);
        milk.girlCumCoatTrail01 = Mathf.Max(0f, milk.girlCumCoatTrail01 - TrailSpendPerCell);
    }

    /// <summary>洗浴 / 清洗身体：清脚底挂渍层（不减 Splash Severity，同精液 DUR 表层）。</summary>
    public static void ClearGirlCumTrailOnBodyWash(Pawn pawn)
    {
        if (pawn == null) return;
        var milk = pawn.Comp_BodyFluidMilkable();
        if (milk == null) return;
        milk.girlCumCoatTrail01 = 0f;
        milk.lastGirlCumCoatWalkCell = IntVec3.Invalid;
    }

    static bool CanRunWalkFilth(Pawn pawn)
    {
        if (pawn == null || !pawn.Spawned || pawn.Map == null) return false;
        if (!Settings.EnableBukkake) return false;
        if (!Leaking.Settings.EnableFilthGeneration) return false;
        return true;
    }

    static bool IsWalking(Pawn pawn)
    {
        var pather = pawn.pather;
        return pather != null && pather.Moving;
    }

    static float SumSplashSeverityForFluid(Pawn pawn, string fluidDefName)
    {
        float sum = 0f;
        foreach (var h in BukkakeUtility.SplashesOnPawn(pawn))
        {
            if (h == null) continue;
            var (fluid, _) = BukkakeUtility.SplashToFluidAmount(h.def, h.Severity, pawn.BodySize);
            if (fluid?.defName == fluidDefName)
                sum += h.Severity;
        }
        return sum;
    }

    static void DepositFluidFilth(Pawn pawn, SexFluidDef fluid, float fluidAmount)
    {
        if (!GatheringUtility.TryGetFilthStep(fluid, out float fluidPerFilth)) return;
        while (fluidAmount >= fluidPerFilth)
        {
            FilthMaker.TryMakeFilth(pawn.Position, pawn.Map, fluid.filth);
            FilthProducerRegistry.Record(pawn.Map, pawn.Position, fluid.filth, pawn);
            fluidAmount -= fluidPerFilth;
        }
    }
}