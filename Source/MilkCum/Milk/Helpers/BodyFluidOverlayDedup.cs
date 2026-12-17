using MilkCum.Compat;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Helpers;

/// <summary>地图腹股挂液与 DUR / Fluids 等身体覆层互斥，避免精液画两层。</summary>
public static class BodyFluidOverlayDedup
{
    static HediffDef _bukkakeCtrl;
    static HediffDef _spunkkakeCtrl;

    static HediffDef BukkakeCtrl =>
        _bukkakeCtrl ??= DefDatabase<HediffDef>.GetNamedSilentFail("Cumpilation_Hediff_BukkakeController");

    static HediffDef SpunkkakeCtrl =>
        _spunkkakeCtrl ??= DefDatabase<HediffDef>.GetNamedSilentFail("Cumpilation_Hediff_SpunkkakeController");

    public static float MaxBodyCumControllerSeverity(Pawn pawn)
    {
        var set = pawn?.health?.hediffSet;
        if (set == null) return 0f;
        float s = 0f;
        if (BukkakeCtrl != null)
        {
            var h = set.GetFirstHediffOfDef(BukkakeCtrl);
            if (h != null) s = Mathf.Max(s, h.Severity);
        }
        if (SpunkkakeCtrl != null)
        {
            var h = set.GetFirstHediffOfDef(SpunkkakeCtrl);
            if (h != null) s = Mathf.Max(s, h.Severity);
        }
        return s;
    }

    public static bool PreferExternalBodyCumOverlay(Pawn pawn)
    {
        if (pawn == null || !pawn.IsAdult()) return false;
        if (DurAftermathVisualsCompat.PrefersBodyCumRenderOverlay(pawn)) return true;
        if (!ModsConfig.IsActive("eltoro.rjw.menstruation.fluids")) return false;
        return MaxBodyCumControllerSeverity(pawn) >= 0.14f;
    }
}