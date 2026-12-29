using BodyFluid.Core;
using RimWorld;
using UnityEngine;
using Verse;

namespace BodyFluid.Bond;

/// <summary>#21 深度共鸣、#42 濒死牵挂、丧偶余波。</summary>
public static class TwinBondUtility
{
    public static void ApplyContractMarks(Pawn a, Pawn b)
    {
        TryAddContractMark(a);
        TryAddContractMark(b);
        SyncEmpathyHediff(a, b, true);
    }

    static void TryAddContractMark(Pawn pawn)
    {
        HediffDef def = BodyFluidDefOf.BodyFluid_TwinContractMark;
        if (def == null || pawn?.health == null) return;
        if (!pawn.health.hediffSet.HasHediff(def))
            pawn.health.AddHediff(def);
    }

    public static void SyncEmpathyHediff(Pawn a, Pawn b, bool on)
    {
        HediffDef def = BodyFluidDefOf.BodyFluid_TwinBondEmpathy;
        if (def == null) return;
        SetEmpathy(a, on);
        SetEmpathy(b, on);
    }

    static void SetEmpathy(Pawn pawn, bool on)
    {
        if (pawn?.health == null) return;
        Hediff existing = pawn.health.hediffSet.GetFirstHediffOfDef(BodyFluidDefOf.BodyFluid_TwinBondEmpathy);
        if (on && existing == null)
            pawn.health.AddHediff(BodyFluidDefOf.BodyFluid_TwinBondEmpathy);
        else if (!on && existing != null)
            pawn.health.RemoveHediff(existing);
    }

    public static void OnPartnerDeath(Pawn survivor, Pawn dead)
    {
        if (!SiblingBondUtility.IsAdultHumanlike(survivor)) return;
        survivor.needs?.mood?.thoughts?.memories?.TryGainMemory(BodyFluidDefOf.BodyFluid_SiblingMemorialGrief, dead);
        TwinBondUtility.SyncEmpathyHediff(survivor, dead, false);
        HediffDef near = BodyFluidDefOf.BodyFluid_TwinNearDeathAnguish;
        if (near != null && survivor.health.hediffSet.GetFirstHediffOfDef(near) == null)
            survivor.health.AddHediff(near);
    }

    public static void TickEmpathyPainShare(Pawn a, Pawn b)
    {
        if (!SiblingBondState.DeepEmpathyEnabled(a, b)) return;
        if (!SiblingBondEnvironmentHelper.SameRoom(a, b)) return;
        SharePainIfWorse(a, b);
        SharePainIfWorse(b, a);
    }

    static void SharePainIfWorse(Pawn feeler, Pawn other)
    {
        if (feeler == null || other == null) return;
        float pa = feeler.health?.hediffSet?.PainTotal ?? 0f;
        float pb = other.health?.hediffSet?.PainTotal ?? 0f;
        if (pb <= pa + 0.05f) return;
        if (pb > pa + 0.12f)
            SiblingBondState.NudgeEmotion(feeler, other, 1f, 3f, 0f);
    }

    public static void TickPairLowFrequency(Pawn a, Pawn b)
    {
        if (a == null || b == null) return;
        TickEmpathyPainShare(a, b);
        TryNearDeathProtect(a);
        TryNearDeathProtect(b);
    }

    public static void TryNearDeathProtect(Pawn pawn)
    {
        if (!SiblingBondUtility.TryGetAdultSiblingPartner(pawn, out Pawn partner)) return;
        if (!SiblingBondState.IsContractActive(pawn, partner)) return;
        float hp = pawn.health?.summaryHealth?.SummaryHealthPercent ?? 1f;
        if (hp > 0.12f) return;
        HediffDef h = BodyFluidDefOf.BodyFluid_TwinNearDeathAnguish;
        if (h != null && !pawn.health.hediffSet.HasHediff(h))
            pawn.health.AddHediff(h);
        if (!partner.Downed && partner.Map == pawn.Map && partner.Awake()
            && partner.Position.InHorDistOf(pawn.Position, 14f))
            SiblingBondState.NudgeEmotion(partner, pawn, 4f, 6f, 0f);
    }
}