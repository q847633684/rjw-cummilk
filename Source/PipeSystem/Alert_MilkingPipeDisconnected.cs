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

	public override string GetLabel() => "EM.AlertPipeDisconnectedLabel".Translate();

	public override TaggedString GetExplanation()
	{
		var sb = new StringBuilder();
		sb.AppendLine("EM.AlertPipeDisconnectedDesc".Translate());
		foreach (Thing t in culprits)
			sb.AppendLine("  - " + t.LabelCap);
		return sb.ToString();
	}

	public override AlertReport GetReport()
	{
		culprits.Clear();
		Map map = Find.CurrentMap;
		if (map == null) return AlertReport.Inactive;

		PipeNetDef milkNet = DefDatabase<PipeNetDef>.GetNamedSilentFail("EM_MilkNet");
		if (milkNet == null) return AlertReport.Inactive;

		bool anyLactatingAnimal = false;
		foreach (Pawn p in map.mapPawns.AllPawnsSpawned)
		{
			if (p.Faction != Faction.OfPlayer) continue;
			if (p.RaceProps.Humanlike) continue;
			if (p.IsLactating() && p.IsMilkable())
			{
				anyLactatingAnimal = true;
				break;
			}
		}
		if (!anyLactatingAnimal) return AlertReport.Inactive;

		foreach (Thing t in map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingArtificial))
		{
			if (t is not Building_Milking milking) continue;
			if (!milking.Spawned) continue;
			if (!milking.IsConnectedToPipeNetStorage(milkNet))
				culprits.Add(milking);
		}
		return AlertReport.CulpritsAre(culprits);
	}
}
