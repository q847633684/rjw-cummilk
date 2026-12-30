using System;
using System.Collections.Generic;
using System.Linq;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Gear;

namespace BodyFluid.Bond;

/// <summary>生物太极 · 活体谐振个体存档记录。</summary>
public sealed class BioTaijiRecord : IExposable
{
    public float yinYang;
    public ResonanceTier tier = ResonanceTier.InitialLink;
    public float tierXp;
    public bool transitionReady;
    public int retreatTicks;
    public int lastOverloadTick = -99999;

    public void ExposeData()
    {
        Scribe_Values.Look(ref yinYang, "yinYang", 0f);
        Scribe_Values.Look(ref tier, "tier", ResonanceTier.InitialLink);
        Scribe_Values.Look(ref tierXp, "tierXp", 0f);
        Scribe_Values.Look(ref transitionReady, "transitionReady", false);
        Scribe_Values.Look(ref retreatTicks, "retreatTicks", 0);
        Scribe_Values.Look(ref lastOverloadTick, "lastOverloadTick", -99999);
    }
}

public class GameComponent_BioTaijiResonance : GameComponent
{
    Dictionary<int, BioTaijiRecord> records = new();

    public GameComponent_BioTaijiResonance(Game game) : base()
    {
        records = new Dictionary<int, BioTaijiRecord>();
    }

    public static GameComponent_BioTaijiResonance Instance
        => Current.Game?.GetComponent<GameComponent_BioTaijiResonance>();

    public IEnumerable<KeyValuePair<int, BioTaijiRecord>> AllRecords => records;

    public bool TryGetRecord(int pawnId, out BioTaijiRecord rec)
        => records.TryGetValue(pawnId, out rec);

    public BioTaijiRecord GetOrCreate(int pawnId)
    {
        if (!records.TryGetValue(pawnId, out var rec) || rec == null)
        {
            rec = new BioTaijiRecord();
            records[pawnId] = rec;
        }
        return rec;
    }

    static readonly HashSet<int> AliveIdsScratch = new();
    static readonly List<int> StaleIdsScratch = new();

    public override void GameComponentTick()
    {
        if (Find.TickManager == null) return;
        int ticks = Find.TickManager.TicksGame;
        if (ticks % 250 == 0)
            BioTaijiResonanceSystem.Tick();
        if (ticks % 15000 == 0)
            PruneDeadRecords();
    }

    void PruneDeadRecords()
    {
        if (records == null || records.Count == 0) return;
        AliveIdsScratch.Clear();
        StaleIdsScratch.Clear();

        List<Pawn> worldAlive = Find.WorldPawns?.AllPawnsAlive;
        if (worldAlive != null)
        {
            for (int i = 0; i < worldAlive.Count; i++)
            {
                Pawn p = worldAlive[i];
                if (p != null && !p.Dead && !p.Destroyed)
                    AliveIdsScratch.Add(p.thingIDNumber);
            }
        }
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
                    if (p != null && !p.Dead && !p.Destroyed)
                        AliveIdsScratch.Add(p.thingIDNumber);
                }
            }
        }

        foreach (var kv in records)
        {
            if (!AliveIdsScratch.Contains(kv.Key))
                StaleIdsScratch.Add(kv.Key);
        }
        for (int i = 0; i < StaleIdsScratch.Count; i++)
            records.Remove(StaleIdsScratch[i]);

        AliveIdsScratch.Clear();
        StaleIdsScratch.Clear();
    }

    public override void StartedNewGame()
    {
        base.StartedNewGame();
        records.Clear();
    }

    public override void ExposeData()
    {
        base.ExposeData();
        List<int> keys = Scribe.mode == LoadSaveMode.Saving ? records.Keys.ToList() : null;
        List<BioTaijiRecord> vals = Scribe.mode == LoadSaveMode.Saving ? keys.Select(k => records[k]).ToList() : null;
        Scribe_Collections.Look(ref keys, "BodyFluid.BioTaiji.Keys", LookMode.Value);
        Scribe_Collections.Look(ref vals, "BodyFluid.BioTaiji.Vals", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.LoadingVars)
        {
            records = new Dictionary<int, BioTaijiRecord>();
            if (keys != null && vals != null)
            {
                int n = Math.Min(keys.Count, vals.Count);
                for (int i = 0; i < n; i++)
                {
                    if (vals[i] != null)
                        records[keys[i]] = vals[i];
                }
            }
        }
        else if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            PruneDeadRecords();
        }
    }
}
