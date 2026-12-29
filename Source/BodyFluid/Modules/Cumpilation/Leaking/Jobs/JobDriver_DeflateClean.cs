using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;
using Verse.AI;
using RimWorld;
using rjw;
using Cumpilation.Cumflation;
using Cumpilation;
using Cumpilation.Gathering;
using BodyFluid.RJW;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace Cumpilation.Leaking;

class JobDriver_DeflateClean : JobDriver
{
    public int ticksToDeflate = -1000;
    public float deflateRate = 1f;
    public Hediff cumflationHediff;
    public List<Pawn> seenBy = new List<Pawn>();

    public override void ExposeData()
    {
        base.ExposeData();
        if (Scribe.mode == LoadSaveMode.Saving)
            seenBy?.RemoveAll(p => p == null || p.Destroyed);
        Scribe_Values.Look(ref ticksToDeflate, "ticksToDeflate", -1000);
        Scribe_Values.Look(ref deflateRate, "deflateRate", 1f);
        Scribe_Collections.Look(ref seenBy, "seenBy", LookMode.Reference);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            seenBy ??= new List<Pawn>();
            seenBy.RemoveAll(p => p == null || p.Destroyed);
        }
    }

    protected virtual float ResolveDeflateRate()
    {
        return TargetA.Thing?.TryGetComp<Comp_DeflateClean>()?.deflateRate ?? 1f;
    }

    public override bool TryMakePreToilReservations(bool errorOnFailed)
    {
        return pawn.Reserve(job.GetTarget(TargetIndex.A).Thing, job, 1, -1, null, errorOnFailed);
    }

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        AddFinishAction(delegate
        {
            if (pawn.health.hediffSet.HasHediff(DefOfs.Deflating))
            {
                pawn.health.RemoveHediff(pawn.health.hediffSet.GetFirstHediffOfDef(DefOfs.Deflating));
            }
        });
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.OnCell);
        this.FailOn(() => !BodyFluid.Lactation.AccessPolicy.CanUsePort(pawn, pawn, BodyFluid.Data.UnifiedBodyPort.Vagina, out _));
        foreach (Toil prep in BodyFluid.Lactation.AccessExecutor.PreparePortToils(pawn, pawn, BodyFluid.Data.UnifiedBodyPort.Vagina, this))
            yield return prep;
        cumflationHediff = CumflationUtility.TryGetCumflationHediff(pawn);
        float initialSeverity = Mathf.Max(0.01f, cumflationHediff?.Severity ?? 0.01f);
        deflateRate = ResolveDeflateRate();
        Toil deflate = ToilMaker.MakeToil("MakeNewToils");
        seenBy ??= new List<Pawn>();
        if (!seenBy.Contains(pawn)) seenBy.Add(pawn);
        deflate.initAction = delegate
        {
            pawn.health.AddHediff(DefOfs.Deflating, pawn.GetGenitalsPart());
        };
        deflate.tickIntervalAction = delegate(int delta)
        {
            if (ShouldEnd())
            {
                base.ReadyForNextToil();
                return;
            }
            if (ticksToDeflate < -100)
            {
                ResetTicksToDeflate();
            }
            pawn.GainComfortFromCellIfPossible(delta);
            ticksToDeflate -= delta;
            if (ticksToDeflate <= 0 && cumflationHediff != null)
            {
                CumflationUtility.DrainCumflation(pawn, cumflationHediff, 0.01f);
                BodyFluid.Compat.DubsBadHygieneCompat.TryPushSewageToBuilding(TargetA.Thing as Building, 0.5f);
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

    protected void ResetTicksToDeflate()
    {
        float severity = (cumflationHediff ?? CumflationUtility.TryGetCumflationHediff(pawn))?.Severity ?? 0f;
        float num = GetAverageLooseness() + severity + 0.5f;
        num *= Settings.DeflateRate * deflateRate;
        num = Mathf.Max(0.01f, num);
        ModLog.Debug($"Deflate in {25f / num} ticks");
        ticksToDeflate = Mathf.Clamp((int)Math.Round(25f / num), 1, 2500);
    }

    private float GetAverageLooseness()
    {
        float num = 0f;
        int count = 1;
        foreach (var part in rjw.Genital_Helper.get_AllPartsHediffList(pawn))
        {
            if (rjw.Genital_Helper.is_vagina(part))
            {
                num += part.Severity;
                count++;
            }
        }
        return num / count;
    }

    protected bool ShouldEnd()
    {
        return cumflationHediff == null || cumflationHediff.Severity <= 0f || !(pawn.health?.hediffSet?.hediffs?.Contains(cumflationHediff) ?? false);
    }

    public virtual void DoDeflate()
    {

    }

    public void CheckPrivacy()
    {
        if (pawn.IsPrisoner)
        {
            return;
        }
        if (pawn.AnimalOrWildMan())
        {
            return;
        }
        if (LeakCum_PrivacyUtil.CanSeeDeflateSpot(seenBy, pawn.Position, pawn.MapHeld, out Pawn peeker) && peeker != pawn && !seenBy.Contains(peeker))
        {
            pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(DefOfs.Cumpilation_Thought_SeenWhenDeflating);
            seenBy.Add(peeker);
        }
    }
}
