using BodyFluid.Compat;
using BodyFluid.Core;
using RimWorld;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Gear;

namespace BodyFluid.Bond;

public static class ArchiveCodes
{
    public const int Intimacy = 1;
    public const int Reunion = 2;
    public const int Rescue = 3;
    public const int CoWork = 4;
    public const int MilestoneYear = 5;
    public const int MilestoneKeySeason = 6;
    public const int RomanceLinked = 7;
    public const int TwinContract = 8;
    public const int MutualLock = 9;
}

/// <summary>心情、里程碑、重逢与风味增强（阶段一/二轻量玩法）。</summary>
public static class SiblingBondSocialHelper
{
    public static void GainSocial(Pawn pawn, ThoughtDef def, Pawn other)
    {
        if (pawn?.needs?.mood?.thoughts?.memories == null || def == null || other == null) return;
        pawn.needs.mood.thoughts.memories.TryGainMemory(def, other);
    }

    public static void OnPrivacyInteraction(Pawn a, Pawn b)
    {
        if (!SiblingBondUtility.IsAdultSiblingRomancePair(a, b)) return;
        bool priv = SiblingBondEnvironmentHelper.IsPrivateForPair(a, b);
        if (priv)
        {
            GainSocial(a, BodyFluidDefOf.BodyFluid_SiblingUnspokenBond, b);
            GainSocial(b, BodyFluidDefOf.BodyFluid_SiblingUnspokenBond, a);
            return;
        }
        if (IdeoCompat.IsFluidHedonistic(a) || IdeoCompat.IsFluidHedonistic(b)
            || AciLactationCompat.HasIncestuousIdeologyOrTrait(a)
            || AciLactationCompat.HasIncestuousIdeologyOrTrait(b))
            return;
        GainSocial(a, BodyFluidDefOf.BodyFluid_SiblingPublicAwkward, b);
        GainSocial(b, BodyFluidDefOf.BodyFluid_SiblingPublicAwkward, a);
    }

    public static void OnIntimateSocial(Pawn a, Pawn b)
    {
        if (!SiblingBondState.PassesEventGate(a, b)) return;
        GameComponent_SiblingBond.PairRecord rec = null;
        GameComponent_SiblingBond.Instance?.TryGet(a, b, out rec);
        SiblingBondState.NudgeEmotion(a, b, 3f, 5f, -2f);
        SiblingBondState.NudgeEmotion(b, a, 3f, 5f, -2f);
        int stage = GetAgeRoleStage(a, b, rec);
        GainSocial(a, BodyFluidDefOf.BodyFluid_SiblingIntimateAfterglow, b, stage);
        GainSocial(b, BodyFluidDefOf.BodyFluid_SiblingIntimateAfterglow, a, GetAgeRoleStage(b, a, rec));
        if (SiblingBondEnvironmentHelper.IsPrivateSiblingBedroom(a, b))
        {
            HediffDef warm = BodyFluidDefOf.BodyFluid_SiblingAfterglowBed;
            TryAddHediff(a, warm);
            TryAddHediff(b, warm);
        }
    }

    static void GainSocial(Pawn pawn, ThoughtDef def, Pawn other, int forcedStage)
    {
        if (pawn?.needs?.mood?.thoughts?.memories == null || def == null) return;
        if (ThoughtMaker.MakeThought(def) is not Thought_MemorySocial mem) return;
        mem.otherPawn = other;
        if (forcedStage >= 0 && forcedStage < def.stages.Count)
            mem.SetForcedStage(forcedStage);
        pawn.needs.mood.thoughts.memories.TryGainMemory(mem, other);
    }

    static int GetAgeRoleStage(Pawn self, Pawn other, GameComponent_SiblingBond.PairRecord _)
    {
        if (self?.ageTracker == null || other?.ageTracker == null) return 0;
        bool older = self.ageTracker.AgeBiologicalYearsFloat >= other.ageTracker.AgeBiologicalYearsFloat;
        bool female = self.gender == Gender.Female;
        if (female) return older ? 2 : 3;
        return older ? 0 : 1;
    }

