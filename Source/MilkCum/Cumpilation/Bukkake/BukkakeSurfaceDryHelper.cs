using RimWorld;
using Verse;

namespace Cumpilation.Bukkake;

/// <summary>覆精 DUR 表层湿光：只刷新湿润度，不减 Splash Severity（洗净才清）。</summary>
public static class BukkakeSurfaceDryHelper
{
    public static void NotifySplash(Pawn pawn, bool head, bool body)
    {
        if (pawn?.health?.hediffSet == null) return;
        var ctrl = pawn.health.hediffSet.GetFirstHediffOfDef(
            DefDatabase<HediffDef>.GetNamedSilentFail("Cumpilation_Hediff_BukkakeController"));
        var comp = ctrl?.TryGetComp<HediffComp_BukkakeSurfaceWet>();
        comp?.MarkFresh(head, body);
    }
}