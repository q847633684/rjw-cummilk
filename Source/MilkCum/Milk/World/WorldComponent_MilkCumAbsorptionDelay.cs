using System.Collections.Generic;
using System.Linq;
using MilkCum.Core;
using MilkCum.Milk.Helpers;
using RimWorld;
using RimWorld.Planet;
using Verse;
using UnityEngine;

namespace MilkCum.Milk.World;

/// <summary>吸收延迟待生效条目：到 endTick 时给 pawn 添加 Lactating 并写入 Severity 与回乳储备 U。见 记忆库/逻辑.md。</summary>
public class PendingLactatingEntry : IExposable
{
    public Pawn pawn;
    public float rawSeverity;
    public int endTick;
    /// <summary>吃药前的耐受严重度 t_before，用于计算 ΔU 与 E_tol。</summary>
    public float toleranceBefore;
    /// <summary>本次 Lactating GiveHediff 没有 toleranceChemical 时豁免耐受折扣。</summary>
    public bool ignoreTolerance;
    /// <summary>该剂药的回乳基准日；≤0 表示到点时用全局设置。</summary>
    public float baselineReserveDays;
    public bool marksDrugInduced = true;
    public bool appliesDrugLactationBurden = true;
    public float highMoodSeverityThreshold = 2f;
    /// <summary>本剂增益幅度；&lt;0 到点用设置。</summary>
    public float lactatingGainCapModPercent = -1f;

    public void ExposeData()
    {
        Scribe_References.Look(ref pawn, "pawn");
        Scribe_Values.Look(ref rawSeverity, "severity", 0f);
        Scribe_Values.Look(ref endTick, "endTick", 0);
        Scribe_Values.Look(ref toleranceBefore, "toleranceBefore", 0f);
        Scribe_Values.Look(ref ignoreTolerance, "ignoreTolerance", false);
        Scribe_Values.Look(ref baselineReserveDays, "baselineReserveDays", -1f);
        Scribe_Values.Look(ref marksDrugInduced, "marksDrugInduced", true);
        Scribe_Values.Look(ref appliesDrugLactationBurden, "appliesDrugLactationBurden", true);
        Scribe_Values.Look(ref highMoodSeverityThreshold, "highMoodSeverityThreshold", 2f);
        Scribe_Values.Look(ref lactatingGainCapModPercent, "lactatingGainCapModPercent", -1f);
    }
}

/// <summary>水池模型吸收延迟：吃药后延迟一段时间再挂 Lactating 并进水，延迟由代谢率决定。见 记忆库/逻辑.md。</summary>
public class WorldComponent_MilkCumAbsorptionDelay : WorldComponent
{
    private List<PendingLactatingEntry> pending = new List<PendingLactatingEntry>();

