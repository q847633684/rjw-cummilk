using RimWorld;
using UnityEngine;
using Verse;

namespace BodyFluid.Compat;

/// <summary>
/// Vanilla Ranching Expanded 1.7（vanillaexpanded.ranching）软桥：
/// 通过原版 StatDef（VRE_MilkYieldFactor / VRE_MilkIntervalOffset）读取动物基因产奶产量倍率与产奶周期天数偏移。
/// 零对方 DLL 引用、不参与 Scribe；未安装或无修正时分别返回 1f / 0f。
/// </summary>
public static class VanillaRanchingCompat
{
    const string RanchingPackageId = "vanillaexpanded.ranching";

    static bool _activeChecked;
    static bool _isActive;
    static bool _defsResolved;
    static StatDef _milkYieldFactorStat;
    static StatDef _milkIntervalOffsetStat;

    public static bool IsActive
    {
        get
        {
            if (!_activeChecked)
            {
                _activeChecked = true;
                _isActive = ModsConfig.IsActive(RanchingPackageId);
            }
            return _isActive;
        }
    }

    static void EnsureDefsResolved()
    {
        if (_defsResolved) return;
        _defsResolved = true;
        if (!IsActive) return;
        _milkYieldFactorStat = DefDatabase<StatDef>.GetNamedSilentFail("VRE_MilkYieldFactor");
        _milkIntervalOffsetStat = DefDatabase<StatDef>.GetNamedSilentFail("VRE_MilkIntervalOffset");
    }

    /// <summary>返回 VRE_MilkYieldFactor（默认 1f）；未安装或无修正返回 1f。</summary>
    public static float GetMilkYieldFactor(Pawn pawn)
    {
        if (pawn == null || !IsActive) return 1f;
        EnsureDefsResolved();
        if (_milkYieldFactorStat == null) return 1f;
        float val = pawn.GetStatValue(_milkYieldFactorStat, applyPostProcess: true, cacheStaleAfterTicks: 60);
        if (!float.IsFinite(val)) return 1f;
        return Mathf.Max(0f, val);
    }

    /// <summary>返回 VRE_MilkIntervalOffset（天数偏移，默认 0f）；未安装或无修正返回 0f。</summary>
    public static float GetMilkIntervalOffset(Pawn pawn)
    {
        if (pawn == null || !IsActive) return 0f;
        EnsureDefsResolved();
        if (_milkIntervalOffsetStat == null) return 0f;
        float val = pawn.GetStatValue(_milkIntervalOffsetStat, applyPostProcess: true, cacheStaleAfterTicks: 60);
        return float.IsFinite(val) ? val : 0f;
    }
}
