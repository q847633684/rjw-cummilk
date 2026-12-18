using System.Collections.Generic;
using System.Text;
using MilkCum.Core;
using MilkCum.Milk.Helpers;
using PipeSystem;
using RimWorld;
using Verse;

namespace MilkCum.PipeSystem;

/// <summary>有挤奶台但未接到牛奶管网储存时提示（动物奶进管道；人奶仍落格）。</summary>
public class Alert_MilkingPipeDisconnected : Alert
{
    readonly List<Thing> culprits = new();

    public Alert_MilkingPipeDisconnected()
    {
        defaultPriority = AlertPriority.Medium;
    }

    public override string GetLabel() => "MilkCum.AlertPipeDisconnectedLabel".Translate();

    public override TaggedString GetExplanation()
    {
        var sb = new StringBuilder();
        sb.AppendLine("MilkCum.AlertPipeDisconnectedDesc".Translate());
        foreach (Thing t in culprits)
            sb.AppendLine("  - " + t.LabelCap);
        return sb.ToString();
    }

    public override AlertReport GetReport()
    {
        culprits.Clear();
        if (!BuiltInPipeSystemToggle.IsEnabled) return AlertReport.Inactive;
        Map map = Find.CurrentMap;
        if (map == null) return AlertReport.Inactive;

        PipeNetDef milkNet = DefDatabase<PipeNetDef>.GetNamedSilentFail("MilkCum_MilkNet");
        if (milkNet == null) return AlertReport.Inactive;

        // OPT-06：先检查挤奶台数量（便宜），无台直接不活跃，避免白扫全图 Pawn。
        bool anyMilking = false;
        foreach (Building_Milking milking in map.listerBuildings.AllBuildingsColonistOfClass<Building_Milking>())
        {
            if (milking.Spawned && milking.def == MilkCumDefOf.MilkCum_AnimalMilkingStation)
            {
                anyMilking = true;
                break;
            }
        }
        if (!anyMilking) return AlertReport.Inactive;

        // 仅当存在会产「动物奶管网」产物的可挤单位时才警报（排除人类/机械体；人奶本就不进 MilkCum_MilkNet）
        bool anyPipeMilkAnimal = false;
        foreach (Pawn p in map.mapPawns.AllPawnsSpawned)
        {
            if (p.Faction != Faction.OfPlayer) continue;
            if (p.RaceProps.Humanlike || p.RaceProps.IsMechanoid) continue;
            if (!p.IsLactating() || !p.IsMilkable()) continue;
            ThingDef milk = p.MilkDef();
            if (milk == null || milk != DefDatabase<ThingDef>.GetNamedSilentFail("Milk")) continue;
            anyPipeMilkAnimal = true;
            break;
        }
        if (!anyPipeMilkAnimal) return AlertReport.Inactive;

        foreach (Building_Milking milking in map.listerBuildings.AllBuildingsColonistOfClass<Building_Milking>())
        {
            if (!milking.Spawned || milking.def != MilkCumDefOf.MilkCum_AnimalMilkingStation) continue;
            if (!milking.IsConnectedToPipeNetStorage(milkNet))
                culprits.Add(milking);
        }
        return AlertReport.CulpritsAre(culprits);
    }
}
