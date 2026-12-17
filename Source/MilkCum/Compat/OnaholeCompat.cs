using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Data;
using MilkCum.Milk.Helpers;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Compat;

/// <summary>RJW Onahole Extension 软联动：未装则无效果。</summary>
public static class OnaholeCompat
{
    struct PumpPauseState
    {
        public bool BreastWasOn;
        public bool GenitalWasOn;
    }

    static bool _applied;
    static MethodInfo _isOnahole;
    static MethodInfo _milkingDoEffects;
    static MethodInfo _bedPumpMilk;
    static FieldInfo _hediffParentField;
    static PropertyInfo _milkingPropsProperty;
    static FieldInfo _milkingMilkPerTickField;
    static PropertyInfo _milkingBedProperty;
    static readonly object[] _bedPumpMilkArgs = new object[2];
    static readonly Dictionary<int, PumpPauseState> PauseByPawnId = new();
    static readonly List<string> OnaholeModPackageIds = new() { "rjw.onahole", "rim.job.world.onahole" };
    static bool? _installed;

    public static bool Installed
    {
        get
        {
            if (!_installed.HasValue)
                _installed = ModLister.AnyFromListActive(OnaholeModPackageIds);
            return _installed.Value;
        }
    }

    public static void ClearTransientCaches() => PauseByPawnId.Clear();

    public static void ApplyPatches(Harmony harmony)
    {
        if (_applied || harmony == null || !Installed) return;
        _applied = true;
        try
        {
            Type bedType = AccessTools.TypeByName("RJW_Onahole.Building_OnaholeBed");
            if (bedType == null)
            {
                Log.Message("[MilkCum] Onahole bed type not found; soft link inactive.");
                return;
            }

            var bind = AccessTools.Method(bedType, "Notify_PawnBind");
            var unbind = AccessTools.Method(bedType, "Notify_PawnUnbind");
            if (bind != null)
                harmony.Patch(bind, postfix: new HarmonyMethod(typeof(OnaholeCompat), nameof(OnBind_Postfix)));
            if (unbind != null)
                harmony.Patch(unbind, postfix: new HarmonyMethod(typeof(OnaholeCompat), nameof(OnUnbind_Postfix)));

            harmony.Patch(
                AccessTools.Method(typeof(Comp_PortableBreastPump), nameof(Comp_PortableBreastPump.CompTickRare)),
                prefix: new HarmonyMethod(typeof(OnaholeCompat), nameof(BreastPumpTick_Prefix)));
            harmony.Patch(
                AccessTools.Method(typeof(Comp_PortableGenitalPumpBase), nameof(Comp_PortableGenitalPumpBase.CompTickRare)),
                prefix: new HarmonyMethod(typeof(OnaholeCompat), nameof(GenitalPumpTick_Prefix)));

            harmony.Patch(
                AccessTools.Method(typeof(ApparelGraphicRecordGetter), nameof(ApparelGraphicRecordGetter.TryGetGraphicApparel)),
                prefix: new HarmonyMethod(typeof(OnaholeCompat), nameof(PlugGraphic_Prefix)));

            Type hediffMilking = AccessTools.TypeByName("RJW_Onahole.Hediffs.HediffComp_MilkingMachine");
            _milkingDoEffects = hediffMilking != null
                ? AccessTools.Method(hediffMilking, "DoEffects")
                : null;
            if (_milkingDoEffects != null)
            {
                _hediffParentField = AccessTools.Field(typeof(HediffComp), "parent");
                _milkingPropsProperty = AccessTools.Property(hediffMilking, "Props");
                var propsType = _milkingPropsProperty?.PropertyType;
                _milkingMilkPerTickField = propsType != null
                    ? AccessTools.Field(propsType, "milkPerTick")
                    : null;
                var compBase = hediffMilking.BaseType ?? hediffMilking;
                _milkingBedProperty = AccessTools.Property(compBase, "Bed");
                harmony.Patch(_milkingDoEffects,
                    prefix: new HarmonyMethod(typeof(OnaholeCompat), nameof(MilkingMachine_DoEffects_Prefix)));
            }

            Type bedTypeForPump = AccessTools.TypeByName("RJW_Onahole.Building_OnaholeBed");
            _bedPumpMilk = bedTypeForPump != null
                ? AccessTools.Method(bedTypeForPump, "PumpMilk", new[] { typeof(float), typeof(ThingDef) })
                : null;

            Log.Message("[MilkCum] Onahole soft link active (bind/unbind, portable pump, plug hide, milk pool).");
        }
        catch (Exception ex)
        {
            Log.Warning($"[MilkCum] Onahole compat skipped: {ex.Message}");
        }
    }

    // Harmony passes Bed + Pawn from Building_OnaholeBed.Notify_PawnBind — keep signature compatible via object pawn param.
    public static void OnBind_Postfix(Pawn pawn)
    {
        if (pawn == null) return;
        PausePortableGear(pawn);
        BodyFluidVisualHelper.PulseActivity(pawn, cum: 0.12f, girl: 0.1f);
    }

