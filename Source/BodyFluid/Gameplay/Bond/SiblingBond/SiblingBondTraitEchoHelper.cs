using BodyFluid.Core;
using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Gear;

namespace BodyFluid.Bond;

/// <summary>#44：同房或对连时半效共享伴侣核心特质调节。</summary>
public static class SiblingBondTraitEchoHelper
{
    static readonly HashSet<string> PositiveTraits = new()
    {
        "Tough", "IronWilled", "FastLearner", "Industrious", "Jogger", "QuickSleeper",
        "CarefulShooter", "Bloodlust", "PsychicallySensitive",
    };

    static readonly HashSet<string> NegativeTraits = new()
    {
        "Nervous", "Volatile", "Wimp", "Sensitive", "Pyromaniac", "ChemicalInterest",
    };

    public static void TickPair(Pawn a, Pawn b)
    {
        if (!SiblingBondState.PassesEventGate(a, b, SiblingBondStage.Bonded)) return;
        bool linked = CatheterLinkUtility.TryGetActiveLink(a, out Pawn link) && link == b;
        if (!linked && !SiblingBondEnvironmentHelper.SameRoom(a, b) && !SiblingBondEnvironmentHelper.ShareBed(a, b))
        {
            ClearEcho(a);
            ClearEcho(b);
            return;
        }
        SyncEcho(a, b);
        SyncEcho(b, a);
    }

    static void SyncEcho(Pawn host, Pawn donor)
    {
        HediffDef def = BodyFluidDefOf.BodyFluid_SiblingTraitEcho;
        if (def == null || host?.health == null || donor?.story?.traits == null) return;
        float pos = 0f;
        float neg = 0f;
        foreach (Trait tr in donor.story.traits.allTraits)
        {
            if (tr?.def == null) continue;
            string n = tr.def.defName;
            if (PositiveTraits.Contains(n)) pos += 1f;
            else if (NegativeTraits.Contains(n)) neg += 1f;
        }
        if (pos <= 0f && neg <= 0f)
        {
            ClearEcho(host);
            return;
        }
        Hediff h = host.health.hediffSet.GetFirstHediffOfDef(def);
        if (h == null) h = host.health.AddHediff(def);
        float sev = Mathf.Clamp(pos * 0.18f + neg * 0.12f, 0.1f, 0.9f);
        h.Severity = sev;
        if (h.TryGetComp<HediffComp_SiblingTraitEcho>() is { } comp)
            comp.donorId = donor.thingIDNumber;
    }

    static void ClearEcho(Pawn pawn)
    {
        HediffDef def = BodyFluidDefOf.BodyFluid_SiblingTraitEcho;
        if (def == null || pawn?.health == null) return;
        Hediff h = pawn.health.hediffSet.GetFirstHediffOfDef(def);
        if (h != null) pawn.health.RemoveHediff(h);
    }
}