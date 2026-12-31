using System.Collections.Generic;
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

/// <summary>成年同胞伴侣：羁绊强度、档案馆、低频事件与缓存配对。</summary>
public class GameComponent_SiblingBond : GameComponent
{
    public class PairRecord : IExposable
    {
        public long pairKey;
        public int romanceStartDay = -1;
        public int mutualKeySinceDay = -1;
        public int bondStrength;
        public bool twinContract;
        public bool twinMutualLock;
        public bool deepEmpathy;
        public int lastTogetherRoomTick = -1;
        public int mergedRoutineCount;
        public int rescueCount;
        public bool milestoneYearNotified;
        public bool milestoneKeyNotified;
        public int presenceLoDay = -1;
        public int presenceHiDay = -1;
        public int lastSeparationCheckDay = -1;
        public int separationStreakDays;
        public SiblingBondStatus pairStatus = SiblingBondStatus.Normal;
        public BondEmotionVector loToHi;
        public BondEmotionVector hiToLo;

        public void ExposeData()
        {
            Scribe_Values.Look(ref pairKey, "pairKey", 0L);
            Scribe_Values.Look(ref romanceStartDay, "romanceStartDay", -1);
            Scribe_Values.Look(ref mutualKeySinceDay, "mutualKeySinceDay", -1);
            Scribe_Values.Look(ref bondStrength, "bondStrength", 0);
            Scribe_Values.Look(ref twinContract, "twinContract", false);
            Scribe_Values.Look(ref twinMutualLock, "twinMutualLock", false);
            Scribe_Values.Look(ref deepEmpathy, "deepEmpathy", false);
            Scribe_Values.Look(ref lastTogetherRoomTick, "lastTogetherRoomTick", -1);
            Scribe_Values.Look(ref mergedRoutineCount, "mergedRoutineCount", 0);
            Scribe_Values.Look(ref rescueCount, "rescueCount", 0);
            Scribe_Values.Look(ref milestoneYearNotified, "milestoneYearNotified", false);
            Scribe_Values.Look(ref milestoneKeyNotified, "milestoneKeyNotified", false);
            Scribe_Values.Look(ref presenceLoDay, "presenceLoDay", -1);
            Scribe_Values.Look(ref presenceHiDay, "presenceHiDay", -1);
            Scribe_Values.Look(ref lastSeparationCheckDay, "lastSeparationCheckDay", -1);
            Scribe_Values.Look(ref separationStreakDays, "separationStreakDays", 0);
            Scribe_Values.Look(ref pairStatus, "pairStatus", SiblingBondStatus.Normal);
            Scribe_Deep.Look(ref loToHi, "loToHi");
            Scribe_Deep.Look(ref hiToLo, "hiToLo");
            loToHi ??= GameComponent_SiblingBond.DefaultEmotion();
            hiToLo ??= GameComponent_SiblingBond.DefaultEmotion();
        }
    }

    public class PendingBondEvent : IExposable
    {
        public int fireTick;
        public int typeCode;
        public int aId;
        public int bId;

        public void ExposeData()
        {
            Scribe_Values.Look(ref fireTick, "fireTick", 0);
            Scribe_Values.Look(ref typeCode, "typeCode", 0);
            Scribe_Values.Look(ref aId, "aId", 0);
            Scribe_Values.Look(ref bId, "bId", 0);
        }
    }

    public class ArchiveEvent : IExposable
    {
        public int absDay;
        public int typeCode;
        public int aId;
        public int bId;
        public int mergeCount = 1;

        public void ExposeData()
        {
            Scribe_Values.Look(ref absDay, "absDay", 0);
            Scribe_Values.Look(ref typeCode, "typeCode", 0);
            Scribe_Values.Look(ref aId, "aId", 0);
            Scribe_Values.Look(ref bId, "bId", 0);
            Scribe_Values.Look(ref mergeCount, "mergeCount", 1);
        }
    }

    const int ArchiveCap = 80;
    List<PairRecord> pairs = new();
    List<ArchiveEvent> archive = new();
    List<PendingBondEvent> pending = new();
    Dictionary<long, PairRecord> pairIndex = new();
    readonly HashSet<long> eventDedup = new();
    int lastDedupDay = -1;
    readonly Dictionary<long, int> privacyCooldownUntil = new();
    readonly Dictionary<int, int> jobRetryCooldownUntil = new();
    readonly Dictionary<int, Pawn> _spawnedScratch = new();

    public GameComponent_SiblingBond(Game game) { }

    public static GameComponent_SiblingBond Instance
        => Current.Game?.GetComponent<GameComponent_SiblingBond>();

    public static GameComponent_SiblingBond Ensure()
    {
        if (Current.Game == null) return null;
        GameComponent_SiblingBond c = Current.Game.GetComponent<GameComponent_SiblingBond>();
        if (c != null) return c;
        c = new GameComponent_SiblingBond(Current.Game);
        Current.Game.components.Add(c);
        return c;
    }

