using MilkCum.Core;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;

namespace MilkCum.Milk.Biosculptor;

/// <summary>Ideology 雕塑舱「泌乳调理」：一次性抬 L 并略增容量适应。</summary>
public class Comp_BiosculpterPod_LactationBoostCycle : CompBiosculpterPod_Cycle
{
	public new CompProperties_BiosculpterPod_LactationBoostCycle Props =>
		(CompProperties_BiosculpterPod_LactationBoostCycle)props;

	public override void CycleCompleted(Pawn occupant)
	{
		if (occupant == null || !occupant.ageTracker.Adult) return;
		if (!occupant.IsLactating())
		{
			var lact = HediffMaker.MakeHediff(HediffDefOf.Lactating, occupant);
			occupant.health.AddHediff(lact);
		}
		var comp = occupant.LactatingHediffComp();
		comp?.AddLactationBias(Props.lactationBias);
		occupant.CompEquallyMilkable()?.AddCapacityAdaptation(Props.capacityAdaptation);
		if (occupant.needs?.mood?.thoughts?.memories != null)
		{
			var thought = DefDatabase<ThoughtDef>.GetNamedSilentFail("EM_Biosculpter_LactationBoosted");
			if (thought != null)
				occupant.needs.mood.thoughts.memories.TryGainMemory(thought);
		}
	}
}
