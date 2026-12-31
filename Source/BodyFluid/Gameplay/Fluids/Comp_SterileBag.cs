using System.Collections.Generic;
using BodyFluid.Core;
using RimWorld;
using UnityEngine;
using Verse;

namespace BodyFluid.Fluids;

public class CompProperties_SterileBag : CompProperties
{
    public float capacity = 1f;

    public CompProperties_SterileBag()
    {
        compClass = typeof(Comp_SterileBag);
    }
}

/// <summary>
/// 统一集液袋：单一产主下允许多液种混装与加权混色；非空时拒收其他产主。
/// </summary>
public class Comp_SterileBag : ThingComp
{
    public class BagEntry : IExposable
    {
        public InfusedFluidKind kind;
        public float amount;
        public Pawn sourceProducer;

        public void ExposeData()
        {
            Scribe_Values.Look(ref kind, "kind", InfusedFluidKind.None);
            Scribe_Values.Look(ref amount, "amount", 0f);
            Scribe_References.Look(ref sourceProducer, "src");
        }
    }

    List<BagEntry> entries = new();

    /// <summary>仅供 <see cref="FluidProducerUtility"/> 清理无产主分项。</summary>
    internal List<BagEntry> EntriesForProducerPurge => entries;

    /// <summary>无菌袋物理基准容量（mL）：1.0 满袋 = 1000 mL（对齐标准膀胱基准容量）。</summary>
    public const float CapacityMl = BodyFluid.Data.AnatomyRoutingMath.SterileBagCapacityMl;

