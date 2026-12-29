using RimWorld;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;
using Verse.AI;
using Cumpilation.Gathering;

namespace Cumpilation.Cumflation;

public class JobDriver_VomitFluid : JobDriver_Vomit
{
    private int fluidTicksLeft;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref fluidTicksLeft, "fluidTicksLeft", 0);
    }

    public override bool CanBeginNowWhileLyingDown()
    {
        return true;
    }

    protected override IEnumerable<Toil> MakeNewToils()
    {
        Toil toil = new Toil();
        toil.initAction = delegate ()
        {
            if (this.pawn?.Map == null)
            {
                EndJobWith(JobCondition.Incompletable);
                return;
            }
            if (this.fluidTicksLeft <= 0)
            {
                this.fluidTicksLeft = Rand.Range(300, 600);
            }
            this.pawn.pather?.StopDead();
            for (int num = 0; num < 12; num++)
            {
                IntVec3 c = this.pawn.Position + GenAdj.AdjacentCellsAndInside[Rand.Range(0, 9)];
                if (c.InBounds(this.pawn.Map) && c.Standable(this.pawn.Map))
                {
                    this.job.targetA = c;
                    return;
                }
            }
            this.job.targetA = this.pawn.Position;
        };

        toil.tickAction = delegate ()
        {
            if (this.fluidTicksLeft % 150 == 149)
            {
                ThingDef filth = LookupRandomFilthDef(pawn);
                if (filth != null && this.pawn?.Map != null && this.job.targetA.IsValid && this.job.targetA.Cell.InBounds(this.pawn.Map))
                {
                    FilthMaker.TryMakeFilth(this.job.targetA.Cell, pawn.Map, filth);
                    FilthProducerRegistry.Record(pawn.Map, this.job.targetA.Cell, filth, pawn);
                }
            }
            this.fluidTicksLeft--;
            if (this.fluidTicksLeft <= 0)
            {
                base.ReadyForNextToil();
            }
        };
        toil.defaultCompleteMode = ToilCompleteMode.Never;
        toil.WithEffect(EffecterDefOf.Vomit, TargetIndex.A, new Color(100f, 100f, 100f, 0.5f));
        toil.PlaySustainerOrSound(() => SoundDefOf.Vomit, 1f);
        yield return toil;
        yield break;
    }

    /// <summary>
    /// Checks the pawns "Stuffed" Hediffs and returns a fitting FilthDef.
    /// If there is none, it'll return the normal Filth_Vomit.
    /// </summary>
    protected static ThingDef LookupRandomFilthDef(Pawn pawn)
    {
        if (pawn == null) return null;

        IEnumerable<Hediff> stuffingHediffs = StuffingUtility.GetAllSharedSeverityHediffsInPawn(pawn);
        if (stuffingHediffs == null || !stuffingHediffs.Any())
            return null;

        Hediff randomChosenHediff = stuffingHediffs.RandomElementByWeight(hed => hed.Severity);
        if (randomChosenHediff == null) return null;

        StuffingDef stuffDef = DefDatabase<StuffingDef>.AllDefs
            .FirstOrFallback(stuffingDef => stuffingDef.resultingStuffedHediff == randomChosenHediff.def);

        return stuffDef?.fluid?.filth ?? RimWorld.ThingDefOf.Filth_Vomit;
    }
}
