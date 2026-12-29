using System.Collections.Generic;
using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>认奶 + 乳母累计。见 记忆库/逻辑.md §12.15–12.16。</summary>
public class GameComponent_MilkFlavorMemory : GameComponent
{
    public class Entry : IExposable
    {
        public int producerId = -1;
        public int streakDays;
        public int lastAbsDay = -1;

        public void ExposeData()
        {
            Scribe_Values.Look(ref producerId, "producerId", -1);
            Scribe_Values.Look(ref streakDays, "streakDays", 0);
            Scribe_Values.Look(ref lastAbsDay, "lastAbsDay", -1);
        }
    }

    public class WetNursePair : IExposable
    {
        public int nurseId;
        public int babyId;
        public int nurseCount;

        public void ExposeData()
        {
            Scribe_Values.Look(ref nurseId, "BodyFluid.WetNurseId", 0);
            Scribe_Values.Look(ref babyId, "BodyFluid.WetNurseBabyId", 0);
            Scribe_Values.Look(ref nurseCount, "BodyFluid.WetNurseCount", 0);
        }
    }

    /// <summary>按 (feeder, baby) 持久化依恋点，避免轮流喂双胞胎时清零。</summary>
    public class NursingBondPair : IExposable
    {
        public int feederId;
        public int babyId;
        public int points;

        public void ExposeData()
        {
            Scribe_Values.Look(ref feederId, "BodyFluid.NursingBondFeederId", 0);
            Scribe_Values.Look(ref babyId, "BodyFluid.NursingBondBabyId", 0);
            Scribe_Values.Look(ref points, "BodyFluid.NursingBondPoints", 0);
        }
    }

    public const int WetNurseThreshold = 10;

    Dictionary<int, Entry> byConsumer = new();
    List<WetNursePair> wetNursePairs = new();
    List<NursingBondPair> nursingBondPairs = new();

    public GameComponent_MilkFlavorMemory(Game game) { }

    public override void FinalizeInit()
    {
        base.FinalizeInit();
        EmTransientCache.ClearAll();
    }

    public static GameComponent_MilkFlavorMemory Get()
        => Current.Game?.GetComponent<GameComponent_MilkFlavorMemory>();

    public Entry GetOrCreate(int consumerId)
    {
        if (!byConsumer.TryGetValue(consumerId, out var e))
        {
            e = new Entry();
            byConsumer[consumerId] = e;
        }
        return e;
    }

    public bool TryGet(int consumerId, out Entry e) => byConsumer.TryGetValue(consumerId, out e);

    /// <summary>同胞伴侣专享：抬高产主记忆权重（#4/#40）。</summary>
    public void FavorProducer(int consumerId, int producerId, int minStreak = 3)
    {
        if (consumerId <= 0 || producerId <= 0) return;
        var e = GetOrCreate(consumerId);
        e.producerId = producerId;
        e.lastAbsDay = GenDate.DaysPassed;
        if (e.streakDays < minStreak)
            e.streakDays = minStreak;
    }

    /// <summary>非生母亲喂完整一次时递增；达阈值确立乳母。</summary>
    public void RecordNonBioNurse(Pawn wetNurse, Pawn baby)
    {
        if (wetNurse == null || baby == null || wetNurse == baby) return;
        Pawn bioMom = baby.GetMother();
        if (bioMom == wetNurse) return;
        int nid = wetNurse.thingIDNumber;
        int bid = baby.thingIDNumber;
        WetNursePair pair = null;
        for (int i = 0; i < wetNursePairs.Count; i++)
        {
            if (wetNursePairs[i].nurseId == nid && wetNursePairs[i].babyId == bid)
            {
                pair = wetNursePairs[i];
                break;
            }
        }
        if (pair == null)
        {
            pair = new WetNursePair { nurseId = nid, babyId = bid };
            wetNursePairs.Add(pair);
        }
        pair.nurseCount++;
    }

    public int GetNonBioNurseCount(Pawn wetNurse, Pawn baby)
    {
        if (wetNurse == null || baby == null) return 0;
        int nid = wetNurse.thingIDNumber;
        int bid = baby.thingIDNumber;
        for (int i = 0; i < wetNursePairs.Count; i++)
        {
            var p = wetNursePairs[i];
            if (p.nurseId == nid && p.babyId == bid)
                return p.nurseCount;
        }
        return 0;
    }

