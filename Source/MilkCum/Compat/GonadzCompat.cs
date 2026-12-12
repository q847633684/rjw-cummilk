using System;
using System.Reflection;
using HarmonyLib;
using MilkCum.Core;
using UnityEngine;
using Verse;

namespace MilkCum.Compat;

/// <summary>
/// Gonadz Reloaded 软桥：仅雌激素微调流速（生殖内分泌轴，非部位错挂）。
/// 不注册肚胀体积（肚 ≠ 乳）。分娩仍走 RJW PostBirth。
/// </summary>
public static class GonadzCompat
{
    static bool _triedResolve;
    static MethodInfo _calcEstrogen;
    static Func<Pawn, float> _calcEstrogenDelegate;
    static float _maxEstrogen = 400f;

    static void Ensure()
    {
        if (_triedResolve) return;
        _triedResolve = true;
        if (!ModsConfig.IsActive("RJW.GonadzReloaded")) return;
        try
        {
            var hormones = AccessTools.TypeByName("Gonadz.ITab_Pawn_Hormones");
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
                    Log.WarningOnce($"[MilkCum] Gonadz estrogen delegate bind failed: {ex.Message}", 0x474F4E43);
                }
            }
            var maxField = AccessTools.Field(hormones, "MaxEstrogen");
            if (maxField != null)
                _maxEstrogen = Convert.ToSingle(maxField.GetValue(null));
        }
        catch (Exception ex)
        {
            Log.WarningOnce($"[MilkCum] Gonadz resolve failed: {ex.Message}", 0x474F4E41);
        }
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
            Log.WarningOnce($"[MilkCum] Gonadz estrogen bridge failed: {ex.Message}", 0x474F4E42);
            return 1f;
        }
    }
}
