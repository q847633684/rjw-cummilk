using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using UnityEngine;
using Verse;

namespace MilkCum.Compat;

/// <summary>
/// RJW Gonadz Reloaded 软反射桥（零硬引用）：
/// 同步真睾丸/卵巢完好与损毁状态、阉割、父系器官生育力与多子宫容量倍率。
/// 注意：Gonadz 自身已 Postfix HediffComp_SexPart.GetFluidMultiplier，本桥绝不重复乘算 CumFactor。
/// </summary>
public static class GonadzCompat
{
    const string ModId = "RJW.GonadzReloaded";

    static bool _resolved;
    static bool _ready;
    static bool _eventHooked;

    static Func<Pawn, List<Hediff>> _getGonads;
    static Func<Hediff, bool> _isTesticles;
    static Func<Hediff, bool> _isOvaries;
    static Func<Hediff, bool> _isRuined;
    static Func<Pawn, bool> _isNeutered;
    static Func<Pawn, bool, float> _getOrganFertility;
    static Func<Pawn, List<Hediff>> _getWombs;
    static MethodInfo _calcEstrogen;
    static Func<Pawn, float> _calcEstrogenDelegate;
    static float _maxEstrogen = 400f;

    public static bool IsActive => ModsConfig.IsActive(ModId);

    static void Ensure()
    {
        if (_resolved) return;
        _resolved = true;
        if (!IsActive) return;

        try
        {
            Type api = AccessTools.TypeByName("Gonadz.GonadzApi");
            if (api == null) return;

            _getGonads = Bind<Func<Pawn, List<Hediff>>>(api, "GetGonads", typeof(Pawn));
            _isTesticles = Bind<Func<Hediff, bool>>(api, "IsTesticles", typeof(Hediff));
            _isOvaries = Bind<Func<Hediff, bool>>(api, "IsOvaries", typeof(Hediff));
            _isRuined = Bind<Func<Hediff, bool>>(api, "IsRuined", typeof(Hediff));
            _isNeutered = Bind<Func<Pawn, bool>>(api, "IsNeutered", typeof(Pawn));
            _getOrganFertility = Bind<Func<Pawn, bool, float>>(api, "GetOrganFertility", typeof(Pawn), typeof(bool));
            _getWombs = Bind<Func<Pawn, List<Hediff>>>(api, "GetWombs", typeof(Pawn));

            var hormones = AccessTools.TypeByName("Gonadz.ITab_Pawn_Hormones");
            if (hormones != null)
            {
                _calcEstrogen = AccessTools.Method(hormones, "CalculateEstrogenStatic", new[] { typeof(Pawn) });
                if (_calcEstrogen != null && _calcEstrogen.ReturnType == typeof(float))
                {
                    try
                    {
                        _calcEstrogenDelegate = (Func<Pawn, float>)Delegate.CreateDelegate(typeof(Func<Pawn, float>), _calcEstrogen);
                    }
                    catch (Exception ex)
                    {
                        _calcEstrogenDelegate = null;
                        Log.WarningOnce($"[MilkCum] Gonadz estrogen delegate bind failed: {ex.Message}", 0x474F4E49);
                    }
                }
                var maxField = AccessTools.Field(hormones, "MaxEstrogen");
                if (maxField != null)
                    _maxEstrogen = Convert.ToSingle(maxField.GetValue(null));
            }

            _ready = _getGonads != null || _isNeutered != null || _getWombs != null;
            if (_ready)
                Log.Message("[MilkCum] RJW Gonadz Reloaded soft bridge active.");
        }
        catch (Exception ex)
        {
            _ready = false;
            Log.WarningOnce($"[MilkCum] GonadzCompat bind failed: {ex.Message}", 0x474F4E41);
        }
    }

    static TDelegate Bind<TDelegate>(Type type, string methodName, params Type[] paramTypes) where TDelegate : class
    {
        MethodInfo mi = AccessTools.Method(type, methodName, paramTypes);
        if (mi == null || !mi.IsStatic) return null;
        return Delegate.CreateDelegate(typeof(TDelegate), mi, throwOnBindFailure: false) as TDelegate;
    }

    public static void ApplyPatches(Harmony harmony)
    {
        if (!IsActive) return;
        Ensure();
        if (!_ready || _eventHooked) return;

        try
        {
            Type api = AccessTools.TypeByName("Gonadz.GonadzApi");
            if (api == null) return;
            EventInfo ev = api.GetEvent("GonadsChanged", BindingFlags.Static | BindingFlags.Public);
            if (ev != null && ev.EventHandlerType == typeof(Action<Pawn>))
            {
                ev.AddEventHandler(null, (Action<Pawn>)OnGonadsChanged);
                _eventHooked = true;
            }
        }
        catch (Exception ex)
        {
            Log.WarningOnce($"[MilkCum] GonadzCompat event hook skipped: {ex.Message}", 0x474F4E42);
        }
    }

    static void OnGonadsChanged(Pawn pawn)
    {
        if (pawn == null || pawn.Dead) return;
        pawn.GetAnatomyComp()?.SyncGonadsFromExternal();
    }