    public bool TryGet(Pawn a, Pawn b, out PairRecord rec)
    {
        rec = null;
        if (a == null || b == null) return false;
        return pairIndex.TryGetValue(SiblingBondUtility.GetPairKey(a, b), out rec);
    }

    public PairRecord GetOrCreate(Pawn a, Pawn b)
    {
        long key = SiblingBondUtility.GetPairKey(a, b);
        if (!pairIndex.TryGetValue(key, out PairRecord rec))
        {
            rec = new PairRecord
            {
                pairKey = key,
                loToHi = DefaultEmotion(),
                hiToLo = DefaultEmotion(),
            };
            if (rec.romanceStartDay < 0)
                rec.romanceStartDay = GenDate.DaysPassed;
            pairs.Add(rec);
            pairIndex[key] = rec;
        }
        return rec;
    }

    static BondEmotionVector DefaultEmotion() => new() { trust = 42f, attachment = 42f, resentment = 0f };

    public SiblingBondStatus GetStatus(Pawn a, Pawn b)
    {
        if (!SiblingBondUtility.IsAdultSiblingRomancePair(a, b)) return SiblingBondStatus.Suspended;
        if (!TryGet(a, b, out PairRecord rec)) return SiblingBondStatus.Normal;
        return rec.pairStatus;
    }

    public BondEmotionVector GetEmotion(Pawn from, Pawn to)
    {
        if (from == null || to == null) return DefaultEmotion();
        if (!TryGet(from, to, out PairRecord rec)) return DefaultEmotion();
        if (!TryOrient(rec.pairKey, from.thingIDNumber, to.thingIDNumber, out bool loToHiDir))
            return DefaultEmotion();
        return loToHiDir ? rec.loToHi : rec.hiToLo;
    }

    public void NudgeEmotion(Pawn from, Pawn to, float trust, float attachment, float resentment)
    {
        if (from == null || to == null) return;
        PairRecord rec = GetOrCreate(from, to);
        if (!TryOrient(rec.pairKey, from.thingIDNumber, to.thingIDNumber, out bool loToHiDir))
            return;
        if (loToHiDir)
            rec.loToHi.Nudge(trust, attachment, resentment);
        else
            rec.hiToLo.Nudge(trust, attachment, resentment);
    }

    static bool TryOrient(long pairKey, int fromId, int toId, out bool loToHiDirection)
    {
        int lo = (int)(pairKey >> 32);
        int hi = (int)(pairKey & 0xFFFFFFFF);
        if (fromId == lo && toId == hi)
        {
            loToHiDirection = true;
            return true;
        }
        if (fromId == hi && toId == lo)
        {
            loToHiDirection = false;
            return true;
        }
        loToHiDirection = false;
        return false;
    }

    public SiblingBondStage GetStage(Pawn a, Pawn b)
    {
        if (!SiblingBondUtility.IsAdultSiblingRomancePair(a, b)) return SiblingBondStage.None;
        if (!TryGet(a, b, out PairRecord rec)) return SiblingBondStage.Basic;
        if (rec.twinContract || rec.twinMutualLock) return SiblingBondStage.Contracted;
        if (MeetsBondedThreshold(a, b, rec)) return SiblingBondStage.Bonded;
        return SiblingBondStage.Basic;
    }

    bool MeetsBondedThreshold(Pawn a, Pawn b, PairRecord rec)
    {
        if (rec.loToHi == null) rec.loToHi = DefaultEmotion();
        if (rec.hiToLo == null) rec.hiToLo = DefaultEmotion();
        if (rec.pairStatus == SiblingBondStatus.Crisis)
        {
            float r = Mathf.Max(rec.loToHi.resentment, rec.hiToLo.resentment);
            if (r > 55f) return false;
        }
        int days = GenDate.DaysPassed - rec.romanceStartDay;
        if (days >= SiblingBondUtility.BondedMinDaysTogether) return true;
        if (SiblingBondUtility.MutualHolokeys(a, b)
            && a.relations.OpinionOf(b) >= SiblingBondUtility.GoodwillBondedThreshold
            && b.relations.OpinionOf(a) >= SiblingBondUtility.GoodwillBondedThreshold)
            return true;
        return false;
    }

    public void EnqueueEvent(int typeCode, Pawn a, Pawn b, int delayTicks)
    {
        if (a == null || b == null) return;
        int day = GenDate.DaysPassed;
        if (day != lastDedupDay)
        {
            eventDedup.Clear();
            lastDedupDay = day;
        }
        long dedupe = ((long)typeCode << 48) ^ SiblingBondUtility.GetPairKey(a, b) ^ (uint)day;
        if (!eventDedup.Add(dedupe)) return;
        if (delayTicks <= 0)
        {
            RecordArchive(typeCode, a, b);
            return;
        }
        pending.Add(new PendingBondEvent
        {
            fireTick = Find.TickManager.TicksGame + delayTicks,
            typeCode = typeCode,
            aId = a.thingIDNumber,
            bId = b.thingIDNumber,
        });
    }

