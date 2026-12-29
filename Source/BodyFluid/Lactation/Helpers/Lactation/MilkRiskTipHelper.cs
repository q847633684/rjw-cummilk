using System.Collections.Generic;
using System.Text;
using BodyFluid.Core;
using RimWorld;
using UnityEngine;
using Verse;
using BodyFluid.Compat;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>乳腺炎/满池风险可读摘要，供健康悬停与警报使用。</summary>
public static class MilkRiskTipHelper
{
    static readonly List<BreastPoolEntry> RiskTipPoolScratch = new(8);

    public const int LongFullTicksThreshold = 60000;

    public static float GetLongFullProgress(Comp_BodyFluidMilkable comp)
    {
        if (comp == null) return 0f;
        return Mathf.Clamp01(comp.TicksFullPool / (float)LongFullTicksThreshold);
    }

    public static float GetHygieneRisk(Pawn pawn) =>
        pawn == null ? 0f : DubsBadHygieneCompat.GetHygieneRiskFactorForMastitis(pawn);

    public static bool HasBreastInjury(Pawn pawn) =>
        Comp_BodyFluidMilkable.HasTorsoOrBreastInjury(pawn);

    /// <summary>粗略「风险档」0～1，仅用于提示，不替代 MTB。</summary>
    public static float EstimateRisk01(Pawn pawn, Comp_BodyFluidMilkable comp, HediffComp_BodyFluidLactating lact)
    {
        if (!BodyFluidSettings.allowMastitis || pawn == null || !pawn.IsLactating()) return 0f;
        float r = 0f;
        r += GetLongFullProgress(comp) * 0.45f;
        // 与 causes 列表同门槛：hygiene < 0.15 不计入风险分
        float hyg = GetHygieneRisk(pawn);
        if (hyg >= 0.15f)
            r += Mathf.Clamp01(hyg) * 0.35f;
        if (HasBreastInjury(pawn)) r += 0.25f;
        if (BodyFluidSettings.enableInflammationModel && lact != null)
        {
            float crit = lact.GetEffectiveInflammationCrit();
            r = Mathf.Max(r, Mathf.Clamp01(lact.CurrentInflammation / crit) * 0.7f);
        }
        if (pawn.health?.hediffSet?.HasHediff(BodyFluidDefOf.BodyFluid_Mastitis) == true)
            r = Mathf.Max(r, 0.85f);
        return Mathf.Clamp01(r);
    }

    static Pawn _riskCachePawn;
    static int _riskCacheTick = -1;
    static string _riskCacheResult;

    public static void ClearTransientCaches()
    {
        _riskCachePawn = null;
        _riskCacheTick = -1;
        _riskCacheResult = null;
    }

    /// <summary>OPT-01：按 (Pawn, tick) 快照缓存，悬停帧内复用。</summary>
    public static string BuildRiskTipBlock(Pawn pawn)
    {
        if (pawn == null) return null;
        int now = Find.TickManager != null ? Find.TickManager.TicksGame : -1;
        if (pawn == _riskCachePawn && now == _riskCacheTick)
            return _riskCacheResult;
        _riskCachePawn = pawn;
        _riskCacheTick = now;
        _riskCacheResult = BuildRiskTipBlockInner(pawn);
        return _riskCacheResult;
    }

