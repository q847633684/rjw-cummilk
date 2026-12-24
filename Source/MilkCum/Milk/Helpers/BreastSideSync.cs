using System.Collections.Generic;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Data;
using RimWorld;
using rjw;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Helpers;

/// <summary>人形泌乳时同步左右侧状态 Hediff；断奶/非泌乳清除。</summary>
public static class BreastSideSync
{
    const float SeverityEps = 0.02f;

    static readonly List<BreastPoolEntry> SyncPoolScratch = new(8);
    [System.ThreadStatic] static List<Hediff> scratchToRemove;
    [System.ThreadStatic] static HashSet<string> scratchWantKeys;

    static List<Hediff> ScratchToRemove => scratchToRemove ??= new List<Hediff>();
    static HashSet<string> ScratchWantKeys => scratchWantKeys ??= new HashSet<string>();

    /// <summary>左右状态跟随对应 RJW 乳房的可见性（隐藏或未发现时不显示）。</summary>
    public static bool IsSideVisible(Pawn pawn, string sideKey)
    {
        if (pawn == null || string.IsNullOrEmpty(sideKey)) return true;
        var list = pawn.GetBreastList();
        if (list == null || list.Count == 0) return true;
        string pool = BreastPoolExtensions.GetPoolKeyFromSideKey(sideKey);
        int u = pool.LastIndexOf('_');
        if (u < 0 || !int.TryParse(pool.Substring(u + 1), out int idx)) return true;
        if (idx < 0 || idx >= list.Count) return true;
        Hediff breast = list[idx];
        return breast == null || breast.Visible;
    }

    public static void Sync(CompMilkCumMilkable milk, IReadOnlyList<BreastPoolEntry> entries = null)
    {
        if (milk?.parent is not Pawn pawn) return;
        if (!pawn.RaceProps.Humanlike || !pawn.IsLactating() || pawn.health?.hediffSet == null)
        {
            ClearAll(pawn);
            return;
        }

        if (entries == null)
        {
            pawn.GetBreastPoolEntries(SyncPoolScratch);
            entries = SyncPoolScratch;
        }
        if (entries == null || entries.Count == 0)
        {
            ClearAll(pawn);
            return;
        }

        BodyPartRecord part = pawn.GetBreastOrChestPart();
        float baseMax = 0f;
        for (int i = 0; i < entries.Count; i++)
            baseMax += entries[i].Capacity;
        float adaptMult = milk.GetAdaptationCapacityMultiplier(baseMax);

        ScratchWantKeys.Clear();
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (string.IsNullOrEmpty(e.Key)) continue;
            ScratchWantKeys.Add(e.Key);
            HediffDef def = e.IsLeft ? MilkCumDefOf.MilkCum_BreastSideLeft : MilkCumDefOf.MilkCum_BreastSideRight;
            if (def == null) continue;

            float baseCap = e.Capacity * adaptMult;
            float full = milk.GetFullnessForKey(e.Key);
            float sev = BreastAsymmetryMath.SideSeverityFromFill(full, baseCap, e.StretchCapFactor);

            var existing = FindSide(pawn, def, e.Key);
            if (existing == null)
            {
                var h = (Hediff_MilkCumBreastSide)HediffMaker.MakeHediff(def, pawn, part);
                h.sideKey = e.Key;
                h.pairIndex = e.PairIndex;
                h.isLeft = e.IsLeft;
                h.Severity = Mathf.Max(0.01f, sev);
                pawn.health.AddHediff(h, part);
            }
            else
            {
                existing.pairIndex = e.PairIndex;
                existing.isLeft = e.IsLeft;
                if (Mathf.Abs(existing.Severity - sev) >= SeverityEps)
                    existing.Severity = Mathf.Max(0.01f, sev);
            }
        }

        RemoveOrphans(pawn, ScratchWantKeys);
    }

    public static void ClearAll(Pawn pawn)
    {
        if (pawn?.health?.hediffSet?.hediffs == null) return;
        ScratchToRemove.Clear();
        var list = pawn.health.hediffSet.hediffs;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] is Hediff_MilkCumBreastSide)
                ScratchToRemove.Add(list[i]);
        }
        for (int i = 0; i < ScratchToRemove.Count; i++)
            pawn.health.RemoveHediff(ScratchToRemove[i]);
        ScratchToRemove.Clear();
    }

    static Hediff_MilkCumBreastSide FindSide(Pawn pawn, HediffDef def, string sideKey)
    {
        var list = pawn.health.hediffSet.hediffs;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] is Hediff_MilkCumBreastSide s && s.def == def && s.sideKey == sideKey)
                return s;
        }
        return null;
    }

    static void RemoveOrphans(Pawn pawn, HashSet<string> wantKeys)
    {
        ScratchToRemove.Clear();
        var list = pawn.health.hediffSet.hediffs;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] is not Hediff_MilkCumBreastSide s) continue;
            if (string.IsNullOrEmpty(s.sideKey) || !wantKeys.Contains(s.sideKey))
                ScratchToRemove.Add(s);
        }
        for (int i = 0; i < ScratchToRemove.Count; i++)
            pawn.health.RemoveHediff(ScratchToRemove[i]);
        ScratchToRemove.Clear();
    }
}