    public static void OnPartnerFlavorIngest(Pawn consumer, Pawn producer)
    {
        if (!SiblingBondUtility.IsAdultSiblingRomancePair(consumer, producer)) return;
        GainSocial(consumer, BodyFluidDefOf.BodyFluid_SiblingFamiliarTaste, producer);
        GameComponent_MilkFlavorMemory.Get()?.FavorProducer(consumer.thingIDNumber, producer.thingIDNumber);
        LactationSocialHelper.NotifyMilkConsumed(consumer, producer);
    }

    public static void OnSharedSealDrink(Pawn a, Pawn b)
    {
        if (!SiblingBondUtility.IsAdultSiblingRomancePair(a, b)) return;
        if (!SiblingBondEnvironmentHelper.SameRoom(a, b)) return;
        GainSocial(a, BodyFluidDefOf.BodyFluid_SiblingSharedVintage, b);
        GainSocial(b, BodyFluidDefOf.BodyFluid_SiblingSharedVintage, a);
    }

    public static void NotifyMutualTokenMood(Pawn a, Pawn b)
    {
        if (!SiblingBondUtility.IsAdultSiblingRomancePair(a, b)) return;
        bool keys = SiblingBondUtility.MutualHolokeys(a, b);
        bool latex = WearsMatchingActiveLatex(a, b);
        if (!keys && !latex) return;
        GainSocial(a, BodyFluidDefOf.BodyFluid_SiblingEntrusted, b);
        GainSocial(b, BodyFluidDefOf.BodyFluid_SiblingEntrusted, a);
    }

    static bool WearsMatchingActiveLatex(Pawn a, Pawn b)
    {
        if (a?.apparel == null || b?.apparel == null) return false;
        Apparel aa = FindActiveLatex(a);
        Apparel ba = FindActiveLatex(b);
        return aa != null && ba != null && aa.def == ba.def;
    }

