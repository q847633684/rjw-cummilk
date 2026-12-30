using System.Collections.Generic;
using BodyFluid.Core;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

public partial class HediffComp_BodyFluidLactating
{
    /// <summary>回乳储备 U（游戏日）。规律有效排空时保持；停止排空后下降。</summary>
    float weaningReserveDays;
    /// <summary>最近一次有效排空的 tick。开始泌乳时写入当前 tick，作为维持窗口宽限。</summary>
    int lastEffectiveEmptyTick = -1;
    /// <summary>最近一次给药或分娩写入后的储备，回乳后再有效排空时恢复到此值。</summary>
    float lastGrantedReserve;
    bool grantRestoreAvailable = true;
    bool reserveInitialized;
    bool severityFloorActive;
    bool wasPermanentBypass;
    float drainedToday;
    List<int> drainAccumTicks;
    List<float> drainAccumAmounts;
    bool existedBeforeIngest;
    float severityBeforeLastMerge;
    float uBeforeLastMerge;
    bool drugInducedLactation;
    bool drugLactationApplyBurden = true;
    /// <summary>本轮药物泌乳记下的增益幅度；&lt;0 表示尚未按药写入，读设置。</summary>
    float drugLactationGainCapModPercent = -1f;
    /// <summary>BUG-09：产前初乳热身创建的短储备泌乳；分娩时重置为出生储备，不再叠加全额储备。</summary>
    bool prenatalWarmupActive;
    /// <summary>产前热身短储备天数：略长于热身窗口（约末 2 日），保证分娩前泌乳不因储备耗尽被移除。</summary>
    const float PrenatalWarmupReserveDays = 3f;

    public bool DrugInducedLactation => drugInducedLactation;
    /// <summary>药物诱发且本剂允许时挂负担；与 marksDrugInduced 独立存档。</summary>
    public bool DrugLactationApplyBurden => drugLactationApplyBurden;

    /// <summary>当前药物泌乳增益幅度（已按药取最大并夹紧）；无药记录时回退设置。</summary>
    public float ResolvedDrugLactationGainCapModPercent()
    {
        float pct = drugLactationGainCapModPercent >= 0f
            ? drugLactationGainCapModPercent
            : BodyFluidSettings.lactatingGainCapModPercent;
        return Mathf.Clamp(pct, 0f, 0.20f);
    }

    public void MarkDrugInducedLactation() => NotifyDrugDoseFlags(marksDrugInduced: true, appliesBurden: true);

    /// <summary>按药扩展写入诱发/负担/增益；marks=false 不改已有状态。增益取各剂最大值。</summary>
    public void NotifyDrugDoseFlags(bool marksDrugInduced, bool appliesBurden, float gainCapModPercent = -1f)
    {
        if (!marksDrugInduced) return;
        drugInducedLactation = true;
        if (appliesBurden)
            drugLactationApplyBurden = true;
        if (gainCapModPercent >= 0f)
            drugLactationGainCapModPercent = Mathf.Max(
                drugLactationGainCapModPercent < 0f ? 0f : drugLactationGainCapModPercent,
                gainCapModPercent);
    }

    public void ClearDrugInducedLactation()
    {
        drugInducedLactation = false;
        drugLactationApplyBurden = false;
        drugLactationGainCapModPercent = -1f;
        drugLactationAccumulatedTicks = 0;
    }

    public bool ReserveInitialized => reserveInitialized;
    public int LastEffectiveEmptyTick => lastEffectiveEmptyTick;
    public float WeaningReserveDays => Mathf.Max(0f, weaningReserveDays);

    /// <summary>BUG-09：热身新建的泌乳写短储备并标记；已有泌乳（如药物）不动其储备。</summary>
    public void MarkPrenatalWarmup()
    {
        if (reserveInitialized) return;
        prenatalWarmupActive = true;
        weaningReserveDays = PrenatalWarmupReserveDays;
        lastGrantedReserve = weaningReserveDays;
        reserveInitialized = true;
        if (Find.TickManager != null)
            lastEffectiveEmptyTick = Find.TickManager.TicksGame;
    }