    public static bool IsNeutered(Pawn pawn)
    {
        if (!IsActive || pawn == null) return false;
        Ensure();
        if (_isNeutered == null) return false;
        try
        {
            return _isNeutered(pawn);
        }
        catch (Exception ex)
        {
            Log.WarningOnce($"[MilkCum] GonadzCompat.IsNeutered failed: {ex.Message}", 0x474F4E43);
            return false;
        }
    }

    public static bool TryGetTestisIntactStates(Pawn pawn, out bool leftIntact, out bool rightIntact)
    {
        leftIntact = true;
        rightIntact = true;
        if (!IsActive || pawn == null) return false;
        Ensure();
        if (_getGonads == null || _isTesticles == null) return false;
        try
        {
            if (_isNeutered != null && _isNeutered(pawn))
            {
                leftIntact = false;
                rightIntact = false;
                return true;
            }
            List<Hediff> gonads = _getGonads(pawn);
            if (gonads == null) return false;
            int intactCount = 0;
            for (int i = 0; i < gonads.Count; i++)
            {
                Hediff h = gonads[i];
                if (h == null || !_isTesticles(h)) continue;
                if (_isRuined != null && _isRuined(h)) continue;
                intactCount++;
            }
            leftIntact = intactCount >= 1;
            rightIntact = intactCount >= 2;
            return true;
        }
        catch (Exception ex)
        {
            Log.WarningOnce($"[MilkCum] GonadzCompat.TryGetTestisIntactStates failed: {ex.Message}", 0x474F4E44);
            return false;
        }
    }

    public static bool TryGetOvaryIntactStates(Pawn pawn, out bool leftIntact, out bool rightIntact)
    {
        leftIntact = true;
        rightIntact = true;
        if (!IsActive || pawn == null) return false;
        Ensure();
        if (_getGonads == null || _isOvaries == null) return false;
        try
        {
            List<Hediff> gonads = _getGonads(pawn);
            if (gonads == null) return false;
            int intactCount = 0;
            for (int i = 0; i < gonads.Count; i++)
            {
                Hediff h = gonads[i];
                if (h == null || !_isOvaries(h)) continue;
                intactCount++;
            }
            leftIntact = intactCount >= 1;
            rightIntact = intactCount >= 2;
            return true;
        }
        catch (Exception ex)
        {
            Log.WarningOnce($"[MilkCum] GonadzCompat.TryGetOvaryIntactStates failed: {ex.Message}", 0x474F4E45);
            return false;
        }
    }

    public static float GetOrganFertilityFactor(Pawn pawn, bool asFather)
    {
        if (!IsActive || pawn == null) return 1f;
        Ensure();
        if (_getOrganFertility == null) return 1f;
        try
        {
            return Mathf.Clamp(_getOrganFertility(pawn, asFather), 0f, 2f);
        }
        catch (Exception ex)
        {
            Log.WarningOnce($"[MilkCum] GonadzCompat.GetOrganFertilityFactor failed: {ex.Message}", 0x474F4E46);
            return 1f;
        }
    }

    public static float GetWombCountScale(Pawn pawn)
    {
        if (!IsActive || pawn == null) return 1f;
        Ensure();
        if (_getWombs == null) return 1f;
        try
        {
            List<Hediff> wombs = _getWombs(pawn);
            int count = wombs?.Count ?? 0;
            return count > 1 ? Mathf.Clamp(count, 1, 6) : 1f;
        }
        catch (Exception ex)
        {
            Log.WarningOnce($"[MilkCum] GonadzCompat.GetWombCountScale failed: {ex.Message}", 0x474F4E47);
            return 1f;
        }
    }

    public static int CountWombOrGonadParasites(Pawn pawn)
    {
        var hediffs = pawn?.health?.hediffSet?.hediffs;
        if (hediffs == null) return 0;
        int count = 0;
        for (int i = 0; i < hediffs.Count; i++)
        {
            Hediff h = hediffs[i];
            if (h?.def?.defName == null) continue;
            if (h.def.defName.IndexOf("Parasite", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                count++;
                continue;
            }
            if (h is HediffWithComps hwc && hwc.comps != null)
            {
                for (int c = 0; c < hwc.comps.Count; c++)
                {
                    var comp = hwc.comps[c];
                    if (comp != null && comp.GetType().Name.IndexOf("Parasite", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        count++;
                        break;
                    }
                }
            }
        }
        return count;
    }

    /// <summary>雌激素相对 MaxEstrogen 的流速乘数：约 1.10～0.90；无 Gonadz/关闭时 1。</summary>
    public static float GetEstrogenFlowMultiplier(Pawn pawn)
    {
        if (!MilkCumSettings.enableGonadzEstrogenFlowBridge || pawn == null) return 1f;
        Ensure();
        if (_calcEstrogenDelegate == null && _calcEstrogen == null) return 1f;
        try
        {
            float e = _calcEstrogenDelegate != null
                ? _calcEstrogenDelegate(pawn)
                : Convert.ToSingle(_calcEstrogen.Invoke(null, new object[] { pawn }));
            float t = Mathf.Clamp01(e / Mathf.Max(1f, _maxEstrogen));
            return Mathf.Clamp(1.10f - 0.20f * t, 0.85f, 1.15f);
        }
        catch (Exception ex)
        {
            Log.WarningOnce($"[MilkCum] Gonadz estrogen bridge failed: {ex.Message}", 0x474F4E48);
            return 1f;
        }
    }
}
