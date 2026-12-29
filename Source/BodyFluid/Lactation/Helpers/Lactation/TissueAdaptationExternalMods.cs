using BodyFluid.Core;
using RimWorld;
using UnityEngine;
using Verse;

namespace BodyFluid.Lactation;

/// <summary>
/// 组织适应外部乘子：Boobitis 促扩容、束胸抑扩容；机/手挤会话偏置。
/// 不写 FluidMultiplier。见 记忆库/逻辑.md §12.11。
/// </summary>
public static class TissueAdaptationExternalMods
{
    const float BoobitisThetaMult = 2.5f;
    const float BindingThetaMult = 0.25f;
    const float BindingOmegaMult = 2f;
    const int GatherBiasDurationTicks = 6000; // ~0.1 日

    static HediffDef _boobitisDef;
    static bool _boobitisResolved;

    /// <summary>返回 (thetaMult, omegaMult)；无外部因素时 (1,1)。</summary>
    public static void GetThetaOmegaMultipliers(Pawn pawn, out float thetaMult, out float omegaMult)
    {
        thetaMult = 1f;
        omegaMult = 1f;
        if (pawn == null || !BodyFluidSettings.enableTissueAdaptation) return;

        if (!_boobitisResolved)
        {
            _boobitisDef = DefDatabase<HediffDef>.GetNamedSilentFail("Boobitis");
            _boobitisResolved = true;
        }
        if (_boobitisDef != null && pawn.health?.hediffSet?.HasHediff(_boobitisDef) == true)
            thetaMult *= BoobitisThetaMult;

        if (WearingBreastBinding(pawn))
        {
            thetaMult *= BindingThetaMult;
            omegaMult *= BindingOmegaMult;
        }
    }

    /// <summary>软检束胸/束带类服装（defName 含 Corset / BreastBind / CompressionBra）。</summary>
    public static bool WearingBreastBinding(Pawn pawn)
    {
        var apparel = pawn?.apparel?.WornApparel;
        if (apparel == null) return false;
        for (int i = 0; i < apparel.Count; i++)
        {
            string dn = apparel[i]?.def?.defName;
            if (string.IsNullOrEmpty(dn)) continue;
            if (dn.IndexOf("Corset", System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (dn.IndexOf("BreastBind", System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (dn.IndexOf("CompressionBra", System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (dn.IndexOf("束胸", System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
        }
        return false;
    }
}

/// <summary>Comp_BodyFluidMilkable 会话偏置字段扩展在 Comp 内实现 NotifyGatherAdaptationBias。</summary>
public static class TissueAdaptationGatherBias
{
    public const float HandThetaMult = 1.35f;
    public const float MachineThetaMult = 0.65f;
    public const float ForceMachineThetaMult = 0.45f;
    public const float GentleMachineThetaMult = 0.85f;
}
