using BodyFluid.Core;
using RimWorld;
using UnityEngine;
using Verse;

namespace BodyFluid.Bond;

/// <summary>成年项 #24/#28/#31/#38 等轻量扩展（不含生育/基因/克隆）。</summary>
public static class SiblingBondAdultExtrasHelper
{
    public static void TickPair(Pawn a, Pawn b, GameComponent_SiblingBond.PairRecord rec)
    {
        TryCoWorkMirror(a, b, rec);
        TryRescueDrive(a, b, rec);
        TryRescueDrive(b, a, rec);
    }

    public static void TryNightTalk(Pawn a, Pawn b)
    {
        if (!SiblingBondState.PassesEventGate(a, b, SiblingBondStage.Bonded)) return;
        if (!SiblingBondEnvironmentHelper.ShareBed(a, b)) return;
        if (!a.Awake() || !b.Awake()) return;
        if (!Rand.Chance(0.06f)) return;
        GainNightTalk(a, b);
        GainNightTalk(b, a);
    }

    static void GainNightTalk(Pawn pawn, Pawn partner)
    {
        ThoughtDef t = BodyFluidDefOf.BodyFluid_SiblingNightTalk;
        pawn?.needs?.mood?.thoughts?.memories?.TryGainMemory(t, partner);
    }

    static void TryCoWorkMirror(Pawn a, Pawn b, GameComponent_SiblingBond.PairRecord rec)
    {
        if (!SiblingBondState.PassesEventGate(a, b, SiblingBondStage.Bonded)) return;
        if (!SiblingBondEnvironmentHelper.SameRoom(a, b)) return;
        if (a.CurJob == null || b.CurJob == null) return;
        HediffDef h = BodyFluidDefOf.BodyFluid_SiblingCoWorkMirror;
        if (h == null) return;
        TryAddBriefHediff(a, h);
        TryAddBriefHediff(b, h);
    }

    static void TryRescueDrive(Pawn rescuer, Pawn patient, GameComponent_SiblingBond.PairRecord rec)
    {
        if (!SiblingBondState.PassesEventGate(rescuer, patient, SiblingBondStage.Bonded)) return;
        if (patient.Map != rescuer.Map || !patient.Spawned) return;
        bool crisis = patient.Downed
            || patient.health?.hediffSet?.BleedRateTotal > 0.35f
            || (patient.guest?.GuestStatus == GuestStatus.Prisoner && patient.HostFaction != rescuer.Faction);
        if (!crisis) return;
        HediffDef h = BodyFluidDefOf.BodyFluid_SiblingRescueDrive;
        if (h != null && !rescuer.health.hediffSet.HasHediff(h))
            rescuer.health.AddHediff(h);
    }

    public static float InsultChanceMultiplier(Pawn a, Pawn b)
    {
        if (!SiblingBondUtility.IsAdultSiblingRomancePair(a, b)) return 1f;
        if (!SiblingBondState.PassesEventGate(a, b, SiblingBondStage.Basic)) return 1f;
        float moodA = a.needs?.mood?.CurLevelPercentage ?? 0.5f;
        float moodB = b.needs?.mood?.CurLevelPercentage ?? 0.5f;
        if (moodA < 0.35f || moodB < 0.35f) return 0.25f;
        return 0.55f;
    }

    public static void NotifyOutsiderMeddle(Pawn victim, Pawn actor)
    {
        if (!SiblingBondUtility.TryGetAdultSiblingPartner(victim, out Pawn partner) || partner == actor) return;
        if (SiblingBondState.GetStage(victim, partner) < SiblingBondStage.Bonded) return;
        ThoughtDef j = BodyFluidDefOf.BodyFluid_SiblingGuardJealousy;
        if (j != null)
            partner.needs?.mood?.thoughts?.memories?.TryGainMemory(j, actor);
        SiblingBondState.NudgeEmotion(partner, victim, -2f, 0f, 6f);
        Messages.Message("BodyFluid.SiblingBond.GuardJealousy".Translate(partner.LabelShort, actor.LabelShort),
            partner, MessageTypeDefOf.NegativeEvent);
    }

    static void TryAddBriefHediff(Pawn pawn, HediffDef def)
    {
        if (pawn?.health == null || def == null) return;
        if (!pawn.health.hediffSet.HasHediff(def))
            pawn.health.AddHediff(def);
    }
}