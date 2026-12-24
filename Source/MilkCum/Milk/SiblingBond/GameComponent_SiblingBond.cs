using System.Collections.Generic;
using MilkCum.Core;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;

namespace MilkCum.Milk.SiblingBond;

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
    Dictionary<long, PairRecord> pairIndex = new();

    public GameComponent_SiblingBond(Game game) { }

    public static GameComponent_SiblingBond Instance
        => global::Verse.Current.Game?.GetComponent<GameComponent_SiblingBond>();

    public PairRecord GetOrCreate(Pawn a, Pawn b)
    {
        long key = SiblingBondUtility.GetPairKey(a, b);
        if (!pairIndex.TryGetValue(key, out PairRecord rec))
        {
            rec = new PairRecord { pairKey = key };
            if (rec.romanceStartDay < 0)
                rec.romanceStartDay = GenDate.DaysPassed;
            pairs.Add(rec);
            pairIndex[key] = rec;
        }
        return rec;
    }

    public SiblingBondStage GetStage(Pawn a, Pawn b)
    {
        if (!SiblingBondUtility.IsAdultSiblingRomancePair(a, b)) return SiblingBondStage.None;
        PairRecord rec = GetOrCreate(a, b);
        if (rec.twinContract || rec.twinMutualLock) return SiblingBondStage.Contracted;
        if (MeetsBondedThreshold(a, b, rec)) return SiblingBondStage.Bonded;
        return SiblingBondStage.Basic;
    }

    bool MeetsBondedThreshold(Pawn a, Pawn b, PairRecord rec)
    {
        int days = GenDate.DaysPassed - rec.romanceStartDay;
        if (days >= SiblingBondUtility.BondedMinDaysTogether) return true;
        if (SiblingBondUtility.MutualHolokeys(a, b)
            && a.relations.OpinionOf(b) >= SiblingBondUtility.GoodwillBondedThreshold
            && b.relations.OpinionOf(a) >= SiblingBondUtility.GoodwillBondedThreshold)
            return true;
        return false;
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

    public override void GameComponentTick()
    {
        base.GameComponentTick();
        int tick = Find.TickManager.TicksGame;
        if (tick % 6000 != 0) return;
        EmTransientCache.PruneIfDue();
        SiblingBondSocialHelper.TickLowFrequency(tick);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref pairs, "MilkCum.SiblingBondPairs", LookMode.Deep);
        Scribe_Collections.Look(ref archive, "MilkCum.SiblingBondArchive", LookMode.Deep);
        pairs ??= new List<PairRecord>();
        archive ??= new List<ArchiveEvent>();
        pairIndex = new Dictionary<long, PairRecord>();
        for (int i = 0; i < pairs.Count; i++)
        {
            PairRecord r = pairs[i];
            if (r != null && r.pairKey != 0)
                pairIndex[r.pairKey] = r;
        }
    }
}