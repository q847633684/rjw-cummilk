using System;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Compat;

/// <summary>
/// 可选零硬引用软桥：检测第三方松弛/扩张类 Hediff（如 rjw-elt-stretching），
/// 按松弛度动态放大子宫 / 直肠的弹性腔室容量（最高 +25%）。
/// </summary>
public static class RjwStretchingCompat
{
    public static float GetChamberStretchCapacityMult(Pawn pawn, FluidInfusionChamber chamber)
    {
        if (pawn?.health?.hediffSet?.hediffs == null) return 1f;
        if (chamber != FluidInfusionChamber.Womb && chamber != FluidInfusionChamber.Anus) return 1f;

        var hediffs = pawn.health.hediffSet.hediffs;
        float maxSev = 0f;
        for (int i = 0; i < hediffs.Count; i++)
        {
            Hediff h = hediffs[i];
            string dn = h?.def?.defName;
            if (string.IsNullOrEmpty(dn)) continue;
            if (dn.StartsWith("BodyFluid_", StringComparison.Ordinal) || dn.StartsWith("Cumpilation_", StringComparison.Ordinal))
                continue;
            if (dn.IndexOf("Stretch", StringComparison.OrdinalIgnoreCase) < 0)
                continue;

            bool matches = chamber == FluidInfusionChamber.Anus
                ? (dn.IndexOf("Anal", StringComparison.OrdinalIgnoreCase) >= 0
                    || dn.IndexOf("Anus", StringComparison.OrdinalIgnoreCase) >= 0
                    || (h.Part?.def?.defName?.IndexOf("Anus", StringComparison.OrdinalIgnoreCase) ?? -1) >= 0)
                : (dn.IndexOf("Vagin", StringComparison.OrdinalIgnoreCase) >= 0
                    || dn.IndexOf("Womb", StringComparison.OrdinalIgnoreCase) >= 0
                    || (h.Part?.def?.defName?.IndexOf("Genital", StringComparison.OrdinalIgnoreCase) ?? -1) >= 0);

            if (matches && h.Severity > maxSev)
                maxSev = h.Severity;
        }
        return RjwOrificeMath.ComputeExternalStretchCapacityMult(maxSev);
    }
}