    public static void OnUnbind_Postfix(Pawn pawn)
    {
        if (pawn == null) return;
        if (!PauseByPawnId.TryGetValue(pawn.thingIDNumber, out PumpPauseState state))
            return;
        PauseByPawnId.Remove(pawn.thingIDNumber);
        Comp_PortableBreastPump.TryResumePumpAfterAccess(pawn, state.BreastWasOn);
        Comp_PortableGenitalPumpBase.TryResumeGenitalPumpAfterAccess(pawn, state.GenitalWasOn);
    }

    static void PausePortableGear(Pawn pawn)
    {
        var state = new PumpPauseState();
        Comp_PortableBreastPump.TryStopPumpForAccess(pawn, pawn, out state.BreastWasOn);
        Comp_PortableGenitalPumpBase.TryStopGenitalPumpForAccess(pawn, pawn, out state.GenitalWasOn);
        PauseByPawnId[pawn.thingIDNumber] = state;
    }

    public static bool IsPawnBound(Pawn pawn)
    {
        if (pawn == null || !Installed) return false;
        _isOnahole ??= AccessTools.Method("RJW_Onahole.Extensions.OnaholeExt:IsOnahole", new[] { typeof(Pawn) });
        if (_isOnahole == null) return PauseByPawnId.ContainsKey(pawn.thingIDNumber);
        return (bool)_isOnahole.Invoke(null, new object[] { pawn });
    }

    public static bool ShouldHidePlug(Pawn wearer, Apparel apparel)
    {
        if (wearer == null || apparel == null || !IsPawnBound(wearer)) return false;
        var plugDef = DefDatabase<ThingDef>.GetNamedSilentFail("Cumpilation_Apparel_Plug");
        return plugDef != null && apparel.def == plugDef;
    }

    public static bool BreastPumpTick_Prefix(Comp_PortableBreastPump __instance)
    {
        if (!Installed) return true;
        Pawn wearer = (__instance.parent as Apparel)?.Wearer;
        if (wearer == null || !IsPawnBound(wearer)) return true;
        if (__instance.AutoPump)
            Comp_PortableBreastPump.TryStopPumpForAccess(wearer, wearer, out _);
        return false;
    }

    public static bool GenitalPumpTick_Prefix(Comp_PortableGenitalPumpBase __instance)
    {
        if (!Installed) return true;
        Pawn wearer = (__instance.parent as Apparel)?.Wearer;
        if (wearer == null || !IsPawnBound(wearer)) return true;
        if (__instance.AutoPump)
            Comp_PortableGenitalPumpBase.TryStopGenitalPumpForAccess(wearer, wearer, out _);
        return false;
    }

    public static bool PlugGraphic_Prefix(Apparel apparel, ref bool __result, ref ApparelGraphicRecord rec)
    {
        if (!ShouldHidePlug(apparel?.Wearer, apparel)) return true;
        rec = new ApparelGraphicRecord(null, null);
        __result = false;
        return false;
    }

    /// <summary>Onahole 挤奶模块改走乳井双池扣量，避免 fullness 对账与床储奶各抽一遍。</summary>
    public static bool MilkingMachine_DoEffects_Prefix(object __instance)
    {
        if (!Installed || __instance == null) return true;
        Hediff parent = _hediffParentField?.GetValue(__instance) as Hediff;
        Pawn pawn = parent?.pawn;
        if (pawn == null || !pawn.IsAdult()) return true;
        var eq = pawn.CompMilkCumMilkable();
        if (eq == null || !pawn.IsLactating()) return true;

        var props = _milkingPropsProperty?.GetValue(__instance);
        var milkPerTick = props != null
            ? _milkingMilkPerTickField?.GetValue(props) as System.Collections.Generic.List<float>
            : null;
        if (milkPerTick == null || parent == null || parent.CurStageIndex < 0 || parent.CurStageIndex >= milkPerTick.Count)
            return false;

        float pumped = milkPerTick[parent.CurStageIndex];
        if (pumped <= 0f) return false;

        float poolTotal = eq.TotalPoolEquivalent();
        if (poolTotal <= DualMilkStoreMath.Epsilon) return false;

        float request = pumped * Mathf.Max(poolTotal, eq.maxFullness * 0.01f);
        float drained = eq.DrainForConsume(request, ignoreBreastLock: true, countAsEmptying: true);
        if (drained <= DualMilkStoreMath.Epsilon) return false;

        object bed = _milkingBedProperty?.GetValue(__instance);
        if (bed != null && _bedPumpMilk != null)
        {
            _bedPumpMilkArgs[0] = drained;
            _bedPumpMilkArgs[1] = pawn.MilkDef();
            _bedPumpMilk.Invoke(bed, _bedPumpMilkArgs);
        }
        return false;
    }
}