    void ProcessPendingEvents()
    {
        if (pending.Count == 0) return;
        int now = Find.TickManager.TicksGame;
        for (int i = pending.Count - 1; i >= 0; i--)
        {
            PendingBondEvent ev = pending[i];
            if (ev.fireTick > now) continue;
            Pawn a = FindPawnById(ev.aId);
            Pawn b = FindPawnById(ev.bId);
            if (a != null && b != null)
                RecordArchive(ev.typeCode, a, b);
            pending.RemoveAt(i);
        }
    }

    void TickEmotionsAndCrisis()
    {
        for (int i = 0; i < pairs.Count; i++)
        {
            PairRecord rec = pairs[i];
            if (rec.loToHi == null) rec.loToHi = DefaultEmotion();
            if (rec.hiToLo == null) rec.hiToLo = DefaultEmotion();
            rec.loToHi.DecaySlowly();
            rec.hiToLo.DecaySlowly();
            float resentment = Mathf.Max(rec.loToHi.resentment, rec.hiToLo.resentment);
            float trust = Mathf.Min(rec.loToHi.trust, rec.hiToLo.trust);
            if (resentment >= 72f && trust < 35f)
                rec.pairStatus = SiblingBondStatus.Crisis;
            else if (rec.pairStatus == SiblingBondStatus.Crisis && resentment < 45f)
                rec.pairStatus = SiblingBondStatus.Normal;
        }
    }

    public IEnumerable<string> ArchiveLinesFor(Pawn a, Pawn b, int max = 8)
    {
        if (a == null || b == null) yield break;
        int idA = a.thingIDNumber;
        int idB = b.thingIDNumber;
        int shown = 0;
        for (int i = archive.Count - 1; i >= 0 && shown < max; i--)
        {
            ArchiveEvent ev = archive[i];
            if (!MatchPair(ev, idA, idB)) continue;
            string label = ArchiveLabel(ev);
            if (ev.mergeCount > 1)
                label += " " + "BodyFluid.SiblingBond.ArchiveMerge".Translate(ev.mergeCount);
            yield return label;
            shown++;
        }
    }

    static bool MatchPair(ArchiveEvent ev, int idA, int idB)
        => (ev.aId == idA && ev.bId == idB) || (ev.aId == idB && ev.bId == idA);

    static Pawn FindPawnById(int id)
    {
        if (id <= 0) return null;
        foreach (Pawn p in PawnsFinder.AllMapsWorldAndTemporary_AliveOrDead)
        {
            if (p.thingIDNumber == id) return p;
        }
        return null;
    }

    static string ArchiveLabel(ArchiveEvent ev)
    {
        string key = ev.typeCode switch
        {
            ArchiveCodes.Intimacy => "BodyFluid.SiblingBond.Archive.Intimacy",
            ArchiveCodes.Reunion => "BodyFluid.SiblingBond.Archive.Reunion",
            ArchiveCodes.Rescue => "BodyFluid.SiblingBond.Archive.Rescue",
            ArchiveCodes.CoWork => "BodyFluid.SiblingBond.Archive.CoWork",
            ArchiveCodes.MilestoneYear => "BodyFluid.SiblingBond.Archive.Year",
            ArchiveCodes.MilestoneKeySeason => "BodyFluid.SiblingBond.Archive.KeySeason",
            ArchiveCodes.RomanceLinked => "BodyFluid.SiblingBond.Archive.Romance",
            ArchiveCodes.TwinContract => "BodyFluid.SiblingBond.Archive.Contract",
            ArchiveCodes.MutualLock => "BodyFluid.SiblingBond.Archive.MutualLock",
            _ => "BodyFluid.SiblingBond.Archive.Generic",
        };
        return key.Translate(ev.absDay);
    }

    public void RecordArchive(int typeCode, Pawn a, Pawn b, bool routineMerge = false)
    {
        if (a == null || b == null) return;
        int day = GenDate.DaysPassed;
        if (routineMerge)
        {
            for (int i = archive.Count - 1; i >= 0; i--)
            {
                ArchiveEvent ev = archive[i];
                if (ev.typeCode == typeCode && ev.absDay == day
                    && ((ev.aId == a.thingIDNumber && ev.bId == b.thingIDNumber)
                        || (ev.aId == b.thingIDNumber && ev.bId == a.thingIDNumber)))
                {
                    ev.mergeCount++;
                    return;
                }
            }
        }
        archive.Add(new ArchiveEvent
        {
            absDay = day,
            typeCode = typeCode,
            aId = a.thingIDNumber,
            bId = b.thingIDNumber,
        });
        while (archive.Count > ArchiveCap)
            archive.RemoveAt(0);
    }

