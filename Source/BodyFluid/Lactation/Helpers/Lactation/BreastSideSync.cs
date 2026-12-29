using System.Collections.Generic;
using BodyFluid.Core;
using RimWorld;
using rjw;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>人形泌乳时同步左右侧状态 Hediff；断奶/非泌乳清除。</summary>
public static class BreastSideSync
{
    const float SeverityEps = 0.02f;

    static readonly List<BreastPoolEntry> SyncPoolScratch = new(8);
    [System.ThreadStatic] static List<Hediff> scratchToRemove;
    [System.ThreadStatic] static HashSet<string> scratchWantKeys;

    static List<Hediff> ScratchToRemove => scratchToRemove ??= new List<Hediff>();
    static HashSet<string> ScratchWantKeys => scratchWantKeys ??= new HashSet<string>();

    /// <summary>左右状态跟随对应 RJW 乳房的可见性。</summary>
    public static bool IsSideVisible(Pawn pawn, string sideKey)
    {
        if (pawn == null || string.IsNullOrEmpty(sideKey)) return true;
        Hediff breast = pawn.FindBreastHediffBySideKey(sideKey);
        return breast == null || breast.Visible;
    }

    public static void Sync(Comp_BodyFluidMilkable milk, IReadOnlyList<BreastPoolEntry> entries = null)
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

        float baseMax = 0f;
        for (int i = 0; i < entries.Count; i++)
            baseMax += entries[i].Capacity;
        float adaptMult = milk.GetAdaptationCapacityMultiplier(baseMax);

        ScratchWantKeys.Clear();
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (string.IsNullOrEmpty(e.Key)) continue;
            BodyPartRecord part = pawn.GetBreastSidePart(e.IsLeft);
            if (part == null) continue;
            ScratchWantKeys.Add(e.Key);
            HediffDef def = e.IsLeft ? BodyFluidDefOf.BodyFluid_BreastSideLeft : BodyFluidDefOf.BodyFluid_BreastSideRight;
            if (def == null) continue;

            float baseCap = e.Capacity * adaptMult;
            float full = milk.GetFullnessForKey(e.Key);
            float sev = BreastAsymmetryMath.SideSeverityFromFill(full, baseCap, e.StretchCapFactor);

            var existing = FindSide(pawn, def, e.Key);
            if (existing == null)
            {
                var h = (Hediff_BodyFluidBreastSide)HediffMaker.MakeHediff(def, pawn, part);
                h.sideKey = e.Key;
                h.pairIndex = e.PairIndex;
                h.isLeft = e.IsLeft;
                h.parentBreastLoadId = e.ParentBreastLoadId;
                h.Severity = Mathf.Max(0.01f, sev);
                pawn.health.AddHediff(h, part);
            }
            else
            {
                existing.pairIndex = e.PairIndex;
                existing.isLeft = e.IsLeft;
                existing.parentBreastLoadId = e.ParentBreastLoadId;
                if (existing.Part != part)
                    existing.Part = part;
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
            if (list[i] is Hediff_BodyFluidBreastSide)
                ScratchToRemove.Add(list[i]);
        }
        for (int i = 0; i < ScratchToRemove.Count; i++)
            pawn.health.RemoveHediff(ScratchToRemove[i]);
        ScratchToRemove.Clear();
    }

    static Hediff_BodyFluidBreastSide FindSide(Pawn pawn, HediffDef def, string sideKey)
    {
        var list = pawn.health.hediffSet.hediffs;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] is Hediff_BodyFluidBreastSide s && s.def == def && s.sideKey == sideKey)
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
            if (list[i] is not Hediff_BodyFluidBreastSide s) continue;
            if (string.IsNullOrEmpty(s.sideKey) || !wantKeys.Contains(s.sideKey))
                ScratchToRemove.Add(s);
        }
        for (int i = 0; i < ScratchToRemove.Count; i++)
            pawn.health.RemoveHediff(ScratchToRemove[i]);
        ScratchToRemove.Clear();
    }
}
