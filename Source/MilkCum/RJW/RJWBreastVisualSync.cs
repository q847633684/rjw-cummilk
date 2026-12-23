using System.Collections.Generic;
using MilkCum.Compat;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Data;
using MilkCum.Milk.Helpers;
using rjw;
using UnityEngine;
using Verse;

namespace MilkCum.RJW;

/// <summary>
/// 涨奶/撑大 → RJW ForceSize 可逆视觉差值。容量仍读 baseSize；关开关/断奶 Unforce。
/// 热路径用 int 键 + static scratch，避免 60-tick 托管分配。按对 StretchCapFactor（Slime 1.5×）。
/// </summary>
public static class RJWBreastVisualSync
{
    public const float DeltaApplyThreshold = 0.01f;

    static readonly HashSet<int> ScratchSeenIds = new();
    static readonly List<int> ScratchOrphanIds = new();
    static readonly List<BreastPoolEntry> ScratchPoolEntries = new(4);

    /// <summary>池步进末或设置变更时调用：按满度 ForceSize，或清本模拥有的 Force。</summary>
    /// <param name="entries">可选；UpdateMilkPools 已取过则传入，避免再扫/再分配。</param>
    public static void Sync(CompMilkCumMilkable milk, IReadOnlyList<BreastPoolEntry> entries = null)
    {
        if (milk?.parent is not Pawn pawn) return;
        bool allow = MilkCumSettings.enableRjwBreastVisualSync
            && MilkCumSettings.rjwBreastSizeEnabled
            && pawn.IsLactating();
        if (!allow)
        {
            ClearOwnedForces(milk, dirty: true);
            return;
        }

        var list = pawn.GetBreastList();
        if (list == null || list.Count == 0)
        {
            ClearOwnedForces(milk, dirty: true);
            return;
        }

        if (entries == null)
        {
            pawn.GetBreastPoolEntries(ScratchPoolEntries);
            entries = ScratchPoolEntries;
        }

        float adaptMult = 1f;
        if (entries.Count > 0)
        {
            float baseMax = 0f;
            for (int i = 0; i < entries.Count; i++)
                baseMax += entries[i].Capacity;
            adaptMult = milk.GetAdaptationCapacityMultiplier(baseMax);
        }

        milk.EnsureVisualSyncMaps();
        bool anyDirty = false;
        ScratchSeenIds.Clear();

        // 与 FillBreastPoolEntries 同序：有 def 且非 Exclude 才占一个 PairIndex；缺 SexPartComp 仍推进序号以免错位
        int poolPair = 0;
        for (int i = 0; i < list.Count; i++)
        {
            Hediff h = list[i];
            if (h?.def == null) continue;

            var trait = RJWBreastTypeProfile.Get(h.def);
            if (trait.ExcludeFromMilkPool)
            {
                // 排除胸型不占 PairIndex（与 FillBreastPoolEntries 同序）；仅已注册 loadID 才清理本模 Force。
                if (h.loadID >= 0 && h is ISexPartHediff ispEx)
                {
                    int idEx = BreastForceId(h, i);
                    var cEx = ispEx.GetPartComp();
                    milk.visualLastAppliedDelta.TryGetValue(idEx, out float lastEx);
                    if (cEx != null && (milk.visualForcedBreastIds.Contains(idEx) || lastEx > 0f))
                    {
                        if (cEx.HasForcedSize)
                            cEx.UnforceSize();
                        milk.visualForcedBreastIds.Remove(idEx);
                        milk.visualLastAppliedDelta.Remove(idEx);
                        anyDirty = true;
                    }
                }
                continue;
            }

            // 与 FillBreastPoolEntries 严格同序：非排除即占一个 PairIndex，再跳过未注册 loadID 的 Hediff，
            // 避免 poolPair 与池条目序号错位（RISK-03 残余复核）。
            int pairIndex = poolPair++;
            if (h.loadID < 0)
                continue;
            int id = BreastForceId(h, i);
            if (h is not ISexPartHediff isp) continue;
            HediffComp_SexPart comp = isp.GetPartComp();
            if (comp == null) continue;
            if (ShouldSkipExternalOverride(h, comp, pawn, milk, i)) continue;

            ScratchSeenIds.Add(id);
            milk.visualLastAppliedDelta.TryGetValue(id, out float lastDelta);

            float stretchCap = trait.StretchCapFactor > 0.01f ? trait.StretchCapFactor : PoolModelConstants.StretchCapFactor;
            float fill = ResolvePairFill(milk, entries, pairIndex, adaptMult);
            float peakSide = ResolvePairPeakSideFill(milk, entries, pairIndex, adaptMult);
            float asymBoost = Mathf.Clamp01((peakSide - fill) * 1.8f);
            float targetDelta = LactationPhysiologyMath.BreastVisualSeverityDelta(fill, stretchCap)
                + LactationPhysiologyMath.BreastVisualSeverityDelta(peakSide, stretchCap) * asymBoost * 0.45f;

            if (targetDelta <= 1e-4f)
            {
                if (milk.visualForcedBreastIds.Contains(id) || lastDelta > 0f)
                {
                    if (comp.HasForcedSize)
                        comp.UnforceSize();
                    milk.visualForcedBreastIds.Remove(id);
                    milk.visualLastAppliedDelta.Remove(id);
                    anyDirty = true;
                }
                continue;
            }

            if (Mathf.Abs(targetDelta - lastDelta) < DeltaApplyThreshold
                && milk.visualForcedBreastIds.Contains(id)
                && comp.HasForcedSize)
                continue;

            float body = Mathf.Max(0.01f, pawn.BodySize);
            comp.ForceSize(comp.baseSize + targetDelta * body);
            milk.visualForcedBreastIds.Add(id);
            milk.visualLastAppliedDelta[id] = targetDelta;
            anyDirty = true;
        }

        if (milk.visualForcedBreastIds.Count > 0)
        {
            ScratchOrphanIds.Clear();
            foreach (int id in milk.visualForcedBreastIds)
            {
                if (!ScratchSeenIds.Contains(id))
                    ScratchOrphanIds.Add(id);
            }
            for (int o = 0; o < ScratchOrphanIds.Count; o++)
            {
                int id = ScratchOrphanIds[o];
                TryUnforceById(pawn, id, list);
                milk.visualForcedBreastIds.Remove(id);
                milk.visualLastAppliedDelta.Remove(id);
                anyDirty = true;
            }
        }

        if (anyDirty)
            DirtyGraphics(pawn);
    }