    public WorldComponent_MilkCumAbsorptionDelay(global::RimWorld.Planet.World world) : base(world) { }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref pending, "pending", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            if (pending == null) pending = new List<PendingLactatingEntry>();
            RemoveInvalidPendingEntries();
        }
    }

    /// <summary>加载后移除 pawn 为 null 或已销毁的条目，避免跨存档/地图引用。见 记忆库/逻辑.md。</summary>
    private void RemoveInvalidPendingEntries()
    {
        if (pending == null) return;
        for (int i = pending.Count - 1; i >= 0; i--)
        {
            var e = pending[i];
            if (e.pawn == null || e.pawn.Destroyed || e.pawn.Dead)
                pending.RemoveAt(i);
        }
    }

    public void ScheduleLactating(
        Pawn p,
        float rawSeverity,
        int endTick,
        float toleranceBefore,
        bool ignoreTolerance = false,
        float baselineReserveDays = -1f,
        bool marksDrugInduced = true,
        bool appliesDrugLactationBurden = true,
        float highMoodSeverityThreshold = 2f,
        float lactatingGainCapModPercent = -1f)
    {
        if (p == null || endTick <= 0) return;
        if (pending == null) pending = new List<PendingLactatingEntry>();
        int now = Find.TickManager.TicksGame;
        int remaining = GetRemainingTicksForPawnCore(p);
        if (remaining > 0)
        {
            // 重复注射：已有吸收延迟时，剩余时间减半；本剂与已有条目统一在新时间点生效。
            int newEndTick = now + Mathf.Max(1, remaining / 2);
            foreach (var e in pending)
            {
                if (e.pawn == p) e.endTick = newEndTick;
            }
            endTick = newEndTick;
        }
        pending.Add(new PendingLactatingEntry
        {
            pawn = p,
            rawSeverity = rawSeverity,
            endTick = endTick,
            toleranceBefore = toleranceBefore,
            ignoreTolerance = ignoreTolerance,
            baselineReserveDays = baselineReserveDays,
            marksDrugInduced = marksDrugInduced,
            appliesDrugLactationBurden = appliesDrugLactationBurden,
            highMoodSeverityThreshold = highMoodSeverityThreshold,
            lactatingGainCapModPercent = lactatingGainCapModPercent
        });
        if (MilkCumDefOf.MilkCum_AbsorptionDelay != null && p.health?.hediffSet?.GetFirstHediffOfDef(MilkCumDefOf.MilkCum_AbsorptionDelay) == null)
            p.health.AddHediff(MilkCumDefOf.MilkCum_AbsorptionDelay, p.GetBreastOrChestPart());
    }

    public override void WorldComponentTick()
    {
        base.WorldComponentTick();
        if (pending == null || pending.Count == 0) return;
        int now = Find.TickManager.TicksGame;
        for (int i = pending.Count - 1; i >= 0; i--)
        {
            var e = pending[i];
            if (e.pawn == null || e.pawn.Destroyed || e.pawn.Dead)
            {
                pending.RemoveAt(i);
                continue;
            }
            if (now < e.endTick) continue;
            pending.RemoveAt(i);
            // 同 tick 多剂：各剂用自己的耐受与豁免分别计算 ΔU，再相加，只生效/发心情一次。
            var due = new List<PendingLactatingEntry> { e };
            for (int j = pending.Count - 1; j >= 0; j--)
            {
                var other = pending[j];
                if (other.pawn != e.pawn || other.endTick > now) continue;
                due.Add(other);
                pending.RemoveAt(j);
                // 删掉外层游标之前的项时回退 i，保证同 tick 其它到期项不被跳过
                if (j < i) i--;
            }
            if (i > pending.Count) i = pending.Count;
            ApplyDelayedLactating(e.pawn, due);
        }
    }

    private static void ApplyDelayedLactating(Pawn pawn, List<PendingLactatingEntry> doses)
    {
        if (pawn?.health?.hediffSet == null || pawn.Dead || doses == null || doses.Count == 0) return;
        if (MilkCumDefOf.MilkCum_AbsorptionDelay != null && pawn.health.hediffSet.GetFirstHediffOfDef(MilkCumDefOf.MilkCum_AbsorptionDelay) is Hediff absorptionHediff)
            pawn.health.RemoveHediff(absorptionHediff);
        float rawSum = 0f;
        float deltaU = 0f;
        bool marks = false;
        bool burden = false;
        float highMoodThreshold = float.MaxValue;
        float gainPct = -1f;
        for (int i = 0; i < doses.Count; i++)
        {
            var dose = doses[i];
            rawSum += dose.rawSeverity;
            deltaU += MilkCumSettings.ComputeDoseReserveDays(
                pawn, dose.rawSeverity, dose.toleranceBefore, dose.ignoreTolerance, dose.baselineReserveDays);
            if (dose.marksDrugInduced) marks = true;
            if (dose.appliesDrugLactationBurden) burden = true;
            if (dose.highMoodSeverityThreshold > 0f)
                highMoodThreshold = Mathf.Min(highMoodThreshold, dose.highMoodSeverityThreshold);
            float resolvedGain = dose.lactatingGainCapModPercent < 0f
                ? MilkCumSettings.lactatingGainCapModPercent
                : dose.lactatingGainCapModPercent;
            gainPct = gainPct < 0f ? resolvedGain : Mathf.Max(gainPct, resolvedGain);
        }
        if (highMoodThreshold >= float.MaxValue * 0.5f)
            highMoodThreshold = 2f;
        if (gainPct < 0f)
            gainPct = MilkCumSettings.lactatingGainCapModPercent;
        bool existed = pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Lactating) != null;
        var hediff = pawn.health.GetOrAddHediff(HediffDefOf.Lactating, pawn.GetBreastOrChestPart()) as HediffWithComps;
        if (hediff?.comps == null) return;
        foreach (var c in hediff.comps)
        {
            if (c is HediffComp_MilkCumLactating comp)
            {
                comp.ApplySettledDose(rawSum, deltaU, newlyCreated: !existed, marks, burden, gainPct);
                break;
            }
        }
        ApplyProlactinMoodEffects(pawn, rawSum, highMoodThreshold);
        if (marks
            && MilkCumDefOf.MilkCum_FirstLactationDrug != null
            && pawn.needs?.mood?.thoughts?.memories != null
            && !pawn.needs.mood.thoughts.memories.Memories.Any(m => m.def == MilkCumDefOf.MilkCum_FirstLactationDrug))
            pawn.needs.mood.thoughts.memories.TryGainMemory(MilkCumDefOf.MilkCum_FirstLactationDrug);
    }

    /// <summary>药物生效后的心情：愉悦记忆 + 达到门槛时兴奋 hediff。</summary>
    public static void ApplyProlactinMoodEffects(Pawn pawn, float severity, float highMoodSeverityThreshold = 2f)
    {
        if (pawn == null) return;
        if (pawn.needs?.mood?.thoughts?.memories != null && MilkCumDefOf.MilkCum_Prolactin_Joy != null)
            pawn.needs.mood.thoughts.memories.TryGainMemory(MilkCumDefOf.MilkCum_Prolactin_Joy);
        if (highMoodSeverityThreshold > 0f
            && severity + 1e-4f >= highMoodSeverityThreshold
            && MilkCumDefOf.MilkCum_Prolactin_High != null)
        {
            var high = pawn.health.GetOrAddHediff(MilkCumDefOf.MilkCum_Prolactin_High, pawn.GetBreastOrChestPart());
            if (high.Severity < 1f) high.Severity = 1f;
        }
    }

    /// <summary>代谢率延迟 × 药吸收倍率。drugFactor≤0 时按 1。</summary>
    public static int GetAbsorptionDelayTicks(Pawn pawn, float drugAbsorptionDelayFactor = 1f)
    {
        float rate = Mathf.Clamp(GetMetabolicRate(pawn), 0.25f, 2f);
        float factor = Mathf.Lerp(1.5f, 0.5f, Mathf.InverseLerp(0.25f, 2f, rate));
        float drug = drugAbsorptionDelayFactor < 0f ? 1f : drugAbsorptionDelayFactor;
        return Mathf.Max(1, Mathf.RoundToInt(PoolModelConstants.BaseAbsorptionDelayTicks * factor * drug));
    }

    /// <summary>该小人在待生效队列中最早一批的剩余 tick（用于悬停显示）。无待生效则返回 0。</summary>
    public static int GetRemainingTicksForPawn(Pawn p)
    {
        if (p == null || Find.World == null) return 0;
        var comp = Find.World.GetComponent<WorldComponent_MilkCumAbsorptionDelay>();
        return comp?.GetRemainingTicksForPawnCore(p) ?? 0;
    }

    /// <summary>实例方法：该小人在本组件待生效队列中最早一批的剩余 tick。</summary>
    private int GetRemainingTicksForPawnCore(Pawn p)
    {
        if (p == null || pending == null || pending.Count == 0) return 0;
        int now = Find.TickManager.TicksGame;
        int minRemaining = int.MaxValue;
        foreach (var e in pending)
        {
            if (e.pawn != p || e.pawn.Destroyed) continue;
            int remaining = e.endTick - now;
            if (remaining < minRemaining) minRemaining = remaining;
        }
        // 队列里只有别人时 minRemaining 仍为 MaxValue；必须当成「本角色无待生效」
        if (minRemaining == int.MaxValue || minRemaining <= 0) return 0;
        return minRemaining;
    }

    /// <summary>取 pawn 代谢率代理（PawnUtility.BodyResourceGrowthSpeed，与池流速等处一致）。≤0、NaN 时返回 1f。见 记忆库/逻辑.md。</summary>
    private static float GetMetabolicRate(Pawn pawn)
    {
        if (pawn == null) return 1f;
        float v = PawnUtility.BodyResourceGrowthSpeed(pawn);
        if (float.IsNaN(v) || float.IsInfinity(v) || v <= 0f) return 1f;
        return v;
    }
}
