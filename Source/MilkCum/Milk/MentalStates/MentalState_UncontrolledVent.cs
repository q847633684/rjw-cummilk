using MilkCum.Core;
using MilkCum.Milk.Helpers;
using MilkCum.RJW;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.MentalStates;

/// <summary>失控泄压：冲去挤奶机或角落强行排空；锁罩时改罩内闷胀渗漏。见 记忆库/逻辑.md §12.15。</summary>
public class MentalState_UncontrolledVent : MentalState
{
    bool didVent;

    public override void ExposeData()
    {
        base.ExposeData();
        // RISK-04：didVent 入档，避免状态期间存读档后重复触发泄压。
        Scribe_Values.Look(ref didVent, "MilkCum.DidVent", false);
    }

    public override void PreStart()
    {
        base.PreStart();
        TryStartVentJob();
    }

    public override void MentalStateTick(int delta)
    {
        base.MentalStateTick(delta);
        if (!didVent && pawn.IsHashIntervalTick(60, delta))
            TryStartVentJob();
    }

    public override void PostEnd()
    {
        base.PostEnd();
        if (MilkCumDefOf.MilkCum_UncontrolledVentShame != null)
            pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(MilkCumDefOf.MilkCum_UncontrolledVentShame);
    }

    void TryStartVentJob()
    {
        if (pawn?.Map == null || didVent) return;
        var milk = pawn.CompMilkCumMilkable();
        if (milk != null && milk.Fullness < milk.maxFullness * 0.25f)
        {
            didVent = true;
            RecoverFromState();
            return;
        }

        // 胸部锁：不强派挤奶，原地罩内闷胀渗漏（防失败循环）
        if (RjwBondageHelper.IsBreastChastityLocked(pawn))
        {
            DoLockedBraMuffledVent();
            return;
        }

        if (pawn.CurJobDef == JobDefOf.Milk || pawn.CurJobDef == JobDefOf.Goto)
            return;

        Building_Milking spot = NursingSpotHelper.FindUsableMilkingBuilding(pawn, pawn);
        if (spot != null && pawn.CanReserveAndReach(spot, PathEndMode.OnCell, Danger.Deadly))
        {
            Job j = JobMaker.MakeJob(JobDefOf.Milk, pawn, spot);
            j.expiryInterval = 8000;
            pawn.jobs.StartJob(j, JobCondition.InterruptForced, null, false, true, null, null, false, false);
            return;
        }
        IntVec3 cell = NursingSpotHelper.FindPrivateNursingSpot(pawn, null, pawn.Position);
        if (!cell.IsValid) cell = pawn.Position;
        if (pawn.Position != cell)
        {
            Job gotoJob = JobMaker.MakeJob(JobDefOf.Goto, cell);
            gotoJob.expiryInterval = 4000;
            pawn.jobs.StartJob(gotoJob, JobCondition.InterruptForced, null, false, true, null, null, false, false);
            return;
        }
        DoManualVent();
    }

    /// <summary>锁罩失控：少量渗漏泄压 + 污渍 + 闷胀 Thought，不派 Milk。</summary>
    void DoLockedBraMuffledVent()
    {
        var milk = pawn.CompMilkCumMilkable();
        if (milk != null)
        {
            float seep = Mathf.Min(milk.Fullness, Mathf.Max(0.12f, milk.maxFullness * 0.08f));
            if (seep > 0f)
                milk.DrainForConsume(seep, ignoreBreastLock: true, countAsEmptying: false);
        }
        ThingDef filth = MilkCumDefOf.MilkCum_HumanMilkFilth
            ?? DefDatabase<ThingDef>.GetNamedSilentFail(MilkCumSettings.overflowFilthDefName)
            ?? ThingDefOf.Filth_Vomit;
        if (filth != null && pawn.Map != null)
            FilthMaker.TryMakeFilth(pawn.Position, pawn.Map, filth, 1);
        if (MilkCumDefOf.MilkCum_LockedBraVentMuffled != null)
            pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(MilkCumDefOf.MilkCum_LockedBraVentMuffled);
        else if (MilkCumDefOf.MilkCum_LockedEngorgedRestless != null)
            pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(MilkCumDefOf.MilkCum_LockedEngorgedRestless);
        didVent = true;
        RecoverFromState();
    }

    void DoManualVent()
    {
        var milk = pawn.CompMilkCumMilkable();
        if (milk == null) { didVent = true; return; }
        float drain = Mathf.Min(milk.Fullness, Mathf.Max(0.5f, milk.maxFullness * 0.6f));
        if (drain > 0f)
        {
            LactationPhysiologyHelper.BeginSessionDrain(milk);
            float drained = milk.DrainForConsume(drain, countAsEmptying: false, recordSessionDrain: true);
            milk.MarkGatheredNow();
            LactationPhysiologyHelper.NotifyGatherIntensity(milk, MilkingIntensityMode.Normal,
                drained / Mathf.Max(0.01f, milk.maxFullness));
            LactationPhysiologyHelper.EndSessionDrain(milk);
        }
        ThingDef filth = MilkCumDefOf.MilkCum_HumanMilkFilth
            ?? DefDatabase<ThingDef>.GetNamedSilentFail(MilkCumSettings.overflowFilthDefName)
            ?? ThingDefOf.Filth_Vomit;
        if (filth != null && pawn.Map != null)
            FilthMaker.TryMakeFilth(pawn.Position, pawn.Map, filth, 1);
        didVent = true;
        RecoverFromState();
    }
}
