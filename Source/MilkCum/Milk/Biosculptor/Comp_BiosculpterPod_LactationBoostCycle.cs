using MilkCum.Core;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;

namespace MilkCum.Milk.Biosculptor;

/// <summary>Ideology 雕塑舱「泌乳调理」：只增加少量回乳储备 U，并略增容量适应。</summary>
public class Comp_BiosculpterPod_LactationBoostCycle : CompBiosculpterPod_Cycle
{
    public new CompProperties_BiosculpterPod_LactationBoostCycle Props =>
        (CompProperties_BiosculpterPod_LactationBoostCycle)props;

    public override void CycleCompleted(Pawn occupant)
    {
        if (occupant == null || !occupant.ageTracker.Adult || !occupant.IsMilkable()) return;
        if (!occupant.IsLactating())
            occupant.health.GetOrAddHediff(HediffDefOf.Lactating, occupant.GetBreastOrChestPart());
        var comp = occupant.LactatingHediffComp();
        comp?.AddLactationBias(Props.lactationBias);
        occupant.CompMilkCumMilkable()?.AddCapacityAdaptation(Props.capacityAdaptation);
        if (occupant.needs?.mood?.thoughts?.memories != null)
        {
            var thought = DefDatabase<ThoughtDef>.GetNamedSilentFail("MilkCum_Biosculpter_LactationBoosted");
            if (thought != null)
                occupant.needs.mood.thoughts.memories.TryGainMemory(thought);
        }
    }
}
