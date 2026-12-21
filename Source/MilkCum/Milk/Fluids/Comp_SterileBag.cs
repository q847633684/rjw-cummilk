using System.Collections.Generic;
using MilkCum.Core;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Fluids;

public class CompProperties_SterileBag : CompProperties
{
    public float capacity = 1f;

    public CompProperties_SterileBag()
    {
        compClass = typeof(Comp_SterileBag);
    }
}

/// <summary>
/// 统一集液袋：同种液体可按来源分项记录；不同种液体不混合（须空袋或换袋后再装下一种）。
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

    public CompProperties_SterileBag Props => (CompProperties_SterileBag)props;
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

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Collections.Look(ref entries, "MilkCum.BagEntries", LookMode.Deep);
        entries ??= new List<BagEntry>();
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
            FluidProducerUtility.PurgeProducerless(this); // 读档后清掉无产主分项，袋子保留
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

    public void ApplyDrawColor()
    {
        if (parent == null) return;
        try { parent.DrawColor = ColorFor(FluidKind); } catch { }
    }

    public override string CompInspectStringExtra()
    {
        if (IsEmpty) return "MilkCum.SterileBagEmpty".Translate();
        string kind = FluidInfusionUtility.KindLabel(FluidKind);
        string line = "MilkCum.SterileBagInspect".Translate(kind, Fill01.ToStringPercent());
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (e == null || e.amount <= 0.0001f) continue;
            if (e.sourceProducer != null)
                line += "\n" + "MilkCum.SterileBagProducer".Translate(e.sourceProducer.LabelShort)
                    + " " + (e.amount / Capacity).ToStringPercent();
        }
        return line;
    }

    /// <summary>装入。不同种液体且袋非空时拒绝（返回 0）。同种不同来源分项累计。产主缺失/无效的液体不存入。</summary>
    public float Add(InfusedFluidKind kind, float amount, Pawn source)
    {
        if (kind == InfusedFluidKind.None || amount <= 0f) return 0f;
        if (!FluidProducerUtility.IsValidProducer(source)) return 0f; // 不补记产主，无产主液体不存
        FluidProducerUtility.PurgeProducerless(this);
        if (!IsEmpty && FluidKind != kind)
            return 0f; // 不混合不同液体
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

    public void Clear()
    {
        entries.Clear();
        ApplyDrawColor();
    }
}