    static Apparel FindActiveLatex(Pawn p)
    {
        var worn = p.apparel.WornApparel;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            if (ap?.TryGetComp<Comp_LivingLatexSuit>() != null) return ap;
        }
        return null;
    }

    public static void TickPair(GameComponent_SiblingBond gc, Pawn a, Pawn b, GameComponent_SiblingBond.PairRecord rec)
    {
        MaybePrivacyInteraction(gc, a, b);
        if (SiblingBondUtility.MutualHolokeys(a, b))
        {
            if (rec.mutualKeySinceDay < 0) rec.mutualKeySinceDay = GenDate.DaysPassed;
        }
        else
            rec.mutualKeySinceDay = -1;

        TryMilestones(a, b, rec);
        TryReunion(a, b, rec);
        TryCoSleep(a, b);
        TryMatchingOutfit(a, b);
        TryEmotionShare(a, b, rec);
        TryBackToBack(a, b);
        TryCoWorkArchive(a, b);
        TryCalmMentalBreak(a, b);
        NotifyMutualTokenMood(a, b);
        SiblingBondSeparationHelper.TickDaily(a, b, rec);
        SiblingBondTraitEchoHelper.TickPair(a, b);
        TryIdeologyBedroomEase(a, b);
        TryFacilityAnnoyance(a, b);
        TryPrivacyStripStress(a);
        TryPrivacyStripStress(b);
        SiblingBondAdultExtrasHelper.TickPair(a, b, rec);
    }

    static void TryPrivacyStripStress(Pawn pawn)
    {
        if (!Rand.Chance(0.07f)) return;
        if (!SiblingBondUtility.TryGetAdultSiblingPartner(pawn, out Pawn partner)) return;
        if (SiblingBondState.GetStage(pawn, partner) < SiblingBondStage.Bonded) return;
        if (SiblingBondPrivacyHelper.CanVoluntarilyChangeClothes(pawn)) return;
        if (pawn.apparel == null || pawn.apparel.WornApparel.Count == 0) return;
        GainSocial(pawn, BodyFluidDefOf.BodyFluid_SiblingPublicAwkward, partner);
    }

    static void TryCoWorkArchive(Pawn a, Pawn b)
    {
        if (!SiblingBondState.PassesEventGate(a, b, SiblingBondStage.Basic)) return;
        if (!SiblingBondEnvironmentHelper.SameRoom(a, b)) return;
        if (a.CurJob == null || b.CurJob == null) return;
        if (a.CurJob.def != b.CurJob.def) return;
        GameComponent_SiblingBond.Instance?.RecordArchive(ArchiveCodes.CoWork, a, b, routineMerge: true);
    }

    static void TryCalmMentalBreak(Pawn a, Pawn b)
    {
        TryCalmOne(a, b);
        TryCalmOne(b, a);
    }

    static void TryCalmOne(Pawn target, Pawn helper)
    {
        if (!target.InMentalState || target.InAggroMentalState) return;
        if (!SiblingBondEnvironmentHelper.SameRoom(target, helper)) return;
        float bonus = MentalBreakInterventionBonus(helper, target);
        if (bonus <= 0f) return;
        helper.needs?.mood?.thoughts?.memories?.TryGainMemory(BodyFluidDefOf.BodyFluid_SiblingEmotionBuffer);
        if (Rand.Chance(bonus * 0.22f) && target.MentalState != null)
            target.MentalState.RecoverFromState();
    }

    static void TryIdeologyBedroomEase(Pawn a, Pawn b)
    {
        float bonus = BodyFluid.ACI.Systems.Ideology.SiblingBondIdeologyHelper.TwinBedroomComfortBonus(a, b);
        if (bonus <= 0f) return;
        TryAddHediff(a, BodyFluidDefOf.BodyFluid_SiblingIdeoBedroom);
        TryAddHediff(b, BodyFluidDefOf.BodyFluid_SiblingIdeoBedroom);
    }

    static void TryFacilityAnnoyance(Pawn a, Pawn b)
    {
        if (!SiblingBondState.IsContractActive(a, b)) return;
        if (SiblingBondEnvironmentHelper.IsPrivateSiblingBedroom(a, b)) return;
        if (!SiblingBondEnvironmentHelper.ShareBed(a, b)) return;
        if (!HasThirdColonistInRoom(a, b)) return;
        GainSocial(a, BodyFluidDefOf.BodyFluid_SiblingSharedFacilityIrritant, b);
        GainSocial(b, BodyFluidDefOf.BodyFluid_SiblingSharedFacilityIrritant, a);
    }

    static bool HasThirdColonistInRoom(Pawn a, Pawn b)
    {
        Room r = a.GetRoom();
        if (r == null || r != b.GetRoom()) return false;
        foreach (Pawn p in a.Map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer))
        {
            if (p == null || p == a || p == b) continue;
            if (p.GetRoom() == r) return true;
        }
        return false;
    }

    static void TryMilestones(Pawn a, Pawn b, GameComponent_SiblingBond.PairRecord rec)
    {
        int days = GenDate.DaysPassed - rec.romanceStartDay;
        if (days >= SiblingBondUtility.BondedMinDaysTogether && !rec.milestoneYearNotified)
        {
            rec.milestoneYearNotified = true;
            GcNotify(a, b, "BodyFluid.SiblingBond.MilestoneYear", BodyFluidDefOf.BodyFluid_SiblingMilestoneYear, ArchiveCodes.MilestoneYear);
        }
        if (rec.mutualKeySinceDay >= 0
            && GenDate.DaysPassed - rec.mutualKeySinceDay >= SiblingBondUtility.KeyMilestoneDays
            && !rec.milestoneKeyNotified)
        {
            rec.milestoneKeyNotified = true;
            GcNotify(a, b, "BodyFluid.SiblingBond.MilestoneKeySeason", BodyFluidDefOf.BodyFluid_SiblingMilestoneKey, ArchiveCodes.MilestoneKeySeason);
        }
    }

    static void GcNotify(Pawn a, Pawn b, string msgKey, ThoughtDef thought, int archiveCode)
    {
        Messages.Message(msgKey.Translate(a.LabelShort, b.LabelShort), MessageTypeDefOf.PositiveEvent);
        GainSocial(a, thought, b);
        GainSocial(b, thought, a);
        GameComponent_SiblingBond.Instance?.RecordArchive(archiveCode, a, b);
    }

    static void TryReunion(Pawn a, Pawn b, GameComponent_SiblingBond.PairRecord rec)
    {
        int day = GenDate.DaysPassed;
        InitPresenceDay(rec);
        if (a.Map == b.Map)
        {
            if (LastAway(rec, a, day) >= SiblingBondUtility.ReunionAwayDays
                || LastAway(rec, b, day) >= SiblingBondUtility.ReunionAwayDays)
            {
                GainSocial(a, BodyFluidDefOf.BodyFluid_SiblingReunion, b);
                GainSocial(b, BodyFluidDefOf.BodyFluid_SiblingReunion, a);
                GameComponent_SiblingBond.Instance?.RecordArchive(ArchiveCodes.Reunion, a, b);
            }
            SetPresenceDay(rec, a, day);
            SetPresenceDay(rec, b, day);
        }
    }

    static void InitPresenceDay(GameComponent_SiblingBond.PairRecord rec)
    {
        int day = GenDate.DaysPassed;
        if (rec.presenceLoDay < 0) rec.presenceLoDay = day;
        if (rec.presenceHiDay < 0) rec.presenceHiDay = day;
    }

    static bool IsLoPawn(GameComponent_SiblingBond.PairRecord rec, Pawn p)
        => p.thingIDNumber == (int)(rec.pairKey >> 32);

    static int PresenceDay(GameComponent_SiblingBond.PairRecord rec, Pawn p)
        => IsLoPawn(rec, p) ? rec.presenceLoDay : rec.presenceHiDay;

    static void SetPresenceDay(GameComponent_SiblingBond.PairRecord rec, Pawn p, int day)
    {
        if (IsLoPawn(rec, p)) rec.presenceLoDay = day;
        else rec.presenceHiDay = day;
    }

    static int LastAway(GameComponent_SiblingBond.PairRecord rec, Pawn p, int day)
        => day - PresenceDay(rec, p);

    static void TryCoSleep(Pawn a, Pawn b)
    {
        if (!SiblingBondEnvironmentHelper.ShareBed(a, b)) return;
        if (!a.Awake() && !b.Awake())
        {
            HediffDef h = BodyFluidDefOf.BodyFluid_SiblingCoSleepEase;
            TryAddHediff(a, h);
            TryAddHediff(b, h);
        }
        else
            SiblingBondAdultExtrasHelper.TryNightTalk(a, b);
    }

    static void TryMatchingOutfit(Pawn a, Pawn b)
    {
        if (!HasPairedLatexLook(a, b)) return;
        GainSocial(a, BodyFluidDefOf.BodyFluid_SiblingPairedLatex, b);
        GainSocial(b, BodyFluidDefOf.BodyFluid_SiblingPairedLatex, a);
    }

    public static bool HasPairedLatexLook(Pawn a, Pawn b)
    {
        Apparel aa = FindActiveLatex(a);
        Apparel bb = FindActiveLatex(b);
        if (aa == null || bb == null) return false;
        return LatexAppearanceBucket(aa) == LatexAppearanceBucket(bb);
    }

    static void TryEmotionShare(Pawn a, Pawn b, GameComponent_SiblingBond.PairRecord rec)
    {
        if (!CatheterLinkUtility.TryGetActiveLink(a, out Pawn link) || link != b) return;
        if (!SiblingBondEnvironmentHelper.SameRoom(a, b)) return;
        float ma = a.needs?.mood?.CurLevelPercentage ?? 0.5f;
        float mb = b.needs?.mood?.CurLevelPercentage ?? 0.5f;
        if (Mathf.Abs(ma - mb) < 0.25f) return;
        Pawn low = ma < mb ? a : b;
        Pawn high = ma < mb ? b : a;
        GainSocial(low, BodyFluidDefOf.BodyFluid_SiblingEmotionShare, high);
        if (SiblingBondState.DeepEmpathyEnabled(a, b) || SiblingBondState.GetStage(a, b) >= SiblingBondStage.Bonded)
            low.needs?.mood?.thoughts?.memories?.TryGainMemory(BodyFluidDefOf.BodyFluid_SiblingEmotionBuffer);
    }

    static void TryBackToBack(Pawn a, Pawn b)
    {
        if (!a.Drafted || !b.Drafted || a.Map != b.Map) return;
        if ((a.Position - b.Position).LengthHorizontalSquared > 36) return;
        TryAddHediff(a, BodyFluidDefOf.BodyFluid_SiblingBattleBuddy);
        TryAddHediff(b, BodyFluidDefOf.BodyFluid_SiblingBattleBuddy);
        if (a.Downed ^ b.Downed)
        {
            Pawn up = a.Downed ? b : a;
            TryAddHediff(up, BodyFluidDefOf.BodyFluid_SiblingRushRescue);
        }
    }

    public static void NotifyPartnerRescued(Pawn rescuer, Pawn patient)
    {
        if (!SiblingBondUtility.IsAdultSiblingRomancePair(rescuer, patient)) return;
        GainSocial(rescuer, BodyFluidDefOf.BodyFluid_SiblingCrisisCare, patient);
        GainSocial(patient, BodyFluidDefOf.BodyFluid_SiblingCrisisCare, rescuer);
        var gc = GameComponent_SiblingBond.Instance;
        if (gc == null) return;
        if (!gc.TryGet(rescuer, patient, out GameComponent_SiblingBond.PairRecord rec))
            rec = gc.GetOrCreate(rescuer, patient);
        rec.rescueCount++;
        gc.RecordArchive(ArchiveCodes.Rescue, rescuer, patient);
    }

    public static float MentalBreakInterventionBonus(Pawn helper, Pawn target)
    {
        if (!SiblingBondUtility.IsAdultSiblingRomancePair(helper, target)) return 0f;
        if (target.InAggroMentalState) return 0f;
        return 0.25f;
    }

    static void MaybePrivacyInteraction(GameComponent_SiblingBond gc, Pawn a, Pawn b)
    {
        if (gc == null) return;
        if (!SiblingBondEnvironmentHelper.SameRoom(a, b) && !SiblingBondEnvironmentHelper.ShareBed(a, b))
            return;
        long k = SiblingBondUtility.GetPairKey(a, b);
        int now = Find.TickManager.TicksGame;
        if (gc.TryPrivacyCooldown(k, now, out int until) && until > now) return;
        gc.SetPrivacyCooldown(k, now + 3500);
        OnPrivacyInteraction(a, b);
    }

    static int LatexAppearanceBucket(Apparel ap)
    {
        var c = ap?.GetComp<Comp_LivingLatexSuit>();
        if (c == null) return -1;
        float r = c.HpRatio;
        int tier = r >= 0.85f ? 3 : r >= 0.6f ? 2 : r >= 0.35f ? 1 : 0;
        return (tier << 4) + (int)c.lineage;
    }

    static void TryAddHediff(Pawn pawn, HediffDef def)
    {
        if (pawn?.health?.hediffSet == null || def == null) return;
        if (pawn.health.hediffSet.HasHediff(def)) return;
        pawn.health.AddHediff(def);
    }
}