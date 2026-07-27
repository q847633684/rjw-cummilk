using MilkCum.Core;
using MilkCum.Core.Settings;
using RimWorld;
using Verse;

namespace MilkCum.Fluids.Lactation.Helpers;

/// <summary>哺乳公开 vs 私密：旁观成人时给产主短记忆（ADR-010）。</summary>
public static class NursingPrivacyHelper
{
	private const float ObserveRadius = 8f;

	public static void TryApplyAfterBreastfeed(Pawn feeder, Pawn baby)
	{
		if (!MilkCumSettings.enableNursingPrivacyMood) return;
		if (feeder?.needs?.mood?.thoughts?.memories == null || baby == null) return;
		if (feeder.MapHeld == null) return;
		bool anyAdultWatcher = false;
		foreach (Pawn p in feeder.MapHeld.mapPawns.AllPawnsSpawned)
		{
			if (p == null || p == feeder || p == baby || p.Destroyed) continue;
			if (!p.RaceProps.Humanlike || !p.IsAdult()) continue;
			if (p.PositionHeld.DistanceTo(feeder.PositionHeld) > ObserveRadius) continue;
			if (!GenSight.LineOfSight(feeder.PositionHeld, p.PositionHeld, feeder.MapHeld)) continue;
			anyAdultWatcher = true;
			break;
		}
		if (!anyAdultWatcher) return;
		bool shameless = false;
		if (feeder.story?.traits?.allTraits != null)
		{
			foreach (Trait t in feeder.story.traits.allTraits)
			{
				string n = t?.def?.defName;
				if (n == null) continue;
				if (n is "Nudist" or "Masochist" or "Bloodlust" or "Psychopath")
				{
					shameless = true;
					break;
				}
			}
		}
		ThoughtDef def = shameless ? MilkCumDefOf.EM_NursingObserved_Shameless : MilkCumDefOf.EM_NursingObserved;
		if (def != null)
			feeder.needs.mood.thoughts.memories.TryGainMemory(def);
	}
}