    public bool IsMaintained
    {
        get
        {
            if (Find.TickManager == null) return false;
            return LactationHormoneMath.InsideMaintenanceWindow(
                Find.TickManager.TicksGame, lastEffectiveEmptyTick, MaintenanceWindowDays());
        }
    }

    float MaintenanceWindowDays()
    {
        bool animal = Pawn?.RaceProps?.Animal == true;
        float interval = 1f;
        if (animal && Comp_BodyFluidMilkable?.props is CompProperties_Milkable milkProps)
            interval = milkProps.milkIntervalDays;
        return LactationHormoneMath.MaintenanceWindowDays(animal, interval);
    }

    public void EnsureReserveInitialized()
    {
        if (reserveInitialized) return;
        if (weaningReserveDays <= 0f)
            weaningReserveDays = Mathf.Max(0.01f, BodyFluidSettings.baselineMilkDurationDays);
        if (lastGrantedReserve <= 0f)
            lastGrantedReserve = weaningReserveDays;
        if (lastEffectiveEmptyTick < 0 && Find.TickManager != null)
            lastEffectiveEmptyTick = Find.TickManager.TicksGame;
        if (parent != null && parent.Severity >= 0.5f)
            severityFloorActive = true;
        reserveInitialized = true;
    }

    public void MarkExistedBeforeIngest() => existedBeforeIngest = true;

    public bool ConsumeExistedBeforeIngest()
    {
        bool value = existedBeforeIngest;
        existedBeforeIngest = false;
        return value;
    }

    /// <summary>计入有效排空。fullnessBefore 用合计池当量，池空只挤 Charge 仍可刷新维持。</summary>
    public void NotifyCountedDrain(float drained, float fullnessBefore, float maxFullness)
    {
        if (drained <= 0f || fullnessBefore <= 0.01f) return;
        EnsureReserveInitialized();
        int now = Find.TickManager?.TicksGame ?? 0;
        drainedToday = RecordDrainAndSumRecent(now, drained);
        if (LactationHormoneMath.IsEffectiveEmptying(drainedToday, maxFullness, fullnessBefore, drained))
            RegisterEffectiveEmptying();
    }

    /// <summary>记下本次排出，并返回当前 tick 往前 60000 tick 内的累计排出。</summary>
    float RecordDrainAndSumRecent(int now, float drained)
    {
        drainAccumTicks ??= new List<int>();
        drainAccumAmounts ??= new List<float>();
        if (drainAccumTicks.Count != drainAccumAmounts.Count)
        {
            drainAccumTicks.Clear();
            drainAccumAmounts.Clear();
        }
        for (int i = drainAccumTicks.Count - 1; i >= 0; i--)
        {
            int age = now - drainAccumTicks[i];
            if (now < drainAccumTicks[i] || age > 60000)
            {
                drainAccumTicks.RemoveAt(i);
                drainAccumAmounts.RemoveAt(i);
            }
        }
        drainAccumTicks.Add(now);
        drainAccumAmounts.Add(drained);
        while (drainAccumTicks.Count > 512)
        {
            drainAccumAmounts[1] += drainAccumAmounts[0];
            drainAccumTicks.RemoveAt(0);
            drainAccumAmounts.RemoveAt(0);
        }
        float sum = 0f;
        for (int i = 0; i < drainAccumAmounts.Count; i++)
            sum += drainAccumAmounts[i];
        return sum;
    }

    /// <summary>完整亲喂会话按已有效排空计。</summary>
    public void NotifyCompleteNursingSession()
    {
        EnsureReserveInitialized();
        RegisterEffectiveEmptying();
    }

    void RegisterEffectiveEmptying()
    {
        if (Find.TickManager != null)
            lastEffectiveEmptyTick = Find.TickManager.TicksGame;
        if (grantRestoreAvailable && lastGrantedReserve > 0f && weaningReserveDays < lastGrantedReserve)
        {
            weaningReserveDays = lastGrantedReserve;
            grantRestoreAvailable = false;
        }
    }

    public void AddReserveDays(float days, bool rememberGrant = false)
    {
        EnsureReserveInitialized();
        weaningReserveDays = Mathf.Max(0f, weaningReserveDays + days);
        if (rememberGrant && days > 0f)
        {
            lastGrantedReserve = weaningReserveDays;
            grantRestoreAvailable = true;
        }
    }

