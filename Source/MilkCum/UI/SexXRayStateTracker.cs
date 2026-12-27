using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MilkCum.Compat;
using MilkCum.Milk.Data;
using rjw;
using UnityEngine;
using Verse;
using Verse.AI;

namespace MilkCum.UI;

/// <summary>实时性交与射精状态快照，驱动骨盆 X 光矢状插入、射精喷射与液位动态充盈。</summary>
internal struct LiveSexXRayState
{
    public bool IsActive;
    public bool IsVaginal;
    public bool IsAnal;
    public bool IsDoublePen;
    public bool IsMachine;
    public bool IsMaleDonor;
    public float PartnerPenisScale;
    public bool EjacActive;
    public float EjacProgress01;
    public float EjacSpurtPulse01;
    public float LastEjacMl;
    public float SessionCumMl;
    public bool UsedCondom;
    public float EjacFillBlend01;
}

/// <summary>
/// 轻量内存态追踪器：挂接 RJW 抽插节奏 (<see cref="Patch_JobDriver_Sex_Animate_BodyFluidRemind"/>)
/// 与射精传液 (<see cref="Cumpilation.Common.Patch_TransferFluids_Unified"/>)，不写存档。
/// </summary>
internal static class SexXRayStateTracker
{
    struct BurstRecord
    {
        public float LastStrokeTime;
        public int PartnerId;
        public float EjacStartTime;
        public float EjacDurationSec;
        public float LastEjacMl;
        public float SessionCumMl;
        public xxx.rjwSextype SexType;
        public bool UsedCondom;
        public bool IsMaleDonor;
    }

    const float StaleRecordMaxAgeSec = 120f;
    static readonly Dictionary<int, BurstRecord> Records = new(32);
    static readonly List<int> StaleKeysScratch = new(32);

    internal static void ClearTransientCaches() => Records.Clear();

    static bool _reflReady;
    static Type _sexDriverType;
    static PropertyInfo _partnerProp;
    static PropertyInfo _sexPropsProp;
    static FieldInfo _sexPropsField;
    static FieldInfo _sexTypeField;
    static PropertyInfo _sexTypeProp;
    static FieldInfo _condomField;
    static PropertyInfo _condomProp;

