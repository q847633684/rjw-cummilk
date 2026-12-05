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

/// <summary>殖民者/囚犯等泌乳池接近撑大或已胀满时提示，避免突然溢出污物。</summary>
public class Alert_NearMilkOverflow : Alert
{
	readonly List<Pawn> culprits = new();

	public Alert_NearMilkOverflow()
	{
		defaultPriority = AlertPriority.Medium;
	}

	public override string GetLabel() => "EM.AlertNearOverflowLabel".Translate();

	public override TaggedString GetExplanation()
	{
		var sb = new StringBuilder();
		sb.AppendLine("EM.AlertNearOverflowDesc".Translate());
		foreach (Pawn p in culprits)
			sb.AppendLine("  - " + p.LabelShortCap);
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
			var comp = p.CompEquallyMilkable();
			if (comp == null) continue;
			float maxF = Mathf.Max(0.01f, comp.maxFullness);
			float ratio = comp.Fullness / maxF;
			bool engorged = EMDefOf.EM_BreastsEngorged != null
				&& p.health?.hediffSet?.HasHediff(EMDefOf.EM_BreastsEngorged) == true;
			if (ratio >= 0.9f || engorged || comp.OverflowAccumulator >= PoolModelConstants.OverflowFilthThreshold * 0.5f)
				culprits.Add(p);
		}
		return AlertReport.CulpritsAre(culprits);
	}
}
