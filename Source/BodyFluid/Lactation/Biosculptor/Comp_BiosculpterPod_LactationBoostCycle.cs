using RimWorld;
using BodyFluid.Core;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

public class CompProperties_BiosculpterPod_LactationBoostCycle : CompProperties_BiosculpterPod_BaseCycle
{
    /// <summary>完成后加到 L 的量。</summary>
    public float lactationBias = 0.35f;
    /// <summary>完成后加到容量适应的量（绝对池单位）。</summary>
    public float capacityAdaptation = 0.15f;

    public CompProperties_BiosculpterPod_LactationBoostCycle() =>
        compClass = typeof(Comp_BiosculpterPod_LactationBoostCycle);
}

/// <summary>Ideology 雕塑舱「泌乳调理」：只增加少量回乳储备 U，并略增容量适应。</summary>
public class Comp_BiosculpterPod_LactationBoostCycle : CompBiosculpterPod_Cycle
{
    /// <summary>RISK-06：查表缓存，避免每次完成周期都做 DefDatabase 字符串查找。</summary>
    static ThoughtDef _boostedThought;
    static ThoughtDef BoostedThought => _boostedThought ??= DefDatabase<ThoughtDef>.GetNamedSilentFail("BodyFluid_Biosculpter_LactationBoosted");

    public new CompProperties_BiosculpterPod_LactationBoostCycle Props =>
        (CompProperties_BiosculpterPod_LactationBoostCycle)props;

    public override void CycleCompleted(Pawn occupant)
    {
        // RISK-06：ageTracker 判空。
        if (occupant == null || !occupant.IsMilkable()) return;
        if (!occupant.IsLactating())
            occupant.health.GetOrAddHediff(HediffDefOf.Lactating, occupant.GetBreastOrChestPart());
        var comp = occupant.LactatingHediffComp();
        comp?.AddLactationBias(Props.lactationBias);
        occupant.Comp_BodyFluidMilkable()?.AddCapacityAdaptation(Props.capacityAdaptation);
        if (occupant.needs?.mood?.thoughts?.memories != null)
        {
            var thought = BoostedThought;
            if (thought != null)
                occupant.needs.mood.thoughts.memories.TryGainMemory(thought);
        }
    }
}