    public bool IsWetNurseOf(Pawn nurse, Pawn child)
    {
        if (nurse == null || child == null) return false;
        return GetNonBioNurseCount(nurse, child) >= WetNurseThreshold;
    }

    public bool AreMilkSiblings(Pawn a, Pawn b)
    {
        if (a == null || b == null || a == b) return false;
        int aid = a.thingIDNumber;
        int bid = b.thingIDNumber;
        var nursesA = new HashSet<int>();
        for (int i = 0; i < wetNursePairs.Count; i++)
        {
            var p = wetNursePairs[i];
            if (p.nurseCount < WetNurseThreshold) continue;
            if (p.babyId == aid) nursesA.Add(p.nurseId);
        }
        for (int i = 0; i < wetNursePairs.Count; i++)
        {
            var p = wetNursePairs[i];
            if (p.nurseCount < WetNurseThreshold) continue;
            if (p.babyId == bid && nursesA.Contains(p.nurseId))
                return true;
        }
        return false;
    }

    /// <summary>增加 (feeder, baby) 依恋点并返回该对累计值。</summary>
    public int AddNursingBondPoints(Pawn feeder, Pawn baby, int add)
    {
        if (feeder == null || baby == null || add == 0) return 0;
        int fid = feeder.thingIDNumber;
        int bid = baby.thingIDNumber;
        NursingBondPair pair = null;
        for (int i = 0; i < nursingBondPairs.Count; i++)
        {
            if (nursingBondPairs[i].feederId == fid && nursingBondPairs[i].babyId == bid)
            {
                pair = nursingBondPairs[i];
                break;
            }
        }
        if (pair == null)
        {
            pair = new NursingBondPair { feederId = fid, babyId = bid };
            nursingBondPairs.Add(pair);
        }
        pair.points += add;
        return pair.points;
    }

    /// <summary>该 (feeder,baby) 是否为 feeder 当前积分最高的主依恋（平手取先出现）。</summary>
    public bool IsPrimaryNursingBond(Pawn feeder, Pawn baby)
    {
        if (feeder == null || baby == null) return false;
        int fid = feeder.thingIDNumber;
        int bid = baby.thingIDNumber;
        int bestPts = -1;
        int bestBaby = -1;
        for (int i = 0; i < nursingBondPairs.Count; i++)
        {
            var p = nursingBondPairs[i];
            if (p.feederId != fid) continue;
            if (p.points > bestPts)
            {
                bestPts = p.points;
                bestBaby = p.babyId;
            }
        }
        return bestBaby == bid;
    }

    public override void GameComponentTick()
    {
        base.GameComponentTick();
        EmTransientCache.PruneIfDue();
        // RISK-04：周期淘汰已销毁 Pawn 的条目，防长局 byConsumer/wetNursePairs/nursingBondPairs 无界膨胀。
        if (Find.TickManager.TicksGame % 180000 == 0)
            PruneStaleIds();
    }

    void PruneStaleIds()
    {
        var alive = new HashSet<int>();
        foreach (Pawn p in PawnsFinder.AllMapsWorldAndTemporary_AliveOrDead)
            alive.Add(p.thingIDNumber);
        List<int> dead = null;
        foreach (int k in byConsumer.Keys)
        {
            if (alive.Contains(k)) continue;
            dead ??= new List<int>();
            dead.Add(k);
        }
        if (dead != null)
            for (int i = 0; i < dead.Count; i++)
                byConsumer.Remove(dead[i]);
        wetNursePairs.RemoveAll(p => !alive.Contains(p.nurseId) || !alive.Contains(p.babyId));
        nursingBondPairs.RemoveAll(p => !alive.Contains(p.feederId) || !alive.Contains(p.babyId));
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref byConsumer, "BodyFluid.MilkFlavorByConsumer", LookMode.Value, LookMode.Deep);
        Scribe_Collections.Look(ref wetNursePairs, "BodyFluid.WetNursePairs", LookMode.Deep);
        Scribe_Collections.Look(ref nursingBondPairs, "BodyFluid.NursingBondPairs", LookMode.Deep);
        byConsumer ??= new Dictionary<int, Entry>();
        wetNursePairs ??= new List<WetNursePair>();
        nursingBondPairs ??= new List<NursingBondPair>();
    }
}
