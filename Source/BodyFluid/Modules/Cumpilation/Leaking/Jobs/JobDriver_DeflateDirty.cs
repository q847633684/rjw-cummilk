using System.Collections.Generic;
using UnityEngine;
using Verse;
using Verse.AI;
using RimWorld;
using rjw;
using Cumpilation.Cumflation;
using Cumpilation.Gathering;
using BodyFluid.RJW;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace Cumpilation.Leaking;

class JobDriver_DeflateDirty : JobDriver_DeflateClean
{
    private float amountDeflated = 0f;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref amountDeflated, "amountDeflated", 0f);
    }

    public override bool TryMakePreToilReservations(bool errorOnFailed)
    {
        return pawn.Reserve(job.GetTarget(TargetIndex.A).Cell, job, 1, -1, null, errorOnFailed);
    }

    /// <summary>TargetA 是格子而非 Thing：不能 FailOnDespawned / GotoThing。</summary>
    protected override IEnumerable<Toil> MakeNewToils()
    {
        AddFinishAction(delegate
        {
            if (pawn.health.hediffSet.HasHediff(DefOfs.Deflating))
                pawn.health.RemoveHediff(pawn.health.hediffSet.GetFirstHediffOfDef(DefOfs.Deflating));
        });
        yield return Toils_Goto.GotoCell(TargetIndex.A, PathEndMode.OnCell);
        this.FailOn(() => !BodyFluid.Lactation.AccessPolicy.CanUsePort(pawn, pawn, BodyFluid.Data.UnifiedBodyPort.Vagina, out _));
        foreach (Toil prep in BodyFluid.Lactation.AccessExecutor.PreparePortToils(pawn, pawn, BodyFluid.Data.UnifiedBodyPort.Vagina, this))
            yield return prep;
        cumflationHediff = CumflationUtility.TryGetCumflationHediff(pawn);
        float initialSeverity = Mathf.Max(0.01f, cumflationHediff?.Severity ?? 0.01f);
        deflateRate = 1f;
        Toil deflate = ToilMaker.MakeToil("DeflateDirty");
        seenBy ??= new List<Pawn>();
        if (!seenBy.Contains(pawn)) seenBy.Add(pawn);
        deflate.initAction = delegate
        {
            pawn.health.AddHediff(DefOfs.Deflating, pawn.GetGenitalsPart());
        };
        deflate.tickIntervalAction = delegate (int delta)
        {
            if (ShouldEnd())
            {
                ReadyForNextToil();
                return;
            }
            if (ticksToDeflate < -100)
                ResetTicksToDeflate();
            pawn.GainComfortFromCellIfPossible(delta);
            ticksToDeflate -= delta;
            if (ticksToDeflate <= 0 && cumflationHediff != null)
            {
                CumflationUtility.DrainCumflation(pawn, cumflationHediff, 0.01f);
                if (Settings.EnablePrivacy) CheckPrivacy();
                DoDeflate();
                ResetTicksToDeflate();
            }
        };
        deflate.defaultCompleteMode = ToilCompleteMode.Never;
        deflate.PlaySustainerOrSound(() => SoundDefOf.Recipe_Surgery);
        deflate.WithEffect(EffecterDefOf.Vomit, TargetIndex.A, new Color(100f, 100f, 100f, 0.5f));
        deflate.WithProgressBar(TargetIndex.A, () => 1f - (cumflationHediff?.Severity ?? 0f) / initialSeverity);
        yield return deflate;
    }

    public override void DoDeflate()
    {
        base.DoDeflate();
        IEnumerable<FluidSource> sources = cumflationHediff?.TryGetComp<HediffComp_SourceStorage>()?.sources;
        if (sources != null && sources.TryRandomElementByWeight(source => source.amount, out FluidSource chosenFluid))
            SpawnFilth(chosenFluid.fluid, chosenFluid.pawn);
        else
            SpawnFilth(DefOfs.Cum, null);
    }

    private void SpawnFilth(SexFluidDef fluid, Pawn producer)
    {
        if (pawn?.Map == null) return;
        amountDeflated += CumflationUtility.FluidAmountRequiredToCumflatePawn(pawn, fluid) * 0.01f * Settings.LeakMult;
        if (fluid?.filth == null || !GatheringUtility.TryGetFilthStep(fluid, out float fluidPerFilth)) return;
        while (amountDeflated >= fluidPerFilth)
        {
            FilthMaker.TryMakeFilth(pawn.Position, pawn.Map, fluid.filth);
            FilthProducerRegistry.Record(pawn.Map, pawn.Position, fluid.filth, producer);
            amountDeflated -= fluidPerFilth;
        }
    }
}