    /// <summary>新挂上或延迟生效的一剂：写入 Severity 与 U。已在泌乳时叠加。</summary>
    public void ApplySettledDose(
        float intendedSeverity,
        float deltaU,
        bool newlyCreated,
        LactatingDosePayload dose)
    {
        if (parent == null) return;
        float intended = Mathf.Max(0f, intendedSeverity);
        if (newlyCreated || !reserveInitialized)
        {
            parent.Severity = Mathf.Min(LactationHormoneMath.SeverityCap, intended);
            if (!reserveInitialized)
                weaningReserveDays = 0f;
        }
        else
            parent.Severity = LactationHormoneMath.AddSeverity(parent.Severity, intended);

        if (parent.Severity >= 0.5f)
            severityFloorActive = true;
        else if (newlyCreated || !reserveInitialized)
            severityFloorActive = parent.Severity >= 0.5f;

        weaningReserveDays = Mathf.Max(0f, weaningReserveDays) + Mathf.Max(0f, deltaU);
        FinalizeDoseGrant(dose, ensureEmptyTick: true);
    }

    /// <summary>已在泌乳时的补药：Severity 用服药前剂量严重度，U 只加一次，且不低于补药前。</summary>
    public void ApplyExistingDose(
        float intendedSeverity,
        float deltaU,
        LactatingDosePayload dose)
    {
        if (parent == null) return;
        EnsureReserveInitialized();
        bool merged = TryConsumePendingDrugMerge(out _, out float severityBefore, out float uBefore);
        if (!merged)
        {
            severityBefore = parent.Severity;
            uBefore = weaningReserveDays;
        }
        parent.Severity = Mathf.Min(LactationHormoneMath.SeverityCap, severityBefore + Mathf.Max(0f, intendedSeverity));
        if (parent.Severity < severityBefore)
            parent.Severity = severityBefore;
        if (parent.Severity >= 0.5f || severityBefore >= 0.5f)
            severityFloorActive = true;
        weaningReserveDays = uBefore + Mathf.Max(0f, deltaU);
        if (weaningReserveDays < uBefore)
            weaningReserveDays = uBefore;
        FinalizeDoseGrant(dose, ensureEmptyTick: false);
    }

    void FinalizeDoseGrant(LactatingDosePayload dose, bool ensureEmptyTick)
    {
        lastGrantedReserve = weaningReserveDays;
        grantRestoreAvailable = true;
        reserveInitialized = true;
        if (ensureEmptyTick && lastEffectiveEmptyTick < 0 && Find.TickManager != null)
            lastEffectiveEmptyTick = Find.TickManager.TicksGame;
        if (parent != null && parent.Severity > LactationHormoneMath.SeverityCap)
            parent.Severity = LactationHormoneMath.SeverityCap;
        NotifyDrugDoseFlags(dose.MarksDrugInduced, dose.AppliesDrugLactationBurden, dose.LactatingGainCapModPercent);
    }

