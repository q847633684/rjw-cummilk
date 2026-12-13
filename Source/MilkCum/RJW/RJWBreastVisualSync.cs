using System.Collections.Generic;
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
/// </summary>
public static class RJWBreastVisualSync
{
    public const float DeltaApplyThreshold = 0.01f;

    /// <summary>池步进末或设置变更时调用：按满度 ForceSize，或清本模拥有的 Force。</summary>
    public static void Sync(CompMilkCumMilkable milk)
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

        float maxF = Mathf.Max(0.01f, milk.maxFullness);
        float fill = milk.Fullness / maxF;
        float targetDelta = LactationPhysiologyMath.BreastVisualSeverityDelta(fill, PoolModelConstants.StretchCapFactor);

        var list = pawn.GetBreastList();
        if (list == null || list.Count == 0)
        {
            ClearOwnedForces(milk, dirty: true);
            return;
        }

        milk.EnsureVisualSyncMaps();
        bool anyDirty = false;
        var seenIds = new HashSet<string>();

        for (int i = 0; i < list.Count; i++)
        {
            Hediff h = list[i];
            if (h?.def == null || h is not ISexPartHediff isp) continue;
            HediffComp_SexPart comp = isp.GetPartComp();
            if (comp == null) continue;

            string id = BreastForceId(h, i);
            seenIds.Add(id);
            milk.visualLastAppliedDelta.TryGetValue(id, out float lastDelta);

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
            var orphan = new List<string>();
            foreach (string id in milk.visualForcedBreastIds)
            {
                if (!seenIds.Contains(id))
                    orphan.Add(id);
            }
            for (int o = 0; o < orphan.Count; o++)
            {
                string id = orphan[o];
                TryUnforceById(pawn, id, list);
                milk.visualForcedBreastIds.Remove(id);
                milk.visualLastAppliedDelta.Remove(id);
                anyDirty = true;
            }
        }

        if (anyDirty)
            DirtyGraphics(pawn);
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
        foreach (string id in milk.visualForcedBreastIds)
            TryUnforceById(pawn, id, list);
        milk.visualForcedBreastIds.Clear();
        milk.visualLastAppliedDelta?.Clear();
        if (dirty)
            DirtyGraphics(pawn);
    }

    static void TryUnforceById(Pawn pawn, string id, List<Hediff> list = null)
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

    public static string BreastForceId(Hediff h, int index)
    {
        if (h == null) return "null_" + index;
        if (h.loadID >= 0) return "L" + h.loadID;
        string part = h.Part?.def?.defName ?? "nopart";
        return h.def.defName + "_" + part + "_" + index;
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
