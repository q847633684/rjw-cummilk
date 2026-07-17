using System.Collections.Generic;
using MilkCum.Core.Settings;
using RimWorld;
using Verse;

namespace MilkCum.CattleConditioning.Ideo;

/// <summary>YAMM Captives：按战俘/奴隶是否达 Lactator（L≥0.5）给 Ideo 心情。</summary>
public static class McCaptivesUtility
{
	public static int CountNotLactator(IEnumerable<Pawn> pawns, out int notLactatingCount, bool includeMale, bool includeFemale)
	{
		int notLactator = 0;
		notLactatingCount = 0;
		if (pawns == null)
			return 0;
		foreach (Pawn p in pawns)
		{
			if (p == null)
				continue;
			bool bearer = McIdeoLactationUtility.IsChildbearer(p);
			if (bearer ? !includeFemale : !includeMale)
				continue;
			if (!p.health.hediffSet.HasHediff(HediffDefOf.Lactating))
			{
				notLactator++;
				notLactatingCount++;
				continue;
			}
			if (!McCattleRitualEligibility.IsLactatorForRitual(p))
				notLactator++;
		}
		return notLactator;
	}

	public static ThoughtState Evaluate(Pawn observer, IEnumerable<Pawn> targets, bool includeMale, bool includeFemale)
	{
		if (!MilkCumSettings.cattleConditioningSystemEnabled || observer?.Map == null)
			return ThoughtState.Inactive;
		var list = new List<Pawn>();
		foreach (Pawn p in targets)
		{
			if (p == null) continue;
			bool bearer = McIdeoLactationUtility.IsChildbearer(p);
			if (bearer ? !includeFemale : !includeMale)
				continue;
			list.Add(p);
		}
		if (list.Count <= 0)
			return ThoughtState.Inactive;

		int notLactator = CountNotLactator(list, out int notLactating, includeMale, includeFemale);
		if (notLactator <= 0)
			return ThoughtState.ActiveAtStage(2);
		if (ExpectationsUtility.CurrentExpectationFor(observer).order < ExpectationDefOf.Moderate.order)
			return ThoughtState.Inactive;
		if (notLactating > 0)
			return ThoughtState.ActiveAtStage(0);
		return ThoughtState.ActiveAtStage(1);
	}
}

public class ThoughtWorker_MC_CaptivesPrisoners : ThoughtWorker_Precept
{
	protected virtual bool IncludeMale => true;
	protected virtual bool IncludeFemale => true;

	protected override ThoughtState ShouldHaveThought(Pawn p) =>
		McCaptivesUtility.Evaluate(p, p.Map?.mapPawns.PrisonersOfColonySpawned, IncludeMale, IncludeFemale);
}

public class ThoughtWorker_MC_CaptivesPrisoners_MaleOnly : ThoughtWorker_MC_CaptivesPrisoners
{
	protected override bool IncludeFemale => false;
}

public class ThoughtWorker_MC_CaptivesPrisoners_FemaleOnly : ThoughtWorker_MC_CaptivesPrisoners
{
	protected override bool IncludeMale => false;
}

public class ThoughtWorker_MC_CaptivesSlaves : ThoughtWorker_Precept
{
	protected virtual bool IncludeMale => true;
	protected virtual bool IncludeFemale => true;

	protected override ThoughtState ShouldHaveThought(Pawn p) =>
		McCaptivesUtility.Evaluate(p, p.Map?.mapPawns.SlavesOfColonySpawned, IncludeMale, IncludeFemale);
}

public class ThoughtWorker_MC_CaptivesSlaves_MaleOnly : ThoughtWorker_MC_CaptivesSlaves
{
	protected override bool IncludeFemale => false;
}

public class ThoughtWorker_MC_CaptivesSlaves_FemaleOnly : ThoughtWorker_MC_CaptivesSlaves
{
	protected override bool IncludeMale => false;
}

public class ThoughtWorker_MC_CaptivesPrisonersAndSlaves : ThoughtWorker_Precept
{
	protected virtual bool IncludeMale => true;
	protected virtual bool IncludeFemale => true;

	protected override ThoughtState ShouldHaveThought(Pawn p)
	{
		if (p?.Map == null)
			return ThoughtState.Inactive;
		var combined = new List<Pawn>();
		combined.AddRange(p.Map.mapPawns.PrisonersOfColonySpawned);
		combined.AddRange(p.Map.mapPawns.SlavesOfColonySpawned);
		return McCaptivesUtility.Evaluate(p, combined, IncludeMale, IncludeFemale);
	}
}

public class ThoughtWorker_MC_CaptivesPrisonersAndSlaves_MaleOnly : ThoughtWorker_MC_CaptivesPrisonersAndSlaves
{
	protected override bool IncludeFemale => false;
}

public class ThoughtWorker_MC_CaptivesPrisonersAndSlaves_FemaleOnly : ThoughtWorker_MC_CaptivesPrisonersAndSlaves
{
	protected override bool IncludeMale => false;
}