    static void EnsureReflection()
    {
        if (_reflReady) return;
        _reflReady = true;
        _sexDriverType = AccessTools.TypeByName("rjw.JobDriver_Sex");
        if (_sexDriverType == null) return;
        _partnerProp = _sexDriverType.GetProperty("Partner", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        _sexPropsProp = _sexDriverType.GetProperty("Sexprops", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        _sexPropsField = AccessTools.Field(_sexDriverType, "Sexprops");
    }

    static void PruneIfNeeded(float now)
    {
        if (Records.Count <= 64) return;
        StaleKeysScratch.Clear();
        foreach (var kv in Records)
        {
            BurstRecord r = kv.Value;
            float lastActivity = Mathf.Max(r.LastStrokeTime, r.EjacStartTime + r.EjacDurationSec);
            if (now < lastActivity || now - lastActivity > StaleRecordMaxAgeSec)
                StaleKeysScratch.Add(kv.Key);
        }
        for (int i = 0; i < StaleKeysScratch.Count; i++)
            Records.Remove(StaleKeysScratch[i]);
        StaleKeysScratch.Clear();
        if (Records.Count > 128)
            Records.Clear();
    }

    public static void RecordStroke(Pawn pawn, Pawn partner)
    {
        if (pawn == null) return;
        float now = Time.realtimeSinceStartup;
        PruneIfNeeded(now);
        Records.TryGetValue(pawn.thingIDNumber, out BurstRecord rec);
        rec.LastStrokeTime = now;
        if (partner != null) rec.PartnerId = partner.thingIDNumber;
        Records[pawn.thingIDNumber] = rec;
    }

    public static void RecordEjaculation(Pawn donor, Pawn receiver, xxx.rjwSextype sexType, float amountMl, bool usedCondom)
    {
        if (amountMl <= 0.01f) return;
        float now = Time.realtimeSinceStartup;
        PruneIfNeeded(now);
        float dur = FluidFlowDeltaMath.ComputeBurstDurationSec(amountMl);

        if (receiver != null)
        {
            Records.TryGetValue(receiver.thingIDNumber, out BurstRecord rec);
            float prevEjac = rec.EjacStartTime;
            rec.LastStrokeTime = now;
            if (donor != null) rec.PartnerId = donor.thingIDNumber;
            rec.EjacStartTime = now;
            rec.EjacDurationSec = dur;
            rec.LastEjacMl = amountMl;
            rec.SessionCumMl = (prevEjac > 0f && now - prevEjac < 90f ? rec.SessionCumMl : 0f) + amountMl;
            rec.SexType = sexType;
            rec.UsedCondom = usedCondom;
            rec.IsMaleDonor = false;
            Records[receiver.thingIDNumber] = rec;
        }

        if (donor != null)
        {
            Records.TryGetValue(donor.thingIDNumber, out BurstRecord rec);
            float prevEjac = rec.EjacStartTime;
            rec.LastStrokeTime = now;
            if (receiver != null) rec.PartnerId = receiver.thingIDNumber;
            rec.EjacStartTime = now;
            rec.EjacDurationSec = dur;
            rec.LastEjacMl = amountMl;
            rec.SessionCumMl = (prevEjac > 0f && now - prevEjac < 90f ? rec.SessionCumMl : 0f) + amountMl;
            rec.SexType = sexType;
            rec.UsedCondom = usedCondom;
            rec.IsMaleDonor = true;
            Records[donor.thingIDNumber] = rec;
        }
    }

    public static bool IsEjaculating(Pawn pawn)
    {
        if (pawn == null) return false;
        if (!Records.TryGetValue(pawn.thingIDNumber, out BurstRecord rec) || rec.EjacDurationSec <= 0.01f)
            return false;
        float elapsed = Time.realtimeSinceStartup - rec.EjacStartTime;
        return elapsed >= 0f && elapsed < rec.EjacDurationSec;
    }

    public static bool TryGetLiveState(Pawn pawn, out LiveSexXRayState state)
    {
        state = default;
        if (pawn == null) return false;

        EnsureReflection();
        float now = Time.realtimeSinceStartup;
        string jobName = pawn.CurJobDef?.defName ?? "";
        bool isMachine = jobName.IndexOf("FuckMachine", StringComparison.OrdinalIgnoreCase) >= 0;
        bool isSexJob = isMachine
            || jobName.IndexOf("Sex", StringComparison.OrdinalIgnoreCase) >= 0
            || jobName.IndexOf("Lovin", StringComparison.OrdinalIgnoreCase) >= 0
            || RimworldAnimationsCompat.IsPawnAnimating(pawn);

        bool hasRec = Records.TryGetValue(pawn.thingIDNumber, out BurstRecord rec);
        bool ejacActive = hasRec && rec.EjacDurationSec > 0.01f && (now - rec.EjacStartTime) >= 0f && (now - rec.EjacStartTime) < rec.EjacDurationSec;
        if (!isSexJob && !ejacActive) return false;

        Pawn partner = null;
        xxx.rjwSextype sexType = hasRec ? rec.SexType : xxx.rjwSextype.None;
        bool usedCondom = hasRec && rec.UsedCondom;

        JobDriver driver = pawn.jobs?.curDriver;
        if (driver != null && _sexDriverType != null && _sexDriverType.IsInstanceOfType(driver))
        {
            try
            {
                partner = _partnerProp?.GetValue(driver, null) as Pawn;
                object sp = _sexPropsProp?.GetValue(driver, null) ?? _sexPropsField?.GetValue(driver);
                if (sp != null)
                {
                    Type st = sp.GetType();
                    _sexTypeField ??= AccessTools.Field(st, "sexType");
                    _sexTypeProp ??= AccessTools.Property(st, "sexType");
                    _condomField ??= AccessTools.Field(st, "usedCondom");
                    _condomProp ??= AccessTools.Property(st, "usedCondom");
                    object sv = _sexTypeField?.GetValue(sp) ?? _sexTypeProp?.GetValue(sp);
                    if (sv is xxx.rjwSextype parsed) sexType = parsed;
                    object cv = _condomField?.GetValue(sp) ?? _condomProp?.GetValue(sp);
                    if (cv is bool b) usedCondom = b;
                }
            }
            catch { }
        }

        bool isAnal = sexType == xxx.rjwSextype.Anal || jobName.IndexOf("Anal", StringComparison.OrdinalIgnoreCase) >= 0;
        bool isDouble = sexType == xxx.rjwSextype.DoublePenetration;
        bool isVaginal = isDouble
            || sexType == xxx.rjwSextype.Vaginal
            || (!isAnal && (isSexJob || isMachine));

        float penisScale = 1.0f;
        if (partner != null)
        {
            try
            {
                var list = Genital_Helper.get_AllPartsHediffList(partner);
                if (list != null)
                {
                    for (int i = 0; i < list.Count; i++)
                    {
                        Hediff h = list[i];
                        if (h != null && Genital_Helper.is_penis(h))
                        {
                            penisScale = Mathf.Clamp(Mathf.Lerp(0.72f, 1.30f, Mathf.Clamp01(h.Severity)), 0.72f, 1.30f);
                            break;
                        }
                    }
                }
            }
            catch { }
        }

        state.IsActive = true;
        state.IsVaginal = isVaginal;
        state.IsAnal = isAnal || isDouble;
        state.IsDoublePen = isDouble;
        state.IsMachine = isMachine;
        state.IsMaleDonor = hasRec && rec.IsMaleDonor;
        state.PartnerPenisScale = penisScale;
        state.UsedCondom = usedCondom;

        if (ejacActive)
        {
            float p01 = Mathf.Clamp01((now - rec.EjacStartTime) / Mathf.Max(0.1f, rec.EjacDurationSec));
            state.EjacActive = true;
            state.EjacProgress01 = p01;
            state.EjacSpurtPulse01 = FluidFlowDeltaMath.ComputeSpurtPulse01(p01, rec.LastEjacMl);
            state.EjacFillBlend01 = FluidFlowDeltaMath.ComputeSmoothFill01(p01);
            state.LastEjacMl = rec.LastEjacMl;
            state.SessionCumMl = rec.SessionCumMl;
        }
        else if (hasRec && (now - rec.EjacStartTime) < 60f)
        {
            state.SessionCumMl = rec.SessionCumMl;
            state.LastEjacMl = rec.LastEjacMl;
            state.EjacFillBlend01 = 1f;
        }

        return true;
    }
}
