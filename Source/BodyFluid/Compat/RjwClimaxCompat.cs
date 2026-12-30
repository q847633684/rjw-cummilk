using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Compat;

/// <summary>
/// 可选零硬引用软桥：联动 rjw-climax-fx（ClimaxFX.ClimaxApi），
/// 在高潮喷乳反射或乳胶过载停机时统一触发本模体液晃动、微粒、轻微火花，
/// 并在安装了 ClimaxFX 时通过安全反射调用 <c>ClimaxApi.Drip(Pawn)</c> 同步滴落效果。
/// </summary>
public static class RjwClimaxCompat
{
    static bool _apiResolved;
    static Action<Pawn> _dripDelegate;

    static void EnsureApiResolved()
    {
        if (_apiResolved) return;
        _apiResolved = true;
        try
        {
            Type apiType = AccessTools.TypeByName("ClimaxFX.ClimaxApi");
            MethodInfo drip = apiType != null
                ? AccessTools.Method(apiType, "Drip", new[] { typeof(Pawn) })
                : null;
            if (drip != null && drip.IsStatic)
                _dripDelegate = (Action<Pawn>)Delegate.CreateDelegate(typeof(Action<Pawn>), drip);
        }
        catch (Exception ex)
        {
            _dripDelegate = null;
            Log.WarningOnce($"[BodyFluid] RjwClimaxCompat.EnsureApiResolved failed: {ex.Message}", 0x434C4D58);
        }
    }

    public static void NotifyLactationOrLatexClimax(Pawn pawn, bool isLatexOverload = false)
    {
        if (pawn == null || !pawn.Spawned || pawn.Dead || pawn.Map == null) return;
        if (!pawn.RaceProps.Humanlike) return;

        BodyFluidVisualHelper.PulseActivityRemindExistingBodyFluid(pawn);
        if (pawn.IsLactating())
            MilkingChestDropVisualHelper.TrySpawnThrustDrop(pawn);

        if (isLatexOverload)
            FleckMaker.ThrowMicroSparks(pawn.DrawPos, pawn.Map);

        EnsureApiResolved();
        if (_dripDelegate != null)
        {
            try
            {
                _dripDelegate(pawn);
            }
            catch (Exception ex)
            {
                Log.WarningOnce($"[BodyFluid] ClimaxFX.ClimaxApi.Drip invoke failed: {ex.Message}", 0x434C4D59);
            }
        }
    }
}
