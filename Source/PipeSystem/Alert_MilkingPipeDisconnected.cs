using System.Collections.Generic;
using System.Text;
using BodyFluid.Core;
using PipeSystem;
using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.PipeSystem;

/// <summary>有挤奶台但未接到牛奶管网储存时提示（动物奶进管道；人奶仍落格）。</summary>
public class Alert_MilkingPipeDisconnected : Alert
{
    static PipeNetDef _milkNetDef;
    static bool _milkNetResolved;
    static ThingDef _vanillaMilkDef;
    static bool _vanillaMilkResolved;

    readonly List<Thing> culprits = new();
    readonly List<Building_Milking> stationBuf = new();

    static PipeNetDef MilkNetDef()
    {
        if (!_milkNetResolved)
        {
            _milkNetDef = DefDatabase<PipeNetDef>.GetNamedSilentFail("BodyFluid_MilkNet");
            _milkNetResolved = true;
        }
        return _milkNetDef;
    }

    static ThingDef VanillaMilkDef()
    {
        if (!_vanillaMilkResolved)
        {
            _vanillaMilkDef = DefDatabase<ThingDef>.GetNamedSilentFail("Milk");
            _vanillaMilkResolved = true;
        }
        return _vanillaMilkDef;
    }

    public Alert_MilkingPipeDisconnected()
    {
        defaultPriority = AlertPriority.Medium;
    }

    public override string GetLabel() => "BodyFluid.AlertPipeDisconnectedLabel".Translate();

    public override TaggedString GetExplanation()
    {
        var sb = new StringBuilder();
        sb.AppendLine("BodyFluid.AlertPipeDisconnectedDesc".Translate());
        foreach (Thing t in culprits)
            sb.AppendLine("  - " + t.LabelCap);
        return sb.ToString();
    }

    public override AlertReport GetReport()
    {
        culprits.Clear();
        stationBuf.Clear();
        if (!BuiltInPipeSystemToggle.IsEnabled) return AlertReport.Inactive;
        Map map = Find.CurrentMap;
        if (map == null) return AlertReport.Inactive;

        PipeNetDef milkNet = MilkNetDef();
        if (milkNet == null) return AlertReport.Inactive;

        // 单次遍历收集所有己方动物挤奶站；无台直接返回，避免白扫全图 Pawn。
        foreach (Building_Milking milking in map.listerBuildings.AllBuildingsColonistOfClass<Building_Milking>())
        {
            if (milking.Spawned && milking.def == BodyFluidDefOf.BodyFluid_AnimalMilkingStation)
                stationBuf.Add(milking);
        }
        if (stationBuf.Count == 0) return AlertReport.Inactive;

        ThingDef vanillaMilk = VanillaMilkDef();
        if (vanillaMilk == null) return AlertReport.Inactive;

        // 仅当存在会产「动物奶管网」产物的可挤单位时才警报（排除人类/机械体；人奶本就不进 BodyFluid_MilkNet）
        bool anyPipeMilkAnimal = false;
        foreach (Pawn p in map.mapPawns.AllPawnsSpawned)
        {
            if (p.Faction != Faction.OfPlayer) continue;
            if (p.RaceProps.Humanlike || p.RaceProps.IsMechanoid) continue;
            if (!p.IsLactating() || !p.IsMilkable()) continue;
            if (p.MilkDef() != vanillaMilk) continue;
            anyPipeMilkAnimal = true;
            break;
        }
        if (!anyPipeMilkAnimal) return AlertReport.Inactive;

        for (int i = 0; i < stationBuf.Count; i++)
        {
            Building_Milking milking = stationBuf[i];
            if (!milking.IsConnectedToPipeNetStorage(milkNet))
                culprits.Add(milking);
        }
        return AlertReport.CulpritsAre(culprits);
    }
}
