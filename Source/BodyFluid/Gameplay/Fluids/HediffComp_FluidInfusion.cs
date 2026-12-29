using System.Collections.Generic;
using BodyFluid.Core;
using RimWorld;
using UnityEngine;
using Verse;

namespace BodyFluid.Fluids;

public class HediffCompProperties_FluidInfusion : HediffCompProperties
{
    public FluidInfusionChamber chamber = FluidInfusionChamber.Bladder;

    public HediffCompProperties_FluidInfusion()
    {
        compClass = typeof(HediffComp_FluidInfusion);
    }
}

/// <summary>
/// 通用腔室灌注记录：按 (sourcePawn, fluidKind) 分项；severity>0 时才存档。
/// 精液子宫/后庭仍走 Cumpilation_Cumflation / Cumstuffed，不经此组件。
/// </summary>
public class HediffComp_FluidInfusion : HediffComp
{
    public List<FluidInfusionEntry> entries = new();

    public FluidInfusionChamber Chamber =>
        props is HediffCompProperties_FluidInfusion p ? p.chamber : FluidInfusionChamber.Bladder;

    public float TotalAmount
    {
        get
        {
            float sum = 0f;
            if (entries == null) return 0f;
            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                if (e != null && e.amount > 0f) sum += e.amount;
            }
            return sum;
        }
    }

    public override void CompExposeData()
    {
        base.CompExposeData();
        // 仅 severity>0 时有意义；空列表仍可写以保持兼容
        Scribe_Collections.Look(ref entries, "BodyFluid.FluidInfusionEntries", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            entries ??= new List<FluidInfusionEntry>();
            FluidProducerUtility.PurgeProducerless(this);
        }
    }

    public override void CompPostTickInterval(ref float severityAdjustment, int delta)
    {
        base.CompPostTickInterval(ref severityAdjustment, delta);
        if (parent?.pawn == null || delta <= 0) return;
        FluidProducerUtility.PurgeProducerless(this); // 使用前清掉无产主分项
        if (parent?.pawn?.health == null || !parent.pawn.health.hediffSet.hediffs.Contains(parent)) return;
        FluidInfusionUtility.TickAbsorption(parent.pawn, this, delta);
        if (Chamber == FluidInfusionChamber.Bladder)
            CatheterLinkUtility.TickPartnerAbsorption(parent.pawn, this, delta);
        FluidPhysiologyUtility.TickConsequences(parent.pawn, this, delta);
        SyncSeverityFromEntries();
        if (TotalAmount > 0.0001f)
            FluidInfusionUtility.TickLeakIfNeeded(parent.pawn, this, delta);
    }

    public void SyncSeverityFromEntries()
    {
        Pawn p = parent?.pawn;
        float total = Mathf.Clamp01(TotalAmount);
        if (parent != null)
            parent.Severity = Mathf.Max(0.001f, total);
        if (total <= 0.0001f)
        {
            ClearEmptyEntries();
            if (p?.health != null && parent.Severity <= 0.0015f && TotalAmount <= 0.0001f)
                p.health.RemoveHediff(parent);
        }
        if (p != null)
            BodyFluid.RJW.RJWOrificeVisualSync.Sync(p);
    }

    void ClearEmptyEntries()
    {
        if (entries == null) return;
        for (int i = entries.Count - 1; i >= 0; i--)
        {
            if (entries[i] == null || entries[i].amount <= 0.0001f || entries[i].kind == InfusedFluidKind.None)
                entries.RemoveAt(i);
        }
    }

    public FluidInfusionEntry GetOrAdd(InfusedFluidKind kind, Pawn source)
    {
        entries ??= new List<FluidInfusionEntry>();
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (e == null) continue;
            if (e.kind == kind && e.sourceProducer == source)
                return e;
        }
        var created = new FluidInfusionEntry { kind = kind, amount = 0f, sourceProducer = source };
        entries.Add(created);
        return created;
    }

    internal float AddFluid(InfusedFluidKind kind, float amount, Pawn source)
    {
        if (kind == InfusedFluidKind.None || amount <= 0f) return 0f;
        if (!FluidProducerUtility.IsValidProducer(source)) return 0f; // 无产主液体不存入腔室
        float room = Mathf.Max(0f, 1f - TotalAmount);
        float add = Mathf.Min(room, amount);
        if (add <= 0f) return 0f;
        GetOrAdd(kind, source).amount += add;
        SyncSeverityFromEntries();
        return add;
    }

    public float TakeFluid(InfusedFluidKind preferKind, float amount, out InfusedFluidKind takenKind, out Pawn takenSource)
    {
        takenKind = InfusedFluidKind.None;
        takenSource = null;
        if (amount <= 0f || entries == null || entries.Count == 0) return 0f;
        FluidProducerUtility.PurgeProducerless(this);

        // Prefer matching kind; otherwise drain densest entry first
        int idx = -1;
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (e == null || e.amount <= 0f) continue;
            if (preferKind != InfusedFluidKind.None && e.kind != preferKind) continue;
            if (idx < 0 || e.amount > entries[idx].amount) idx = i;
        }
        if (idx < 0 && preferKind != InfusedFluidKind.None)
        {
            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                if (e == null || e.amount <= 0f) continue;
                if (idx < 0 || e.amount > entries[idx].amount) idx = i;
            }
        }
        if (idx < 0) return 0f;
        var pick = entries[idx];
        float take = Mathf.Min(pick.amount, amount);
        pick.amount -= take;
        takenKind = pick.kind;
        takenSource = pick.sourceProducer;
        if (pick.amount <= 0.0001f)
            entries.RemoveAt(idx);
        SyncSeverityFromEntries();
        return take;
    }

    public override string CompTipStringExtra
    {
        get
        {
            if (entries == null || entries.Count == 0) return null;
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                if (e == null || e.amount <= 0.001f) continue;
                string kindLabel = FluidInfusionUtility.KindLabel(e.kind);
                string src = e.sourceProducer != null ? e.sourceProducer.LabelShort : "-";
                sb.AppendLine("BodyFluid.FluidInfusionEntryTip".Translate(kindLabel, e.amount.ToStringPercent(), src));
            }
            return sb.Length > 0 ? sb.ToString().TrimEnd() : null;
        }
    }
}