    void TickHormoneLayer()
    {
        EnsureReserveInitialized();
        int now = Find.TickManager.TicksGame;
        bool permanent = IsPermanentLactation;
        if (wasPermanentBypass && !permanent)
        {
            weaningReserveDays = Mathf.Max(0.01f, BodyFluidSettings.baselineMilkDurationDays);
            lastGrantedReserve = weaningReserveDays;
            grantRestoreAvailable = true;
            lastEffectiveEmptyTick = now;
            cachedWasPermanentLactation = false;
            Parent?.SetDirty();
        }
        wasPermanentBypass = permanent;

        if (permanent)
        {
            if (parent.Severity < 0.5f)
                parent.Severity = 0.5f;
            severityFloorActive = true;
            if (!cachedWasPermanentLactation)
            {
                cachedWasPermanentLactation = true;
                Parent?.SetDirty();
            }
            bool permanentMaintained = LactationHormoneMath.InsideMaintenanceWindow(
                now, lastEffectiveEmptyTick, MaintenanceWindowDays());
            if (!permanentMaintained && parent.Severity > 0.5f)
                parent.Severity = LactationHormoneMath.FallSeverity(parent.Severity, 200f / 60000f, floorAtAnchor: true);
            if (parent.Severity < 0.5f)
                parent.Severity = 0.5f;
            return;
        }

        cachedWasPermanentLactation = false;
        float step = 200f / 60000f;
        bool maintained = LactationHormoneMath.InsideMaintenanceWindow(now, lastEffectiveEmptyTick, MaintenanceWindowDays());
        bool hungry = PawnUtility.BodyResourceGrowthSpeed(Pawn) <= 0f;
        bool pausedByTransitOrPod = Pawn != null
            && (Pawn.IsCaravanMember() || Pawn.ParentHolder is Building_LatexOccupantPod);
        if (!maintained && !hungry && !pausedByTransitOrPod)
        {
            float undrainedDays = Comp_BodyFluidMilkable?.undrainedDayAccum ?? 0f;
            float stasisAccel = Mathf.Clamp((undrainedDays - 0.5f) * 0.5f, 0f, 1.5f);
            float infl = 1f;
            if (BodyFluidSettings.enableInflammationModel)
                infl = 1f + BodyFluidSettings.lactationDecayInflammationEta * Mathf.Max(0f, currentInflammation);
            weaningReserveDays = LactationHormoneMath.DeclineReserve(weaningReserveDays, step, stasisAccel, infl);
        }
        if (!maintained && parent.Severity > 0.5f)
            parent.Severity = LactationHormoneMath.FallSeverity(parent.Severity, step, severityFloorActive);
        if (severityFloorActive && parent.Severity < 0.5f)
            parent.Severity = 0.5f;
        if (parent.Severity > LactationHormoneMath.SeverityCap)
            parent.Severity = LactationHormoneMath.SeverityCap;
        if (weaningReserveDays <= 0f)
            ResetAndRemoveLactating();
    }

    void ExposeHormoneData()
    {
        Scribe_Values.Look(ref weaningReserveDays, "BodyFluid.WeaningReserveDays", 0f);
        Scribe_Values.Look(ref lastEffectiveEmptyTick, "BodyFluid.LastEffectiveEmptyTick", -1);
        Scribe_Values.Look(ref lastGrantedReserve, "BodyFluid.LastGrantedReserve", 0f);
        Scribe_Values.Look(ref grantRestoreAvailable, "BodyFluid.GrantRestoreAvailable", true);
        Scribe_Values.Look(ref reserveInitialized, "BodyFluid.ReserveInitialized", false);
        Scribe_Values.Look(ref severityFloorActive, "BodyFluid.SeverityFloorActive", false);
        Scribe_Values.Look(ref wasPermanentBypass, "BodyFluid.WasPermanentBypass", false);
        Scribe_Values.Look(ref drainedToday, "BodyFluid.DrainedToday", 0f);
        Scribe_Collections.Look(ref drainAccumTicks, "BodyFluid.DrainAccumTicks", LookMode.Value);
        Scribe_Collections.Look(ref drainAccumAmounts, "BodyFluid.DrainAccumAmounts", LookMode.Value);
        Scribe_Values.Look(ref drugInducedLactation, "BodyFluid.DrugInducedLactation", false);
        Scribe_Values.Look(ref prenatalWarmupActive, "BodyFluid.PrenatalWarmupActive", false);
        // 缺键默认 true：与「药物诱发即挂负担」同口径
        Scribe_Values.Look(ref drugLactationApplyBurden, "BodyFluid.DrugLactationApplyBurden", true);
        Scribe_Values.Look(ref drugLactationGainCapModPercent, "BodyFluid.DrugLactationGainCapModPercent", -1f);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            if (!reserveInitialized && weaningReserveDays <= 0f)
                weaningReserveDays = Mathf.Max(0.01f, BodyFluidSettings.baselineMilkDurationDays);
            if (lastGrantedReserve <= 0f)
                lastGrantedReserve = weaningReserveDays;
            reserveInitialized = true;
            weaningReserveDays = Mathf.Max(0f, weaningReserveDays);
            drainedToday = Mathf.Max(0f, drainedToday);
            drainAccumTicks ??= new List<int>();
            drainAccumAmounts ??= new List<float>();
            if (parent != null && parent.Severity >= 0.5f)
                severityFloorActive = true;
        }
    }
}
