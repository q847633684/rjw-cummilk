using System.Collections.Generic;
using RimWorld;
using Verse;

namespace BodyFluid.ACI;

public class GameComponent_FamilyDaily : GameComponent
{
    const int LowFreqInterval = 6000;

    List<FamilyDailyRecord> records = new();
    Dictionary<long, FamilyDailyRecord> index = new();
    int lastLowFreqTick = -LowFreqInterval;

    public GameComponent_FamilyDaily(Game game) { }

    public static GameComponent_FamilyDaily Instance
        => Current.Game?.GetComponent<GameComponent_FamilyDaily>();

    public static GameComponent_FamilyDaily Ensure()
    {
        if (Current.Game == null) return null;
        GameComponent_FamilyDaily c = Current.Game.GetComponent<GameComponent_FamilyDaily>();
        if (c != null) return c;
        c = new GameComponent_FamilyDaily(Current.Game);
        Current.Game.components.Add(c);
        return c;
    }

    public bool TryGet(Pawn a, Pawn b, out FamilyDailyRecord rec)
    {
        rec = null;
        if (a == null || b == null) return false;
        return index.TryGetValue(FamilyDailyUtility.MakePairKey(a, b), out rec);
    }

    public FamilyDailyRecord GetOrCreate(Pawn a, Pawn b)
    {
        long key = FamilyDailyUtility.MakePairKey(a, b);
        if (index.TryGetValue(key, out FamilyDailyRecord rec)) return rec;
        int lo = a.thingIDNumber < b.thingIDNumber ? a.thingIDNumber : b.thingIDNumber;
        int hi = a.thingIDNumber < b.thingIDNumber ? b.thingIDNumber : a.thingIDNumber;
        rec = new FamilyDailyRecord
        {
            firstPawnId = lo,
            secondPawnId = hi,
            pairKey = key,
            lastSeenSameMapDay = GenDate.DaysPassed,
        };
        records.Add(rec);
        index[key] = rec;
        return rec;
    }

    public override void GameComponentTick()
    {
        if (Current.Game == null) return;
        int now = Find.TickManager.TicksGame;
        if (now - lastLowFreqTick < LowFreqInterval) return;
        lastLowFreqTick = now;
        if (records.Count == 0) return;

        // O(W + N)：本轮低频维护仅构建一次全图+世界存活 Pawn 索引，避免对每条记录线性扫描所有 Pawn。
        Dictionary<int, Pawn> pawnsById = BuildPawnIndex();
        TickSeparationAndReunion(pawnsById);
        DecayFriction();
        PruneDeadRecords(pawnsById);
    }

    void TickSeparationAndReunion(Dictionary<int, Pawn> pawnsById)
    {
        int day = GenDate.DaysPassed;
        for (int i = 0; i < records.Count; i++)
        {
            FamilyDailyRecord rec = records[i];
            pawnsById.TryGetValue(rec.firstPawnId, out Pawn a);
            pawnsById.TryGetValue(rec.secondPawnId, out Pawn b);
            if (!FamilyDailyUtility.Qualifies(a, b)) continue;
            if (a.Map == b.Map)
            {
                if (rec.lastAwayDay >= 0 && day - rec.lastAwayDay >= FamilyDailyUtility.ReunionAwayDays)
                    FamilyDailyEventService.OnReunion(a, b, rec);
                rec.lastSeenSameMapDay = day;
                rec.lastAwayDay = -1;
            }
            else
            {
                if (rec.lastAwayDay < 0) rec.lastAwayDay = day;
                FamilyDailyEventService.OnSeparationTick(a, b, rec, day);
            }
        }
    }

    void DecayFriction()
    {
        for (int i = 0; i < records.Count; i++)
        {
            FamilyDailyRecord rec = records[i];
            if (rec.friction > 0f) rec.friction = UnityEngine.Mathf.Max(0f, rec.friction - 0.35f);
            if (rec.warmth < 100f && rec.friction < 15f) rec.warmth += 0.12f;
        }
    }

    void PruneDeadRecords(Dictionary<int, Pawn> pawnsById)
    {
        for (int i = records.Count - 1; i >= 0; i--)
        {
            FamilyDailyRecord rec = records[i];
            pawnsById.TryGetValue(rec.firstPawnId, out Pawn a);
            pawnsById.TryGetValue(rec.secondPawnId, out Pawn b);
            bool aDead = a == null || a.Dead;
            bool bDead = b == null || b.Dead;
            if (aDead && bDead && rec.memories.Count == 0 && rec.warmth < 25f)
            {
                index.Remove(rec.pairKey);
                records.RemoveAt(i);
            }
        }
    }

    static Dictionary<int, Pawn> BuildPawnIndex()
    {
        var map = new Dictionary<int, Pawn>(64);
        List<Map> maps = Find.Maps;
        if (maps != null)
        {
            for (int m = 0; m < maps.Count; m++)
            {
                var pawns = maps[m]?.mapPawns?.AllPawns;
                if (pawns == null) continue;
                for (int i = 0; i < pawns.Count; i++)
                {
                    Pawn p = pawns[i];
                    if (p != null && p.thingIDNumber > 0)
                        map[p.thingIDNumber] = p;
                }
            }
        }
        List<Pawn> world = Find.WorldPawns?.AllPawnsAlive;
        if (world != null)
        {
            for (int i = 0; i < world.Count; i++)
            {
                Pawn p = world[i];
                if (p != null && p.thingIDNumber > 0 && !map.ContainsKey(p.thingIDNumber))
                    map[p.thingIDNumber] = p;
            }
        }
        return map;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref records, "familyDailyRecords", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
            RebuildIndex();
        if (Scribe.mode == LoadSaveMode.LoadingVars)
        {
            records ??= new List<FamilyDailyRecord>();
            RebuildIndex();
        }
    }

    void RebuildIndex()
    {
        index.Clear();
        if (records == null) return;
        for (int i = 0; i < records.Count; i++)
        {
            FamilyDailyRecord r = records[i];
            if (r == null) continue;
            if (r.pairKey == 0 && r.firstPawnId > 0 && r.secondPawnId > 0)
                r.pairKey = FamilyDailyUtility.MakePairKey(r.firstPawnId, r.secondPawnId);
            if (r.pairKey != 0) index[r.pairKey] = r;
        }
    }
}