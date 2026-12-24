using MilkCum.Compat;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Fluids;
using MilkCum.Milk.Helpers;
using MilkCum.Milk.World;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.SiblingBond;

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
    static readonly System.Collections.Generic.HashSet<long> MilestoneYearNotified = new();
    static readonly System.Collections.Generic.HashSet<long> MilestoneKeyNotified = new();
    static readonly System.Collections.Generic.Dictionary<int, int> LastMapPresenceDay = new();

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
            GainSocial(a, MilkCumDefOf.MilkCum_SiblingUnspokenBond, b);
            GainSocial(b, MilkCumDefOf.MilkCum_SiblingUnspokenBond, a);
            return;
        }
        if (IdeoCompat.IsFluidHedonistic(a) || IdeoCompat.IsFluidHedonistic(b)
            || AciLactationCompat.HasIncestuousIdeologyOrTrait(a)
            || AciLactationCompat.HasIncestuousIdeologyOrTrait(b))
            return;
        GainSocial(a, MilkCumDefOf.MilkCum_SiblingPublicAwkward, b);
        GainSocial(b, MilkCumDefOf.MilkCum_SiblingPublicAwkward, a);
    }

    public static void OnIntimateSocial(Pawn a, Pawn b)
    {
        if (!SiblingBondState.PassesEventGate(a, b)) return;
        GameComponent_SiblingBond.PairRecord rec = GameComponent_SiblingBond.Ensure()?.GetOrCreate(a, b);
        SiblingBondState.NudgeEmotion(a, b, 3f, 5f, -2f);
        SiblingBondState.NudgeEmotion(b, a, 3f, 5f, -2f);
        int stage = GetAgeRoleStage(a, b, rec);
        GainSocial(a, MilkCumDefOf.MilkCum_SiblingIntimateAfterglow, b, stage);
        GainSocial(b, MilkCumDefOf.MilkCum_SiblingIntimateAfterglow, a, GetAgeRoleStage(b, a, rec));
        if (SiblingBondEnvironmentHelper.IsPrivateSiblingBedroom(a, b))
        {
            HediffDef warm = MilkCumDefOf.MilkCum_SiblingAfterglowBed;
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
        pawn.needs.mood.thoughts.memories.TryGainMemory(mem);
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
        GainSocial(consumer, MilkCumDefOf.MilkCum_SiblingFamiliarTaste, producer);
        GameComponent_MilkFlavorMemory.Get()?.FavorProducer(consumer.thingIDNumber, producer.thingIDNumber);
        LactationSocialHelper.NotifyMilkConsumed(consumer, producer);
    }

    public static void OnSharedSealDrink(Pawn a, Pawn b)
    {
        if (!SiblingBondUtility.IsAdultSiblingRomancePair(a, b)) return;
        if (!SiblingBondEnvironmentHelper.SameRoom(a, b)) return;
        GainSocial(a, MilkCumDefOf.MilkCum_SiblingSharedVintage, b);
        GainSocial(b, MilkCumDefOf.MilkCum_SiblingSharedVintage, a);
    }

    public static void NotifyMutualTokenMood(Pawn a, Pawn b)
    {
        if (!SiblingBondUtility.IsAdultSiblingRomancePair(a, b)) return;
        bool keys = SiblingBondUtility.MutualHolokeys(a, b);
        bool latex = WearsMatchingActiveLatex(a, b);
        if (!keys && !latex) return;
        GainSocial(a, MilkCumDefOf.MilkCum_SiblingEntrusted, b);
        GainSocial(b, MilkCumDefOf.MilkCum_SiblingEntrusted, a);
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

    public static void TickLowFrequency(int tick)
    {
        foreach (Pawn p in PawnsFinder.AllMaps_Spawned)
        {
            if (!SiblingBondUtility.TryGetAdultSiblingPartner(p, out Pawn partner)) continue;
            if (partner.Map != p.Map) continue;
            if (tick % 773 == (p.thingIDNumber & 511)) TickPair(p, partner);
        }
    }

    static readonly System.Collections.Generic.Dictionary<long, int> PrivacyCooldown = new();

    static void TickPair(Pawn a, Pawn b)
    {
        MaybePrivacyInteraction(a, b);
        GameComponent_SiblingBond gc = GameComponent_SiblingBond.Instance;
        if (gc == null) return;
        GameComponent_SiblingBond.PairRecord rec = gc.GetOrCreate(a, b);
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
        if (a.InMentalState && SiblingBondEnvironmentHelper.SameRoom(a, b))
        {
            float bonus = MentalBreakInterventionBonus(b, a);
            if (bonus > 0f)
                b.needs?.mood?.thoughts?.memories?.TryGainMemory(MilkCumDefOf.MilkCum_SiblingEmotionBuffer);
        }
        if (b.InMentalState && SiblingBondEnvironmentHelper.SameRoom(a, b))
        {
            float bonus = MentalBreakInterventionBonus(a, b);
            if (bonus > 0f)
                a.needs?.mood?.thoughts?.memories?.TryGainMemory(MilkCumDefOf.MilkCum_SiblingEmotionBuffer);
        }
    }

    static void TryMilestones(Pawn a, Pawn b, GameComponent_SiblingBond.PairRecord rec)
    {
        long key = SiblingBondUtility.GetPairKey(a, b);
        int days = GenDate.DaysPassed - rec.romanceStartDay;
        if (days >= SiblingBondUtility.BondedMinDaysTogether && !MilestoneYearNotified.Contains(key))
        {
            MilestoneYearNotified.Add(key);
            gcNotify(a, b, "MilkCum.SiblingBond.MilestoneYear", MilkCumDefOf.MilkCum_SiblingMilestoneYear, ArchiveCodes.MilestoneYear);
        }
        if (rec.mutualKeySinceDay >= 0
            && GenDate.DaysPassed - rec.mutualKeySinceDay >= SiblingBondUtility.KeyMilestoneDays
            && !MilestoneKeyNotified.Contains(key))
        {
            MilestoneKeyNotified.Add(key);
            gcNotify(a, b, "MilkCum.SiblingBond.MilestoneKeySeason", MilkCumDefOf.MilkCum_SiblingMilestoneKey, ArchiveCodes.MilestoneKeySeason);
        }
    }

    static void gcNotify(Pawn a, Pawn b, string msgKey, ThoughtDef thought, int archiveCode)
    {
        Messages.Message(msgKey.Translate(a.LabelShort, b.LabelShort), MessageTypeDefOf.PositiveEvent);
        GainSocial(a, thought, b);
        GainSocial(b, thought, a);
        GameComponent_SiblingBond.Instance?.RecordArchive(archiveCode, a, b);
    }

    static void TryReunion(Pawn a, Pawn b, GameComponent_SiblingBond.PairRecord rec)
    {
        int day = GenDate.DaysPassed;
        TrackPresence(a, day);
        TrackPresence(b, day);
        bool aAway = WasAway(a, day);
        bool bAway = WasAway(b, day);
        if (!aAway && !bAway && a.Map == b.Map)
        {
            if (LastAway(a) >= SiblingBondUtility.ReunionAwayDays || LastAway(b) >= SiblingBondUtility.ReunionAwayDays)
            {
                GainSocial(a, MilkCumDefOf.MilkCum_SiblingReunion, b);
                GainSocial(b, MilkCumDefOf.MilkCum_SiblingReunion, a);
                GameComponent_SiblingBond.Instance?.RecordArchive(ArchiveCodes.Reunion, a, b);
            }
            LastMapPresenceDay[a.thingIDNumber] = day;
            LastMapPresenceDay[b.thingIDNumber] = day;
        }
    }

    static void TrackPresence(Pawn p, int day)
    {
        if (!LastMapPresenceDay.ContainsKey(p.thingIDNumber))
            LastMapPresenceDay[p.thingIDNumber] = day;
    }

    static bool WasAway(Pawn p, int day)
        => day - PresenceDay(p, day) >= SiblingBondUtility.ReunionAwayDays;

    static int LastAway(Pawn p)
        => GenDate.DaysPassed - PresenceDay(p, GenDate.DaysPassed);

    static int PresenceDay(Pawn p, int fallback)
        => LastMapPresenceDay.TryGetValue(p.thingIDNumber, out int v) ? v : fallback;

    static void TryCoSleep(Pawn a, Pawn b)
    {
        if (!SiblingBondEnvironmentHelper.ShareBed(a, b)) return;
        if (!a.Awake() && !b.Awake())
        {
            HediffDef h = MilkCumDefOf.MilkCum_SiblingCoSleepEase;
            TryAddHediff(a, h);
            TryAddHediff(b, h);
        }
    }

    static void TryMatchingOutfit(Pawn a, Pawn b)
    {
        if (!HasPairedLatexLook(a, b)) return;
        GainSocial(a, MilkCumDefOf.MilkCum_SiblingPairedLatex, b);
        GainSocial(b, MilkCumDefOf.MilkCum_SiblingPairedLatex, a);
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
        GainSocial(low, MilkCumDefOf.MilkCum_SiblingEmotionShare, high);
        if (SiblingBondState.DeepEmpathyEnabled(a, b) || SiblingBondState.GetStage(a, b) >= SiblingBondStage.Bonded)
            low.needs?.mood?.thoughts?.memories?.TryGainMemory(MilkCumDefOf.MilkCum_SiblingEmotionBuffer);
    }

    static void TryBackToBack(Pawn a, Pawn b)
    {
        if (!a.Drafted || !b.Drafted || a.Map != b.Map) return;
        if ((a.Position - b.Position).LengthHorizontalSquared > 36) return;
        TryAddHediff(a, MilkCumDefOf.MilkCum_SiblingBattleBuddy);
        TryAddHediff(b, MilkCumDefOf.MilkCum_SiblingBattleBuddy);
        if (a.Downed ^ b.Downed)
        {
            Pawn up = a.Downed ? b : a;
            TryAddHediff(up, MilkCumDefOf.MilkCum_SiblingRushRescue);
        }
    }

    public static void NotifyPartnerRescued(Pawn rescuer, Pawn patient)
    {
        if (!SiblingBondUtility.IsAdultSiblingRomancePair(rescuer, patient)) return;
        GainSocial(rescuer, MilkCumDefOf.MilkCum_SiblingCrisisCare, patient);
        GainSocial(patient, MilkCumDefOf.MilkCum_SiblingCrisisCare, rescuer);
        var gc = GameComponent_SiblingBond.Instance;
        if (gc == null) return;
        GameComponent_SiblingBond.PairRecord rec = gc.GetOrCreate(rescuer, patient);
        rec.rescueCount++;
        gc.RecordArchive(ArchiveCodes.Rescue, rescuer, patient);
    }

    public static float MentalBreakInterventionBonus(Pawn helper, Pawn target)
    {
        if (!SiblingBondUtility.IsAdultSiblingRomancePair(helper, target)) return 0f;
        if (target.InAggroMentalState) return 0f;
        return 0.25f;
    }

    static void MaybePrivacyInteraction(Pawn a, Pawn b)
    {
        if (!SiblingBondEnvironmentHelper.SameRoom(a, b) && !SiblingBondEnvironmentHelper.ShareBed(a, b))
            return;
        long k = SiblingBondUtility.GetPairKey(a, b);
        int now = Find.TickManager.TicksGame;
        if (PrivacyCooldown.TryGetValue(k, out int until) && until > now) return;
        PrivacyCooldown[k] = now + 3500;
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