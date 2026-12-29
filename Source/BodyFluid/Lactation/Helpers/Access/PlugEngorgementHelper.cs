using Cumpilation.Cumflation;
using BodyFluid.Core;
using RimWorld;
using UnityEngine;
using Verse;
using BodyFluid.Gear;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;

namespace BodyFluid.Lactation;

/// <summary>塞子 × 胀奶/腹胀：只叠舒适、移动、高潮泄压幅度，不另做液体池。</summary>
public static class PlugEngorgementHelper
{
    /// <summary>戴肛塞或阴道封堵塞时视为「塞着」。</summary>
    public static bool IsPlugged(Pawn pawn)
    {
        if (pawn == null) return false;
        HediffDef plugged = PluggedHediffUtil.Def;
        if (plugged != null && pawn.health?.hediffSet?.HasHediff(plugged) == true)
            return true;
        if (pawn.apparel?.WornApparel == null) return false;
        var worn = pawn.apparel.WornApparel;
        for (int i = 0; i < worn.Count; i++)
        {
            string dn = worn[i]?.def?.defName;
            if (string.IsNullOrEmpty(dn)) continue;
            if (dn.IndexOf("Plug", System.StringComparison.OrdinalIgnoreCase) >= 0
                || dn.IndexOf("SealCum", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
        }
        return false;
    }

    public static float EngorgePressure01(Pawn pawn)
    {
        if (pawn == null) return 0f;
        float breast = 0f;
        var milk = pawn.Comp_BodyFluidMilkable();
        if (milk != null && milk.maxFullness > 1e-4f)
            breast = Mathf.Clamp01(milk.Fullness / milk.maxFullness);
        float belly = 0f;
        Hediff cumf = CumflationUtility.TryGetCumflationHediff(pawn);
        if (cumf != null)
            belly = Mathf.Max(belly, Mathf.Clamp01(cumf.Severity));
        float stuffed = StuffingUtility.SumUpAllStuffingSeverities(pawn);
        if (stuffed > 0f)
            belly = Mathf.Max(belly, Mathf.Clamp01(stuffed));
        return Mathf.Clamp01(0.65f * breast + 0.35f * belly);
    }

    /// <summary>OPT-03：按当前压力挂摘/调档 BodyFluid_PlugEngorged（0=轻 / 1=重；MoveSpeed 惩罚与心情由 Hediff 原生 stage 提供）。</summary>
    public static void UpdatePlugEngorgedHediff(Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null || BodyFluidDefOf.BodyFluid_PlugEngorged == null) return;
        var h = pawn.health.hediffSet.GetFirstHediffOfDef(BodyFluidDefOf.BodyFluid_PlugEngorged);
        if (!IsPlugged(pawn))
        {
            if (h != null) pawn.health.RemoveHediff(h);
            return;
        }
        float p = EngorgePressure01(pawn);
        if (p < 0.45f)
        {
            if (h != null) pawn.health.RemoveHediff(h);
            return;
        }
        if (h == null)
            h = pawn.health.AddHediff(BodyFluidDefOf.BodyFluid_PlugEngorged);
        // 0.5 = 轻档（stage0，minSeverity 0）；1 = 重档（stage1，minSeverity 0.8）。勿写 0（可能被引擎按零严重度清除）。
        h.Severity = p >= 0.8f ? 1f : 0.5f;
    }

    /// <summary>性爱撑大泄压幅度倍率（塞着高压时略放大本次抽撑大余量）。</summary>
    public static float GetSexReliefDrainMult(Pawn pawn)
    {
        if (!IsPlugged(pawn)) return 1f;
        float p = EngorgePressure01(pawn);
        if (p < 0.5f) return 1f;
        return 1f + 0.25f * Mathf.InverseLerp(0.5f, 1f, p);
    }
}
