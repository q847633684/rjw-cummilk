using System;
using System.Reflection;
using HarmonyLib;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;

namespace MilkCum.Compat;

/// <summary>RJW Onahole Extension 软联动：未装则无效果。</summary>
public static class OnaholeCompat
{
    static bool _applied;

    public static bool Installed =>
        ModLister.AnyFromListActive(new System.Collections.Generic.List<string> { "rjw.onahole", "rim.job.world.onahole" });

    public static void ApplyPatches(Harmony harmony)
    {
        if (_applied || harmony == null || !Installed) return;
        _applied = true;
        try
        {
            Type bindType = AccessTools.TypeByName("OnaholeExtension.Building_OnaholeBed")
                ?? AccessTools.TypeByName("RJW_Onahole.CompOnaholeBind");
            if (bindType == null)
            {
                Log.Message("[MilkCum] Onahole extension not found; soft link inactive.");
                return;
            }
            foreach (var name in new[] { "TryBindPawn", "NotifyBind", "BindPawn" })
            {
                var m = AccessTools.Method(bindType, name);
                if (m == null) continue;
                harmony.Patch(m, postfix: new HarmonyMethod(typeof(OnaholeCompat), nameof(OnBind_Postfix)));
                Log.Message($"[MilkCum] Onahole soft link via {bindType.Name}.{name}");
                break;
            }
        }
        catch (Exception ex)
        {
            Log.Warning($"[MilkCum] Onahole compat skipped: {ex.Message}");
        }
    }

    public static void OnBind_Postfix(Pawn pawn)
    {
        if (pawn == null) return;
        PausePortableGear(pawn);
        BodyFluidVisualHelper.PulseActivity(pawn, cum: 0.12f, girl: 0.1f);
    }

    static void PausePortableGear(Pawn pawn)
    {
        Comp_PortableBreastPump.TryStopPumpForAccess(pawn, pawn, out _);
        Comp_PortableGenitalPumpBase.TryStopGenitalPumpForAccess(pawn, pawn, out _);
        var plugDef = DefDatabase<ThingDef>.GetNamedSilentFail("Cumpilation_Apparel_Plug");
        Apparel plug = plugDef == null
            ? null
            : pawn.apparel?.WornApparel?.Find(a => a?.def == plugDef);
        if (plug != null)
            pawn.apparel.TryDrop(plug, out _, pawn.Position, true);
    }
}