    public CompProperties_SterileBag Props => (CompProperties_SterileBag)props;
    public float TotalCapacityMl => Capacity * CapacityMl;
    public InfusedFluidKind FluidKind
    {
        get
        {
            for (int i = 0; i < entries.Count; i++)
                if (entries[i] != null && entries[i].amount > 0.0001f)
                    return entries[i].kind;
            return InfusedFluidKind.None;
        }
    }
    public float Amount
    {
        get
        {
            float s = 0f;
            for (int i = 0; i < entries.Count; i++)
                if (entries[i] != null) s += Mathf.Max(0f, entries[i].amount);
            return s;
        }
    }
    public float Capacity => Mathf.Max(0.01f, Props.capacity);
    public float Fill01 => Mathf.Clamp01(Amount / Capacity);
    public bool IsEmpty => Amount <= 0.0001f || FluidKind == InfusedFluidKind.None;
    public bool IsFull => Fill01 >= 0.999f;
    public Pawn SourceProducer
    {
        get
        {
            // 主来源：量最大的分项
            BagEntry best = null;
            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                if (e == null || e.amount <= 0.0001f) continue;
                if (best == null || e.amount > best.amount) best = e;
            }
            return best?.sourceProducer;
        }
    }

    /// <summary>校验袋内全部非空分项是否都属于同一产主（空袋返回 true）。</summary>
    public bool MatchesProducer(Pawn source)
    {
        if (source == null) return false;
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (e == null || e.amount <= 0.0001f) continue;
            if (e.sourceProducer != source) return false;
        }
        return true;
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Collections.Look(ref entries, "BodyFluid.BagEntries", LookMode.Deep);
        entries ??= new List<BagEntry>();
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            FluidProducerUtility.PurgeProducerless(this); // 读档后清掉无产主分项，袋子保留
            Pawn owner = SourceProducer;
            if (owner != null)
            {
                bool trimmed = false;
                for (int i = entries.Count - 1; i >= 0; i--)
                {
                    var e = entries[i];
                    if (e != null && e.amount > 0.0001f && e.sourceProducer != owner)
                    {
                        entries.RemoveAt(i);
                        trimmed = true;
                    }
                }
                if (trimmed) ApplyDrawColor();
            }
        }
    }

    public static Color ColorFor(InfusedFluidKind kind) => kind switch
    {
        InfusedFluidKind.Milk => new Color(0.96f, 0.94f, 0.88f),
        InfusedFluidKind.Urine => new Color(0.93f, 0.88f, 0.55f),
        InfusedFluidKind.GirlCum => new Color(1f, 0.90f, 0.94f),
        InfusedFluidKind.Cum => new Color(0.95f, 0.95f, 0.90f),
        InfusedFluidKind.LivingLatex => new Color(0.35f, 0.12f, 0.40f),
        _ => new Color(0.85f, 0.85f, 0.85f),
    };

    /// <summary>按各液体分项占比加权混色。</summary>
    public Color BlendedColor()
    {
        float total = 0f;
        float r = 0f, g = 0f, b = 0f;
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (e == null || e.amount <= 0.0001f) continue;
            Color c = ColorFor(e.kind);
            r += c.r * e.amount;
            g += c.g * e.amount;
            b += c.b * e.amount;
            total += e.amount;
        }
        if (total <= 0.0001f) return ColorFor(InfusedFluidKind.None);
        return new Color(r / total, g / total, b / total, 1f);
    }

    public void ApplyDrawColor()
    {
        if (parent == null) return;
        try { parent.DrawColor = BlendedColor(); } catch { }
    }

    public override string CompInspectStringExtra()
    {
        if (IsEmpty) return "BodyFluid.SterileBagEmpty".Translate();
        var parts = new List<string>(entries.Count);
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (e == null || e.amount <= 0.0001f) continue;
            parts.Add($"{FluidInfusionUtility.KindLabel(e.kind)} {(e.amount / Capacity).ToStringPercent()}");
        }
        string line = "BodyFluid.SterileBagInspect".Translate(string.Join(" / ", parts), Fill01.ToStringPercent());
        Pawn src = SourceProducer;
        if (src != null)
            line += "\n" + "BodyFluid.SterileBagProducer".Translate(src.LabelShort);
        return line;
    }

    /// <summary>装入：同产主允许多液种混装（共享总容量）；非空时拒收其他产主。产主缺失/无效的液体不存入。</summary>
    public float Add(InfusedFluidKind kind, float amount, Pawn source)
    {
        if (kind == InfusedFluidKind.None || amount <= 0f) return 0f;
        if (!FluidProducerUtility.IsValidProducer(source)) return 0f; // 不补记产主，无产主液体不存
        FluidProducerUtility.PurgeProducerless(this);
        if (!IsEmpty && !MatchesProducer(source))
            return 0f; // 同一无菌袋只认单一产主
        float room = Capacity - Amount;
        if (room <= 0.0001f) return 0f;
        float store = Mathf.Min(amount, room);
        // merge same source+kind
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (e == null) continue;
            if (e.kind == kind && e.sourceProducer == source)
            {
                e.amount += store;
                ApplyDrawColor();
                return store;
            }
        }
        entries.Add(new BagEntry { kind = kind, amount = store, sourceProducer = source });
        ApplyDrawColor();
        return store;
    }

    /// <summary>取出：按分项量从多到少。</summary>
    public float Take(float amount, out InfusedFluidKind kind, out Pawn source)
    {
        kind = InfusedFluidKind.None;
        source = null;
        if (amount <= 0f) return 0f;
        FluidProducerUtility.PurgeProducerless(this); // 使用前清掉无产主分项
        if (IsEmpty) return 0f;
        int idx = -1;
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (e == null || e.amount <= 0.0001f) continue;
            if (idx < 0 || e.amount > entries[idx].amount) idx = i;
        }
        if (idx < 0) return 0f;
        var pick = entries[idx];
        float take = Mathf.Min(pick.amount, amount);
        pick.amount -= take;
        kind = pick.kind;
        source = pick.sourceProducer;
        if (pick.amount <= 0.0001f) entries.RemoveAt(idx);
        ApplyDrawColor();
        return take;
    }

    /// <summary>按比例同时取出全部液种分项（供高挂回灌使用）。</summary>
    public List<(InfusedFluidKind kind, float amount, Pawn source)> TakeProportional(float totalWant)
    {
        var result = new List<(InfusedFluidKind, float, Pawn)>();
        if (totalWant <= 0f) return result;
        FluidProducerUtility.PurgeProducerless(this);
        float total = Amount;
        if (total <= 0.0001f) return result;
        float takeTotal = Mathf.Min(totalWant, total);
        float ratio = takeTotal / total;
        for (int i = entries.Count - 1; i >= 0; i--)
        {
            var e = entries[i];
            if (e == null || e.amount <= 0.0001f) { entries.RemoveAt(i); continue; }
            float part = Mathf.Min(e.amount, e.amount * ratio);
            if (part <= 0.00001f) continue;
            e.amount -= part;
            result.Add((e.kind, part, e.sourceProducer));
            if (e.amount <= 0.0001f) entries.RemoveAt(i);
        }
        ApplyDrawColor();
        return result;
    }

    public void Clear()
    {
        entries.Clear();
        ApplyDrawColor();
    }
}
