using MilkCum.Compat;
using RimWorld;
using Verse;

namespace MilkCum.Milk.Helpers;

/// <summary>地图腹股挂液与 DUR / Fluids 等身体覆层互斥，避免精液画两层。</summary>
public static class BodyFluidOverlayDedup
{
    public static bool PreferExternalBodyCumOverlay(Pawn pawn)
    {
        if (pawn == null || !pawn.IsAdult()) return false;
        if (DurAftermathVisualsCompat.PrefersBodyCumRenderOverlay(pawn)) return true;
        if (!ModsConfig.IsActive("eltoro.rjw.menstruation.fluids")) return false;
        var bukkake = DefDatabase<HediffDef>.GetNamedSilentFail("Cumpilation_Hediff_BukkakeController");
        var h = bukkake != null ? pawn.health?.hediffSet?.GetFirstHediffOfDef(bukkake) : null;
        return h != null && h.Severity >= 0.14f;
    }
}