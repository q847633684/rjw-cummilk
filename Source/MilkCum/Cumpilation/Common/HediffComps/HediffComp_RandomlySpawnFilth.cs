using Cumpilation.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using RimWorld;
using rjw;
using Verse;
using Cumpilation.Gathering;

namespace Cumpilation.Common;

public class HediffCompProperties_RandomlySpawnFilth : HediffCompProperties_PartTargetting
{
    public int ticksBetweenCheck;
    public float chanceToSpawn;

    /// <summary>
    /// Scale the chance based on severity. If Chance is 50% and Severity is 50%, then there is a 25% final chance.
    /// </summary>
    public bool chanceBasedOnSeverity = false;
    /// <summary>
    /// Only try to spawn filth if the current stage is higher than the specified number.
    /// </summary>
    public int onlyAtStagesHigherThan = int.MinValue;


    public HediffCompProperties_RandomlySpawnFilth() => this.compClass = typeof(HediffComp_RandomlySpawnFilth);

}

//Used in Oscillation HeDiffs.
public class HediffComp_RandomlySpawnFilth : HediffComp
{

    public HediffCompProperties_RandomlySpawnFilth Props => (HediffCompProperties_RandomlySpawnFilth)this.props;


    public override void CompPostTickInterval(ref float severityAdjustment, int delta)
    {
        base.CompPostTickInterval(ref severityAdjustment, delta);

        if (parent.pawn == null || parent.pawn.Map == null) return;
        if (!parent.pawn.IsHashIntervalTick(Props.ticksBetweenCheck,delta)) return;

        // RISK-03：stages 可能为 null；随机数改用 Verse.Rand。
        if ((parent.def.stages?.Count ?? 0) > 0 || Props.onlyAtStagesHigherThan > 0)
            if (parent.CurStageIndex <= Props.onlyAtStagesHigherThan)
                return;

        foreach (var sexPart in Props.GetSexPartHediffs(parent.pawn))
        {
            float chance = Props.chanceToSpawn * (Props.chanceBasedOnSeverity ? parent.Severity : 1.0f);

            if (Rand.Value < chance 
                && sexPart.GetPartComp().Fluid != null 
                && sexPart.GetPartComp().Fluid.filth != null)
            {
                var fluid = sexPart.GetPartComp().Fluid;
                FilthMaker.TryMakeFilth(parent.pawn.PositionHeld, parent.pawn.Map, fluid.filth);
                FilthProducerRegistry.Record(parent.pawn.Map, parent.pawn.PositionHeld, fluid.filth, parent.pawn);
            }
        }
    }
}
