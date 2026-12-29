using BodyFluid.Core;
using BodyFluid.RJW;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>失控泄压：冲去挤奶机或角落强行排空；锁罩时改罩内闷胀渗漏。见 记忆库/逻辑.md §12.15。</summary>
public class MentalState_UncontrolledVent : MentalState
{
    bool didVent;

    public override void ExposeData()
    {
        base.ExposeData();
        // RISK-04：didVent 入档，避免状态期间存读档后重复触发泄压。
        Scribe_Values.Look(ref didVent, "BodyFluid.DidVent", false);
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
        if (BodyFluidDefOf.BodyFluid_UncontrolledVentShame != null)
            pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(BodyFluidDefOf.BodyFluid_UncontrolledVentShame);
    }

    void TryStartVentJob()
    {
        if (pawn?.Map == null || didVent) return;
        var milk = pawn.Comp_BodyFluidMilkable();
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

    /// <summary>锁罩失控：罩内闷胀（不对外漏、不扣池），胀痛/心情由现有 Hediff 与 Thought 承担。</summary>
    void DoLockedBraMuffledVent()
    {
        if (BodyFluidDefOf.BodyFluid_LockedBraVentMuffled != null)
            pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(BodyFluidDefOf.BodyFluid_LockedBraVentMuffled);
        else if (BodyFluidDefOf.BodyFluid_LockedEngorgedRestless != null)
            pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(BodyFluidDefOf.BodyFluid_LockedEngorgedRestless);
        didVent = true;
        RecoverFromState();
    }

    void DoManualVent()
    {
        var milk = pawn.Comp_BodyFluidMilkable();
        if (milk == null) { didVent = true; return; }
        float drain = Mathf.Min(milk.Fullness, Mathf.Max(0.5f, milk.maxFullness * 0.6f));
        if (drain > 0f)
        {
            LactationPhysiologyHelper.BeginSessionDrain(milk);
            var ventKeys = new System.Collections.Generic.List<string>(4);
            float drained = milk.DrainDualStore(drain, drainedKeys: ventKeys, countAsEmptying: false, recordSessionDrain: true, wantIsNutrition: false);
            milk.MarkGatheredNow(drainedKeys: ventKeys);
            LactationPhysiologyHelper.NotifyGatherIntensity(milk, MilkingIntensityMode.Normal,
                drained / Mathf.Max(0.01f, milk.maxFullness));
            LactationPhysiologyHelper.EndSessionDrain(milk);
        }
        ThingDef filth = BodyFluidDefOf.BodyFluid_HumanMilkFilth
            ?? DefDatabase<ThingDef>.GetNamedSilentFail(BodyFluidSettings.overflowFilthDefName)
            ?? ThingDefOf.Filth_Vomit;
        if (filth != null && pawn.Map != null)
            FilthMaker.TryMakeFilth(pawn.Position, pawn.Map, filth, 1);
        didVent = true;
        RecoverFromState();
    }
}
