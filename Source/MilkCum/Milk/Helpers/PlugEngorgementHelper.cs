using Cumpilation.Cumflation;
using MilkCum.Milk.Comps;
using RimWorld;
using UnityEngine;
using Verse;
using rjwex;

namespace MilkCum.Milk.Helpers;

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
        var milk = pawn.CompMilkCumMilkable();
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

    /// <summary>移动能力偏移（负值减速）。未塞或低压时 0。</summary>
    public static float GetMovingOffset(Pawn pawn)
    {
        if (!IsPlugged(pawn)) return 0f;
        float p = EngorgePressure01(pawn);
        if (p < 0.55f) return 0f;
        return -0.04f * Mathf.InverseLerp(0.55f, 1f, p);
    }

    /// <summary>舒适偏移。</summary>
    public static float GetComfortOffset(Pawn pawn)
    {
        if (!IsPlugged(pawn)) return 0f;
        float p = EngorgePressure01(pawn);
        if (p < 0.45f) return 0f;
        return -0.05f * Mathf.InverseLerp(0.45f, 1f, p);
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