    /// <summary>该对相对适应后基础容量的满度（1=满基础；可至 StretchCap）。</summary>
    static float ResolvePairFill(CompMilkCumMilkable milk, IReadOnlyList<BreastPoolEntry> entries, int pairIndex, float adaptMult)
    {
        if (milk == null || entries == null || entries.Count == 0)
            return milk != null ? milk.Fullness / Mathf.Max(0.01f, milk.maxFullness) : 0f;
        float full = 0f, baseCap = 0f;
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (e.PairIndex != pairIndex) continue;
            full += milk.GetFullnessForKey(e.Key);
            baseCap += e.Capacity * adaptMult;
        }
        if (baseCap < 1e-4f)
            return 0f;
        return full / baseCap;
    }

    /// <summary>该对内更满侧相对基础容量的满度（用于在一侧先顶满时叠视觉）。</summary>
    static float ResolvePairPeakSideFill(CompMilkCumMilkable milk, IReadOnlyList<BreastPoolEntry> entries, int pairIndex, float adaptMult)
    {
        if (milk == null || entries == null || entries.Count == 0) return 0f;
        float peak = 0f;
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (e.PairIndex != pairIndex) continue;
            float baseCap = e.Capacity * adaptMult;
            if (baseCap < 1e-4f) continue;
            peak = Mathf.Max(peak, milk.GetFullnessForKey(e.Key) / baseCap);
        }
        return peak;
    }

    /// <summary>断奶 / 关开关：还原本模 Force。</summary>
    public static void ClearOwnedForces(CompMilkCumMilkable milk, bool dirty)
    {
        if (milk?.parent is not Pawn pawn) return;
        milk.EnsureVisualSyncMaps();
        if (milk.visualForcedBreastIds == null || milk.visualForcedBreastIds.Count == 0)
        {
            milk.visualLastAppliedDelta?.Clear();
            return;
        }
        var list = pawn.GetBreastList();
        foreach (int id in milk.visualForcedBreastIds)
            TryUnforceById(pawn, id, list);
        milk.visualForcedBreastIds.Clear();
        milk.visualLastAppliedDelta?.Clear();
        if (dirty)
            DirtyGraphics(pawn);
    }

    static void TryUnforceById(Pawn pawn, int id, List<Hediff> list = null)
    {
        list ??= pawn.GetBreastList();
        if (list == null) return;
        for (int i = 0; i < list.Count; i++)
        {
            Hediff h = list[i];
            if (h == null || BreastForceId(h, i) != id) continue;
            if (h is ISexPartHediff isp)
            {
                var comp = isp.GetPartComp();
                if (comp != null && comp.HasForcedSize)
                    comp.UnforceSize();
            }
            return;
        }
    }

    /// <summary>loadID≥0 直接用；未注册用 -1-index（与正 loadID 不撞）。</summary>
    public static int BreastForceId(Hediff h, int index)
    {
        if (h != null && h.loadID >= 0) return h.loadID;
        return -1 - index;
    }

    /// <summary>该乳房当前的 ForceSize 是否由本模施加。</summary>
    public static bool IsMilkCumOwnedForce(CompMilkCumMilkable milk, Hediff h, int index = -1)
    {
        if (milk?.visualForcedBreastIds == null || milk.visualForcedBreastIds.Count == 0 || h == null)
            return false;
        if (h.loadID >= 0)
            return milk.visualForcedBreastIds.Contains(h.loadID);
        if (index >= 0)
            return milk.visualForcedBreastIds.Contains(BreastForceId(h, index));
        return false;
    }

    /// <summary>
    /// 检测外部覆写（第三方 ForceSize、绕开 baseSize 直接改 Severity、或 rjw_genes_no_breasts）。
    /// 返回 true 时视觉涨乳必须跳过该乳房，且绝不调用 UnforceSize()，避免顶掉外部效果。
    /// </summary>
    public static bool ShouldSkipExternalOverride(Hediff h, HediffComp_SexPart comp, Pawn pawn, CompMilkCumMilkable milk, int index)
    {
        if (h == null || comp == null || pawn == null) return false;
        bool owned = IsMilkCumOwnedForce(milk, h, index);
        if (RjwGenesCompat.HasNoBreastsGene(pawn))
        {
            if (owned && milk != null)
            {
                int id = BreastForceId(h, index);
                milk.visualForcedBreastIds?.Remove(id);
                milk.visualLastAppliedDelta?.Remove(id);
            }
            return true;
        }
        if (!owned)
        {
            if (comp.HasForcedSize)
                return true;
            float expectedSev = Mathf.Max(0f, comp.baseSize / Mathf.Max(0.01f, pawn.BodySize));
            if (Mathf.Abs(h.Severity - expectedSev) > 0.01f)
                return true;
        }
        return false;
    }

    static void DirtyGraphics(Pawn pawn)
    {
        try
        {
            pawn?.Drawer?.renderer?.SetAllGraphicsDirty();
        }
        catch (System.Exception e)
        {
            Log.WarningOnce($"[MilkCum] SetAllGraphicsDirty failed: {e.Message}", 0x4D434608);
        }
    }
}