    public bool TryPrivacyCooldown(long pairKey, int nowTick, out int untilTick)
        => privacyCooldownUntil.TryGetValue(pairKey, out untilTick);

    public void SetPrivacyCooldown(long pairKey, int untilTick)
        => privacyCooldownUntil[pairKey] = untilTick;

    public bool TryConsumeJobRetrySlot(int pawnId, int cooldownTicks)
    {
        int now = Find.TickManager.TicksGame;
        if (jobRetryCooldownUntil.TryGetValue(pawnId, out int until) && until > now)
            return false;
        jobRetryCooldownUntil[pawnId] = now + cooldownTicks;
        return true;
    }

    public bool TryResolveSpawnedPair(PairRecord rec, Dictionary<int, Pawn> spawnedById, out Pawn lo, out Pawn hi)
    {
        lo = hi = null;
        if (rec == null || rec.pairKey == 0 || spawnedById == null) return false;
        int loId = (int)(rec.pairKey >> 32);
        int hiId = (int)(rec.pairKey & 0xFFFFFFFF);
        if (!spawnedById.TryGetValue(loId, out lo) || !spawnedById.TryGetValue(hiId, out hi)) return false;
        if (lo.Dead || hi.Dead) return false;
        return true;
    }

    void BackfillAdultSiblingPairs()
    {
        if (!SiblingBondUtility.FeatureEnabled) return;
        foreach (Pawn pawn in _spawnedScratch.Values)
        {
            if (!SiblingBondUtility.TryGetAdultSiblingPartner(pawn, out Pawn partner)) continue;
            if (pawn.thingIDNumber > partner.thingIDNumber) continue;
            if (TryGet(pawn, partner, out _)) continue;
            PairRecord rec = GetOrCreate(pawn, partner);
            rec.pairStatus = SiblingBondStatus.Normal;
        }
    }

    void FillSpawnedPawnIndex()
    {
        _spawnedScratch.Clear();
        foreach (Pawn p in PawnsFinder.AllMaps_Spawned)
        {
            if (p == null || p.Dead) continue;
            _spawnedScratch[p.thingIDNumber] = p;
        }
    }

    void TickPairsLowFrequency()
    {
        FillSpawnedPawnIndex();
        BackfillAdultSiblingPairs();
        if (pairs.Count == 0) return;
        Dictionary<int, Pawn> spawned = _spawnedScratch;
        for (int i = 0; i < pairs.Count; i++)
        {
            PairRecord rec = pairs[i];
            if (!TryResolveSpawnedPair(rec, spawned, out Pawn lo, out Pawn hi)) continue;
            if (!SiblingBondUtility.IsAdultSiblingRomancePair(lo, hi)) continue;
            if (lo.Map != hi.Map) continue;
            SiblingBondSocialHelper.TickPair(this, lo, hi, rec);
            if (!rec.twinContract && SiblingBondRitualUtility.CanPerformTwinContract(lo, out _))
                SiblingBondRitualUtility.TryPerformTwinContract(lo);
            else if (rec.twinContract && !rec.deepEmpathy && rec.pairStatus == SiblingBondStatus.Normal)
            {
                rec.deepEmpathy = true;
                TwinBondUtility.SyncEmpathyHediff(lo, hi, true);
            }
            TwinBondUtility.TickPairLowFrequency(lo, hi);
        }
    }

    public override void GameComponentTick()
    {
        base.GameComponentTick();
        int tick = Find.TickManager.TicksGame;
        if (tick % 6000 == 0)
        {
            EmTransientCache.PruneIfDue();
            TickPairsLowFrequency();
            TickEmotionsAndCrisis();
        }
        if (tick % 120 == 0)
            ProcessPendingEvents();
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref pairs, "BodyFluid.SiblingBondPairs", LookMode.Deep);
        Scribe_Collections.Look(ref archive, "BodyFluid.SiblingBondArchive", LookMode.Deep);
        Scribe_Collections.Look(ref pending, "BodyFluid.SiblingBondPending", LookMode.Deep);
        pairs ??= new List<PairRecord>();
        archive ??= new List<ArchiveEvent>();
        pending ??= new List<PendingBondEvent>();
        pairIndex = new Dictionary<long, PairRecord>();
        for (int i = 0; i < pairs.Count; i++)
        {
            PairRecord r = pairs[i];
            if (r == null) continue;
            if (r.pairKey != 0)
                pairIndex[r.pairKey] = r;
            r.loToHi ??= DefaultEmotion();
            r.hiToLo ??= DefaultEmotion();
        }
    }
}