using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace MilkCum.Milk.Comps;

public enum HediffApparelFilterMode : byte
{
    Contains,
    StartsWith,
    EndsWith,
    Equals,
    Excludes,
}

public enum HediffApparelSeverityMode : byte
{
    None,
    Durability,
    Quality,
}

public class CompProperties_HediffApparel : CompProperties
{
    public HediffDef hediffDef;
    public List<BodyPartDef> partsToAffect;
    public List<BodyPartGroupDef> groupsToAffect;
    public List<string> filterTerms;
    public HediffApparelFilterMode filterMode;
    public HediffApparelSeverityMode severityMode;
    public bool global;

    public CompProperties_HediffApparel() => compClass = typeof(CompHediffApparel);
}

/// <summary>穿着时为 pawn 添加/维护装备关联 Hediff（自 S16 Extensions 收编）。</summary>
public class CompHediffApparel : ThingComp
{
    public const string AddHediffsToPawnSignal = "HediffApparel_AddHediffsToPawnSignal";
    public const string RemoveHediffsFromPawnSignal = "HediffApparel_RemoveHediffsFromPawnSignal";

    float lastSeverity = -1f;
    Pawn lastWearer;

    CompProperties_HediffApparel Props => (CompProperties_HediffApparel)props;

    List<Hediff> GetHediffs(Pawn pawn)
    {
        var partRecords = GetPartsToAffect(pawn).ToList();
        return pawn.health.hediffSet.hediffs.Where(d =>
            d.def == Props.hediffDef && (Props.global || partRecords.Contains(d.Part))).ToList();
    }

    IEnumerable<BodyPartRecord> GetPartsToAffect(Pawn pawn)
    {
        if (Props.partsToAffect.NullOrEmpty() && Props.groupsToAffect.NullOrEmpty())
            return new BodyPartRecord[] { null };

        IEnumerable<BodyPartRecord> parts = pawn.health.hediffSet.GetNotMissingParts();
        if (!Props.filterTerms.NullOrEmpty())
        {
            parts = Props.filterMode switch
            {
                HediffApparelFilterMode.Contains => parts.Where(r =>
                    Props.filterTerms.Any(f => r.Label.Contains(f))),
                HediffApparelFilterMode.StartsWith => parts.Where(r =>
                    Props.filterTerms.Any(f => r.Label.StartsWith(f))),
                HediffApparelFilterMode.EndsWith => parts.Where(r =>
                    Props.filterTerms.Any(f => r.Label.EndsWith(f))),
                HediffApparelFilterMode.Equals => parts.Where(r =>
                    Props.filterTerms.Any(f => r.Label.Equals(f))),
                HediffApparelFilterMode.Excludes => parts.Where(r =>
                    !Props.filterTerms.Any(f => r.Label.Contains(f))),
                _ => parts,
            };
        }

        var result = new List<BodyPartRecord>();
        if (!Props.partsToAffect.NullOrEmpty())
            result.AddRange(parts.Where(p => Props.partsToAffect.Contains(p.def)));
        if (!Props.groupsToAffect.NullOrEmpty())
            result.AddRange(parts.Where(p => Props.groupsToAffect.Intersect(p.groups).Any()));
        return result.Distinct();
    }

    void RemoveHediffs(Pawn pawn)
    {
        if (pawn.DestroyedOrNull()) return;
        foreach (var hediff in GetHediffs(pawn))
            pawn.health.RemoveHediff(hediff);
    }

    void AddHediffs(Pawn pawn)
    {
        if (pawn.DestroyedOrNull()) return;
        var partsToAffect = GetPartsToAffect(pawn).ToList();
        if (partsToAffect.Count == 0) return;
        foreach (var part in partsToAffect)
        {
            if (!pawn.health.hediffSet.HasHediff(Props.hediffDef, part, false))
                pawn.health.AddHediff(HediffMaker.MakeHediff(Props.hediffDef, pawn, part));
        }

        UpdateSeverity(pawn, HediffApparelSeverityMode.Quality);
    }

    void UpdateSeverity(Pawn pawn, HediffApparelSeverityMode severityMode)
    {
        if (severityMode != Props.severityMode || pawn.DestroyedOrNull()) return;

        float severity = Props.hediffDef.initialSeverity;
        switch (severityMode)
        {
            case HediffApparelSeverityMode.Durability:
                severity = (float)parent.HitPoints / parent.MaxHitPoints;
                break;
            case HediffApparelSeverityMode.Quality:
                if (!parent.TryGetQuality(out var qc))
                    Log.Warning($"CompHediffApparel: severityMode=Quality but {parent.Label} has no quality.");
                else
                    severity = ((float)qc + 1f) / Enum.GetNames(typeof(QualityCategory)).Length;
                break;
        }

        float rounded = (float)Math.Round(severity, 3);
        if (Math.Abs(lastSeverity - rounded) < 0.0001f) return;
        foreach (var hediff in GetHediffs(pawn))
            hediff.Severity = rounded;
        lastSeverity = rounded;
    }

    public override void PostDestroy(DestroyMode mode, Map previousMap)
    {
        base.PostDestroy(mode, previousMap);
        RemoveHediffs(lastWearer);
    }

    public override void ReceiveCompSignal(string signal)
    {
        switch (signal)
        {
            case AddHediffsToPawnSignal:
                lastWearer = parent is Apparel apparel ? apparel.Wearer : null;
                AddHediffs(lastWearer);
                break;
            case RemoveHediffsFromPawnSignal:
                RemoveHediffs(lastWearer);
                lastWearer = null;
                break;
            default:
                base.ReceiveCompSignal(signal);
                break;
        }
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        if (parent is not Apparel apparel) return;
        if (apparel.Wearer != lastWearer)
        {
            RemoveHediffs(lastWearer);
            AddHediffs(apparel.Wearer);
            lastWearer = apparel.Wearer;
            lastSeverity = -1f;
        }

        if (apparel.Wearer.DestroyedOrNull() || !apparel.Wearer.IsHashIntervalTick(60, 250)) return;
        UpdateSeverity(apparel.Wearer, HediffApparelSeverityMode.Durability);
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_References.Look(ref lastWearer, "lastWearer", false);
    }
}

[HarmonyPatch(typeof(Pawn_ApparelTracker), nameof(Pawn_ApparelTracker.Notify_ApparelAdded))]
static class Patch_Pawn_ApparelTracker_Notify_ApparelAdded_HediffApparel
{
    [HarmonyPriority(800)]
    static void Postfix(Apparel apparel)
    {
        if (apparel.Wearer == null) return;
        apparel.BroadcastCompSignal(CompHediffApparel.AddHediffsToPawnSignal);
    }
}

[HarmonyPatch(typeof(Pawn_ApparelTracker), nameof(Pawn_ApparelTracker.Notify_ApparelRemoved))]
static class Patch_Pawn_ApparelTracker_Notify_ApparelRemoved_HediffApparel
{
    [HarmonyPriority(800)]
    static void Postfix(Apparel apparel)
    {
        if (apparel.Wearer != null) return;
        apparel.BroadcastCompSignal(CompHediffApparel.RemoveHediffsFromPawnSignal);
    }
}