using System.Collections.Generic;
using System.Text;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using RimWorld;
using UnityEngine;
using Verse;
using MilkCum.Compat;

namespace MilkCum.Milk.Helpers;

/// <summary>乳腺炎/满池风险可读摘要，供健康悬停与警报使用。</summary>
public static class MilkRiskTipHelper
{
    public const int LongFullTicksThreshold = 60000;

    public static float GetLongFullProgress(CompEquallyMilkable comp)
    {
        if (comp == null) return 0f;
        return Mathf.Clamp01(comp.TicksFullPool / (float)LongFullTicksThreshold);
    }

    public static float GetHygieneRisk(Pawn pawn) =>
        pawn == null ? 0f : DubsBadHygieneCompat.GetHygieneRiskFactorForMastitis(pawn);

    public static bool HasBreastInjury(Pawn pawn) =>
        CompEquallyMilkable.HasTorsoOrBreastInjury(pawn);

    /// <summary>粗略「风险档」0～1，仅用于提示，不替代 MTB。</summary>
    public static float EstimateRisk01(Pawn pawn, CompEquallyMilkable comp, HediffComp_EqualMilkingLactating lact)
    {
        if (!EqualMilkingSettings.allowMastitis || pawn == null || !pawn.IsLactating()) return 0f;
        float r = 0f;
        r += GetLongFullProgress(comp) * 0.45f;
        // 与 causes 列表同门槛：hygiene < 0.15 不计入风险分
        float hyg = GetHygieneRisk(pawn);
        if (hyg >= 0.15f)
            r += Mathf.Clamp01(hyg) * 0.35f;
        if (HasBreastInjury(pawn)) r += 0.25f;
        if (EqualMilkingSettings.enableInflammationModel && lact != null)
        {
            float crit = lact.GetEffectiveInflammationCrit();
            r = Mathf.Max(r, Mathf.Clamp01(lact.CurrentInflammation / crit) * 0.7f);
        }
        if (pawn.health?.hediffSet?.HasHediff(EMDefOf.EM_Mastitis) == true)
            r = Mathf.Max(r, 0.85f);
        return Mathf.Clamp01(r);
    }

    public static string BuildRiskTipBlock(Pawn pawn)
    {
        if (pawn == null || !EqualMilkingSettings.allowMastitis || !pawn.IsLactating())
            return null;
        var comp = pawn.CompEquallyMilkable();
        var lact = pawn.LactatingHediffComp();
        bool hasMastitis = pawn.health?.hediffSet?.HasHediff(EMDefOf.EM_Mastitis) == true;
        float longProg = GetLongFullProgress(comp);
        float hyg = GetHygieneRisk(pawn);
        bool injury = HasBreastInjury(pawn);
        bool highInflammation = false;

        var causes = new List<string>();
        if (longProg >= 0.01f)
            causes.Add("EM.RiskCauseLongFull".Translate(longProg.ToStringPercent()));
        if (hyg >= 0.15f)
            causes.Add("EM.RiskCauseHygiene".Translate(hyg.ToStringPercent()));
        if (injury)
            causes.Add("EM.RiskCauseInjury".Translate());
        if (EqualMilkingSettings.enableInflammationModel && lact != null && lact.CurrentInflammation > 0.01f)
        {
            float crit = lact.GetEffectiveInflammationCrit();
            highInflammation = lact.CurrentInflammation / crit >= 0.3f;
            causes.Add("EM.RiskCauseInflammation".Translate(
                lact.CurrentInflammation.ToString("F2"),
                crit.ToString("F2")));
        }
        if (hasMastitis)
            causes.Add("EM.RiskHasMastitis".Translate());

        float risk = EstimateRisk01(pawn, comp, lact);
        // 无因、无乳腺炎、风险≈0：不占悬停行预算
        if (!hasMastitis && causes.Count == 0 && risk < 0.01f)
            return null;

        TaggedString header = "EM.RiskHeader".Translate(risk.ToStringPercent());
        if (hasMastitis || risk >= 0.6f)
            header = header.Colorize(ColorLibrary.RedReadable);
        else if (risk >= 0.3f)
            header = header.Colorize(new Color(1f, 0.85f, 0.2f));

        var sb = new StringBuilder();
        sb.AppendLine(header);
        if (causes.Count == 0)
            sb.AppendLine("EM.RiskNone".Translate());
        else
            foreach (string c in causes)
                sb.AppendLine("  · " + c);

        // 风险 < 30% 且未患乳腺炎时不显示建议；触发时仅拼实际命中原因
        if (risk >= 0.3f || hasMastitis)
        {
            var advice = new List<string>();
            if (longProg >= 0.01f)
                advice.Add("EM.RiskAdviceMilk".Translate());
            if (hyg >= 0.15f)
                advice.Add("EM.RiskAdviceHygiene".Translate());
            if (injury)
                advice.Add("EM.RiskAdviceInjury".Translate());
            // 已有乳腺炎，或炎症达「高」档（I/crit≥30%）才建议药膏
            if (hasMastitis || highInflammation)
                advice.Add("EM.RiskAdviceSalve".Translate());
            if (advice.Count > 0)
                sb.Append("EM.RiskAdvice".Translate(string.Join(" · ", advice)));
        }

        return sb.ToString().TrimEnd();
    }

    public static string BuildAlertLine(Pawn p)
    {
        var comp = p.CompEquallyMilkable();
        float maxF = Mathf.Max(0.01f, comp?.maxFullness ?? 1f);
        float ratio = (comp?.Fullness ?? 0f) / maxF;
        float risk = EstimateRisk01(p, comp, p.LactatingHediffComp());
        return "EM.AlertNearOverflowLine".Translate(
            p.LabelShortCap,
            ratio.ToStringPercent(),
            risk.ToStringPercent());
    }
}
