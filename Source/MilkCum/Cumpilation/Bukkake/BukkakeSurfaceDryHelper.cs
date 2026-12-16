using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;

namespace Cumpilation.Bukkake;

/// <summary>覆精 DUR 表层湿光：只刷新湿润度，不减 Splash Severity（洗净才清）。</summary>
public static class BukkakeSurfaceDryHelper
{
    public static void NotifySplash(Pawn pawn, bool head, bool body)
    {
        if (pawn?.health?.hediffSet == null) return;
        var comp = GetSurfaceWetComp(pawn);
        comp?.MarkFresh(head, body);
    }

    /// <summary>洗澡或清洗身体时清除正在风干的最上层精斑（仅成人；不减 Severity）。</summary>
    public static void TryClearDryingTopLayerOnBodyWash(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null || !pawn.IsAdult()) return;
        GetSurfaceWetComp(pawn)?.ClearDryingTopLayer();
    }

    static HediffComp_BukkakeSurfaceWet GetSurfaceWetComp(Pawn pawn)
    {
        var ctrl = pawn.health.hediffSet.GetFirstHediffOfDef(
            DefDatabase<HediffDef>.GetNamedSilentFail("Cumpilation_Hediff_BukkakeController"));
        return ctrl?.TryGetComp<HediffComp_BukkakeSurfaceWet>();
    }
}