using System.Collections.Generic;
using System.Linq;
using System.Text;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Alerts;

/// <summary>泌乳池接近撑大/胀满，或乳腺炎风险偏高时提示。</summary>
public class Alert_NearMilkOverflow : Alert
{
    readonly List<Pawn> culprits = new();

    public Alert_NearMilkOverflow()
    {
        defaultPriority = AlertPriority.Medium;
    }

    public override string GetLabel() => "MilkCum.AlertNearOverflowLabel".Translate();

    public override TaggedString GetExplanation()
    {
        var sb = new StringBuilder();
        sb.AppendLine("MilkCum.AlertNearOverflowDesc".Translate());
        foreach (Pawn p in culprits)
            sb.AppendLine("  - " + MilkRiskTipHelper.BuildAlertLine(p));
        return sb.ToString();
    }

    public override AlertReport GetReport()
    {
        culprits.Clear();
        if (Find.CurrentMap == null) return AlertReport.Inactive;
        foreach (Pawn p in PawnsFinder.AllMaps_FreeColonistsSpawned
            .Concat(PawnsFinder.AllMaps_PrisonersOfColonySpawned))
        {
            if (!p.IsLactating() || !p.IsMilkable()) continue;
            var comp = p.CompMilkCumMilkable();
            if (comp == null) continue;
            float maxF = Mathf.Max(0.01f, comp.maxFullness);
            float ratio = comp.Fullness / maxF;
            bool engorged = MilkCumDefOf.MilkCum_BreastsEngorged != null
                && p.health?.hediffSet?.HasHediff(MilkCumDefOf.MilkCum_BreastsEngorged) == true;
            float risk = MilkRiskTipHelper.EstimateRisk01(p, comp, p.LactatingHediffComp());
            // 溢出累计量仅在仍偏满时参与警报，避免挤空后残留累计量永久挂警
            bool overflowNear = ratio >= 0.5f
                && comp.OverflowAccumulator >= PoolModelConstants.OverflowFilthThreshold * 0.5f;
            if (ratio >= 0.9f || engorged || overflowNear || risk >= 0.55f)
                culprits.Add(p);
        }
        return AlertReport.CulpritsAre(culprits);
    }
}
