using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using rjw;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Compat;

/// <summary>
/// 可选零硬引用软桥：检测 rjw-elt-stretching（LLStretcher.HediffComp_StretchMemory）的真实松弛增量
/// 或其他第三方非伤害扩张/弹性 Hediff，按松弛度动态放大子宫 / 直肠的弹性腔室容量（最高 +25%）。
/// 明确排除 Tear/Rupture/Damage/Prolapse 等撕裂伤，避免把创伤误算为弹性容量。
/// </summary>
public static class RjwStretchingCompat
{
    static bool _stretchCompResolved;
    static Type _stretchMemoryCompType;
    static FieldInfo _originalSeverityField;

    static void EnsureStretchCompResolved()
    {
        if (_stretchCompResolved) return;
        _stretchCompResolved = true;
        _stretchMemoryCompType = AccessTools.TypeByName("LLStretcher.HediffComp_StretchMemory");
        if (_stretchMemoryCompType != null)
            _originalSeverityField = AccessTools.Field(_stretchMemoryCompType, "originalSeverity");
    }

    static bool IsInjuryOrDamageDefName(string defName)
    {
        return defName.IndexOf("Tear", StringComparison.OrdinalIgnoreCase) >= 0
            || defName.IndexOf("Rupture", StringComparison.OrdinalIgnoreCase) >= 0
            || defName.IndexOf("Damage", StringComparison.OrdinalIgnoreCase) >= 0
            || defName.IndexOf("Prolapse", StringComparison.OrdinalIgnoreCase) >= 0
            || defName.IndexOf("Bruise", StringComparison.OrdinalIgnoreCase) >= 0
            || defName.IndexOf("Dislocated", StringComparison.OrdinalIgnoreCase) >= 0
            || defName.IndexOf("Sore", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    public static float GetChamberStretchCapacityMult(Pawn pawn, FluidInfusionChamber chamber)
    {
        if (pawn?.health?.hediffSet?.hediffs == null) return 1f;
        if (chamber != FluidInfusionChamber.Womb && chamber != FluidInfusionChamber.Anus) return 1f;

        EnsureStretchCompResolved();

        List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
        float maxStretch = 0f;
        for (int i = 0; i < hediffs.Count; i++)
        {
            Hediff h = hediffs[i];
            if (h == null || h is Hediff_Injury) continue;

            // 1) 优先读取 rjw-elt-stretching 挂在 RJW 性器官上的 HediffComp_StretchMemory（真实扩张增量 = Severity - originalSeverity）
            if (_stretchMemoryCompType != null && _originalSeverityField != null && h is HediffWithComps hwc && hwc.comps != null)
            {
                bool matchesSexPart = chamber == FluidInfusionChamber.Anus
                    ? Genital_Helper.is_anus(h)
                    : Genital_Helper.is_vagina(h);
                if (matchesSexPart)
                {
                    for (int c = 0; c < hwc.comps.Count; c++)
                    {
                        HediffComp comp = hwc.comps[c];
                        if (comp == null || !_stretchMemoryCompType.IsInstanceOfType(comp)) continue;
                        if (_originalSeverityField.GetValue(comp) is float origSev && origSev >= 0f && h.Severity > origSev)
                        {
                            float stretchDelta = Mathf.Clamp01(h.Severity - origSev);
                            if (stretchDelta > maxStretch)
                                maxStretch = stretchDelta;
                        }
                    }
                    continue;
                }
            }

            // 2) 回退：其他第三方非伤害松弛/弹性 Hediff（排除撕裂/破裂/脱垂/损伤类 Hediff）
            string dn = h.def?.defName;
            if (string.IsNullOrEmpty(dn)) continue;
            if (dn.StartsWith("BodyFluid_", StringComparison.Ordinal) || dn.StartsWith("Cumpilation_", StringComparison.Ordinal))
                continue;
            if (IsInjuryOrDamageDefName(dn))
                continue;
            if (dn.IndexOf("Stretch", StringComparison.OrdinalIgnoreCase) < 0
                && dn.IndexOf("Elastic", StringComparison.OrdinalIgnoreCase) < 0
                && dn.IndexOf("Dilat", StringComparison.OrdinalIgnoreCase) < 0)
                continue;

            bool matches = chamber == FluidInfusionChamber.Anus
                ? (dn.IndexOf("Anal", StringComparison.OrdinalIgnoreCase) >= 0
                    || dn.IndexOf("Anus", StringComparison.OrdinalIgnoreCase) >= 0
                    || (h.Part?.def?.defName?.IndexOf("Anus", StringComparison.OrdinalIgnoreCase) ?? -1) >= 0)
                : (dn.IndexOf("Vagin", StringComparison.OrdinalIgnoreCase) >= 0
                    || dn.IndexOf("Womb", StringComparison.OrdinalIgnoreCase) >= 0
                    || (h.Part?.def?.defName?.IndexOf("Genital", StringComparison.OrdinalIgnoreCase) ?? -1) >= 0);

            if (matches && h.Severity > maxStretch)
                maxStretch = h.Severity;
        }
        return RjwOrificeMath.ComputeExternalStretchCapacityMult(maxStretch);
    }
}
