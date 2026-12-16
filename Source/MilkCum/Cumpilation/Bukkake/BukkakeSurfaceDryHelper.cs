using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;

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

    /// <summary>洗澡或清洗身体时清除正在风干的最上层精斑（仅成人；不减 Severity）。</summary>
    public static void TryClearDryingTopLayerOnBodyWash(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null || !pawn.IsAdult()) return;
        GetSurfaceWetComp(pawn, "Cumpilation_Hediff_BukkakeController")?.ClearDryingTopLayer();
        GetSurfaceWetComp(pawn, "Cumpilation_Hediff_GirlcumkakeController")?.ClearDryingTopLayer();
        SplashCoatingWalkFilthHelper.ClearGirlCumTrailOnBodyWash(pawn);
    }

    static HediffComp_BukkakeSurfaceWet GetSurfaceWetComp(Pawn pawn, string controllerDefName)
    {
        var ctrl = pawn.health.hediffSet.GetFirstHediffOfDef(
            DefDatabase<HediffDef>.GetNamedSilentFail(controllerDefName));
        return ctrl?.TryGetComp<HediffComp_BukkakeSurfaceWet>();
    }
}