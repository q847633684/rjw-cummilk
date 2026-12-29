using System.Collections.Generic;
using System.Linq;
using Verse.AI;
using Verse;
using Cumpilation.Gathering;
using rjw;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace Cumpilation.Bukkake;

public class JobDriver_CleanSelfWithSink : JobDriver
{
    //TODO: Make Unit-Time dependend on the Fluid 
    protected const int UNITTIME = 240;//ticks - 120 = 2 real seconds, 3 in-game minutes
    protected float progress = 0;
    protected float severitycache = 1;
    protected Hediff hediffcache;
    protected List<Hediff_CoverageController> controllers;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref progress, "progress", 0f);
        Scribe_Values.Look(ref severitycache, "severitycache", 1f);
    }

    protected float CleaningTime
    {
        get
        {
            return (hediffcache != null) ? BukkakeUtility.TicksToCleanSplashFromSelf(hediffcache, globalFactor: 2.5f) : severitycache * UNITTIME;
        }
    }

    protected Building FluidSink => TargetB.Thing as Building;
    protected FluidGatheringBuilding GatherBuilding;

    public override bool TryMakePreToilReservations(bool errorOnFailed)
    {
        if (!pawn.Reserve(pawn, job, 1, -1, null, errorOnFailed)) return false;
        if (FluidSink != null && !pawn.Reserve(FluidSink, job, 1, -1, null, errorOnFailed)) return false;
        return true;
    }

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(TargetIndex.B);
        this.FailOn(delegate
        {
            List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
            return !hediffs.Exists(x => BukkakeUtility.IsSplashHediff(x));
        });
        yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.ClosestTouch);
        Toil cleaning = new Toil
        {
            initAction = () => CleaningInit(resetProgress: true),
            tickAction = CleaningTick,
            defaultCompleteMode = ToilCompleteMode.Never
        };
        cleaning.AddFinishAction(Finish);
        cleaning.WithProgressBar(TargetIndex.A, () => progress / UnityEngine.Mathf.Max(1f, CleaningTime));

        yield return cleaning;
    }

    protected void CleaningInit()
    {
        CleaningInit(resetProgress: true);
    }

    protected void CleaningInit(bool resetProgress)
    {
        if (FluidSink == null || FluidSink.Destroyed || !FluidSink.Spawned)
        {
            pawn.jobs.EndCurrentJob(JobCondition.Errored);
            return;
        }
        hediffcache = pawn.health.hediffSet.hediffs.Find(x => BukkakeUtility.IsSplashHediff(x) && BukkakeUtility.IsSupportedSink(x.def, FluidSink));
        controllers = pawn.health.hediffSet.hediffs.Where(c => c is Hediff_CoverageController).Cast<Hediff_CoverageController>().ToList();

        GatherBuilding = FluidSink.def.GetModExtension<FluidGatheringBuilding>();
        if (GatherBuilding == null)
        {
            pawn.jobs.EndCurrentJob(JobCondition.Errored);
            return;
        }
        if (hediffcache == null)
        {
            pawn.jobs.EndCurrentJob(JobCondition.Succeeded);
        }
        else
        {
            if (resetProgress)
            {
                progress = 0f;
                BukkakeSurfaceDryHelper.TryAdultFullBodyWashVisibleFluids(pawn, FluidSink);
            }
            severitycache = hediffcache.Severity;
            if (float.IsNaN(severitycache)) //TODO: Figure out WHY NaN is here
                severitycache = 0.1f;
        }
    }

    protected void CleaningTick()
    {
        if (hediffcache == null || controllers == null)
        {
            CleaningInit(resetProgress: false);
            if (hediffcache == null) return;
        }
        progress++;
        if (progress > CleaningTime)
        {
            Cleaned();
            if (controllers != null)
            {
                for (int i = 0; i < controllers.Count; i++)
                {
                    controllers[i]?.CalculateSeverity();
                }
            }
        }
    }

    protected void Cleaned()
    {
        if (hediffcache != null && FluidSink != null && !FluidSink.Destroyed)
        {
            (SexFluidDef, float) splashItems = BukkakeUtility.SplashToFluidAmount(hediffcache.def, hediffcache.Severity, pawn.BodySize);

            hediffcache.Severity = 0f;

            CumpilationIntegration.CumProducerForNextSpawn = pawn;
            try
            {
                GatheringUtility.AddFluidToSink(splashItems.Item1, splashItems.Item2, FluidSink);
                BodyFluid.Compat.DubsBadHygieneCompat.TryPushSewageToBuilding(FluidSink, UnityEngine.Mathf.Max(0.5f, splashItems.Item2));
            }
            finally
            {
                CumpilationIntegration.CumProducerForNextSpawn = null;
            }
        }
        CleaningInit(resetProgress: true);
    }

    protected void Finish()
    {
        if (pawn.CurJobDef == RimWorld.JobDefOf.Wait_MaintainPosture)
        {
            pawn.jobs.EndCurrentJob(JobCondition.InterruptForced);
        }
    }
}
