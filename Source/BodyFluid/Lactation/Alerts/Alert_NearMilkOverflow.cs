using System.Collections.Generic;
using System.Text;
using BodyFluid.Core;
using BodyFluid.RJW;
using RimWorld;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>泌乳池接近撑大/胀满，或乳腺炎风险偏高时提示。</summary>
public class Alert_NearMilkOverflow : Alert
{
    static readonly List<BreastPoolEntry> ConsiderPoolScratch = new(8);
    readonly List<Pawn> culprits = new();
    int cachedTick = -1;
    int cachedMapId = -1;
    bool cachedActive;

    public Alert_NearMilkOverflow()
    {
        defaultPriority = AlertPriority.Medium;
    }

    public override string GetLabel() => "BodyFluid.AlertNearOverflowLabel".Translate();

    public override TaggedString GetExplanation()
    {
        var sb = new StringBuilder();
        sb.AppendLine("BodyFluid.AlertNearOverflowDesc".Translate());
        foreach (Pawn p in culprits)
            sb.AppendLine("  - " + MilkRiskTipHelper.BuildAlertLine(p));
        return sb.ToString();
    }

    public override AlertReport GetReport()
    {
        Map map = Find.CurrentMap;
        if (map == null)
        {
            culprits.Clear();
            cachedTick = -1;
            return AlertReport.Inactive;
        }
        int now = Find.TickManager.TicksGame;
        if (cachedTick >= 0 && now >= cachedTick && now - cachedTick < 120 && cachedMapId == map.uniqueID)
            return cachedActive ? AlertReport.CulpritsAre(culprits) : AlertReport.Inactive;

        culprits.Clear();
        List<Pawn> colonists = PawnsFinder.AllMaps_FreeColonistsSpawned;
        for (int i = 0; i < colonists.Count; i++)
            Consider(colonists[i]);
        List<Pawn> prisoners = PawnsFinder.AllMaps_PrisonersOfColonySpawned;
        for (int i = 0; i < prisoners.Count; i++)
            Consider(prisoners[i]);
        // BUG-10：补充殖民地奴隶（1.7 无 AllMaps_SlavesOfColonySpawned，改为过滤 IsSlaveOfColony）。
        foreach (Pawn p in PawnsFinder.AllMaps_Spawned)
            if (p.IsSlaveOfColony) Consider(p);
        cachedTick = now;
        cachedMapId = map.uniqueID;
        cachedActive = culprits.Count > 0;
        return cachedActive ? AlertReport.CulpritsAre(culprits) : AlertReport.Inactive;
    }

    void Consider(Pawn p)
    {
        if (p == null || !p.IsLactating() || !p.IsMilkable()) return;
        var comp = p.Comp_BodyFluidMilkable();
        if (comp == null) return;
        float maxF = Mathf.Max(0.01f, comp.maxFullness);
        float ratio = comp.Fullness / maxF;
        p.GetBreastPoolEntries(ConsiderPoolScratch);
        var entries = ConsiderPoolScratch;
        bool anyOverflowSide = false;
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i].Capacity <= 1e-4f) continue;
            if (!entries[i].AutoStopWithoutOverflow)
            {
                anyOverflowSide = true;
                break;
            }
        }
        bool engorged = BodyFluidDefOf.BodyFluid_BreastsEngorged != null
            && p.health?.hediffSet?.HasHediff(BodyFluidDefOf.BodyFluid_BreastsEngorged) == true;
        // 溢出累计量仅在仍偏满时参与警报，避免挤空后残留累计量永久挂警
        bool overflowNear = ratio >= 0.5f
            && comp.OverflowAccumulator >= PoolModelConstants.OverflowFilthThreshold * 0.5f;
        // 没有会溢出的有效侧时不报溢出项；仍有易感侧时保留乳腺炎风险提示
        bool overflowRisk = !MilkBreastContainmentHelper.BlocksExternalMilkSpill(p)
            && anyOverflowSide && (ratio >= 0.9f || engorged || overflowNear);
        bool hasMastitis = BodyFluidDefOf.BodyFluid_Mastitis != null
            && p.health?.hediffSet?.HasHediff(BodyFluidDefOf.BodyFluid_Mastitis) == true;
        bool mastitisRisk = hasMastitis
            || (entries.Count > 0
                && RJWBreastTypeProfile.AggregateAnyMastitisSusceptible(entries)
                && MilkRiskTipHelper.EstimateRisk01(p, comp, p.LactatingHediffComp()) >= 0.55f);
        if (overflowRisk || mastitisRisk)
            culprits.Add(p);
    }
}