    static string BuildRiskTipBlockInner(Pawn pawn)
    {
        if (pawn == null || !BodyFluidSettings.allowMastitis || !pawn.IsLactating())
            return null;
        var comp = pawn.Comp_BodyFluidMilkable();
        var lact = pawn.LactatingHediffComp();
        bool hasMastitis = pawn.health?.hediffSet?.HasHediff(BodyFluidDefOf.BodyFluid_Mastitis) == true;
        float longProg = GetLongFullProgress(comp);
        float hyg = GetHygieneRisk(pawn);
        bool injury = HasBreastInjury(pawn);
        bool highInflammation = false;
        bool missingAllNipples = pawn.HasRealBreastLeafParts() && !pawn.HasAnyIntactNipple();

        var causes = new List<string>();
        if (missingAllNipples)
            causes.Add("BodyFluid.RiskCauseMissingNipples".Translate());
        if (longProg >= 0.01f)
            causes.Add("BodyFluid.RiskCauseLongFull".Translate(longProg.ToStringPercent()));
        if (hyg >= 0.15f)
            causes.Add("BodyFluid.RiskCauseHygiene".Translate(hyg.ToStringPercent()));
        if (injury)
            causes.Add("BodyFluid.RiskCauseInjury".Translate());
        if (BodyFluidSettings.enableInflammationModel && lact != null && lact.CurrentInflammation > 0.01f)
        {
            float crit = lact.GetEffectiveInflammationCrit();
            highInflammation = lact.CurrentInflammation / crit >= 0.3f;
            causes.Add("BodyFluid.RiskCauseInflammation".Translate(
                lact.CurrentInflammation.ToString("F2"),
                crit.ToString("F2")));
        }
        if (hasMastitis)
        {
            string sideLabel = FormatInflamedSides(comp);
            causes.Add(string.IsNullOrEmpty(sideLabel)
                ? "BodyFluid.RiskHasMastitis".Translate()
                : "BodyFluid.RiskHasMastitisSide".Translate(sideLabel));
        }

        float risk = EstimateRisk01(pawn, comp, lact);
        // 无因、无乳腺炎、风险≈0：不占悬停行预算
        if (!hasMastitis && causes.Count == 0 && risk < 0.01f)
            return null;

        TaggedString header = "BodyFluid.RiskHeader".Translate(risk.ToStringPercent());
        if (hasMastitis || risk >= 0.6f)
            header = header.Colorize(ColorLibrary.RedReadable);
        else if (risk >= 0.3f)
            header = header.Colorize(new Color(1f, 0.85f, 0.2f));

        var sb = new StringBuilder();
        sb.AppendLine(header);
        if (causes.Count == 0)
            sb.AppendLine("BodyFluid.RiskNone".Translate());
        else
            foreach (string c in causes)
                sb.AppendLine("  · " + c);

        // 风险 < 30% 且未患乳腺炎且未双乳头缺失时不显示建议；触发时仅拼实际命中原因
        if (risk >= 0.3f || hasMastitis || missingAllNipples)
        {
            var advice = new List<string>();
            if (missingAllNipples)
                advice.Add("BodyFluid.RiskAdviceMissingNipples".Translate());
            else if (longProg >= 0.01f)
                advice.Add("BodyFluid.RiskAdviceMilk".Translate());
            if (hyg >= 0.15f)
                advice.Add("BodyFluid.RiskAdviceHygiene".Translate());
            if (injury)
                advice.Add("BodyFluid.RiskAdviceInjury".Translate());
            // 已有乳腺炎，或炎症达「高」档（I/crit≥30%）才建议药膏
            if (hasMastitis || highInflammation)
                advice.Add("BodyFluid.RiskAdviceSalve".Translate());
            if (advice.Count > 0)
                sb.Append("BodyFluid.RiskAdvice".Translate(string.Join(" · ", advice)));
        }

        return sb.ToString().TrimEnd();
    }

    /// <summary>炎侧短标签：左 / 右 / 左·右(2)…</summary>
    public static string FormatInflamedSides(Comp_BodyFluidMilkable comp)
    {
        if (comp?.MastitisInflamedSides == null || comp.MastitisInflamedSides.Count == 0) return null;
        var parts = new List<string>();
        foreach (string key in comp.MastitisInflamedSides)
        {
            if (string.IsNullOrEmpty(key)) continue;
            bool left = key.EndsWith("_L");
            int pairNum = 0;
            var pawn = comp.parent as Pawn;
            List<BreastPoolEntry> entries = null;
            if (pawn != null)
            {
                pawn.GetBreastPoolEntries(RiskTipPoolScratch);
                entries = RiskTipPoolScratch;
            }
            if (entries != null)
            {
                for (int i = 0; i < entries.Count; i++)
                {
                    if (entries[i].Key != key) continue;
                    pairNum = entries[i].PairIndex;
                    break;
                }
            }
            string side = left ? "BodyFluid.PoolLeftBreast".Translate() : "BodyFluid.PoolRightBreast".Translate();
            parts.Add(pairNum > 0 ? side + " (" + (pairNum + 1) + ")" : side.ToString());
        }
        return parts.Count == 0 ? null : string.Join(" · ", parts);
    }

    public static string BuildAlertLine(Pawn p)
    {
        var comp = p.Comp_BodyFluidMilkable();
        float maxF = Mathf.Max(0.01f, comp?.maxFullness ?? 1f);
        float ratio = (comp?.Fullness ?? 0f) / maxF;
        float risk = EstimateRisk01(p, comp, p.LactatingHediffComp());
        string line = "BodyFluid.AlertNearOverflowLine".Translate(
            p.LabelShortCap,
            ratio.ToStringPercent(),
            risk.ToStringPercent());
        if (p != null && p.HasRealBreastLeafParts() && !p.HasAnyIntactNipple())
            line += " · " + "BodyFluid.AlertMissingNipplesHint".Translate();
        return line;
    }
}
