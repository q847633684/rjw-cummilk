using RimWorld;
using Verse;
using UnityEngine;

namespace MilkCum.Milk.Comps;

/// <summary>Provides safe tooltip for 催乳素耐受; avoids "Error getting tip text" from vanilla DrugEffectFactor comp.</summary>
public class Hediff_ProlactinTolerance : HediffWithComps
{
    /// <summary>安全悬停文案（供本模调用；不覆盖基类不可隐藏成员）。</summary>
    public string TipStringSafe => GetTipStringSafe();

    /// <summary>RISK-03 残余：接管健康页悬停文案，避免原版 DrugEffectFactor 类 Comp 的 CompTipStringExtra 抛「Error getting tip text」。</summary>
    public override string TipStringExtra => GetTipStringSafe();

    private string GetTipStringSafe()
    {
        try
        {
            string text = def.LabelCap;
            string desc = def.description;
            if (desc.NullOrEmpty()) desc = "MilkCum_Prolactin_Tolerance.description".Translate();
            text += "\n\n" + desc;
            float days = SeverityChangePerDay;
            if (days < 0f)
                text += "\n\n" + "DaysToRecover".Translate((Severity / Mathf.Abs(days)).ToString("0.0")).Resolve();
            return text;
        }
        catch
        {
            return def.LabelCap + "\n\n" + (def.description ?? "MilkCum_Prolactin_Tolerance.description".Translate());
        }
    }

    private float SeverityChangePerDay
    {
        get
        {
            var comp = this.TryGetComp<HediffComp_SeverityPerDay>();
            return comp != null ? comp.SeverityChangePerDay() : -0.015f;
        }
    }
}
