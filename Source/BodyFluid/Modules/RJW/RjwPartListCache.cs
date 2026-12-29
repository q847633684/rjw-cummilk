using System;
using System.Collections.Generic;
using rjw;
using Verse;

namespace BodyFluid.RJW;

/// <summary>
/// 短窗口（15 tick）只读 RJW 器官列表缓存，按 (thingIDNumber, hediffCount) 双重校验，
/// 避免单帧内反复分配 GetBreastList() / get_AllPartsHediffList()；手术/受伤变更 hediff 数时立即失效。
/// </summary>
public static class RjwPartListCache
{
    const int CacheWindowTicks = 15;

    struct CacheEntry
    {
        public IReadOnlyList<Hediff> List;
        public int Tick;
        public int HediffCount;
    }

    static readonly Dictionary<int, CacheEntry> BreastsCache = new();
    static readonly Dictionary<int, CacheEntry> AllPartsCache = new();

    public static IReadOnlyList<Hediff> GetBreastsCached(this Pawn pawn)
    {
        if (pawn?.health?.hediffSet?.hediffs == null)
            return Array.Empty<Hediff>();
        int id = pawn.thingIDNumber;
        int now = Find.TickManager?.TicksGame ?? 0;
        int hCount = pawn.health.hediffSet.hediffs.Count;
        if (id != 0
            && BreastsCache.TryGetValue(id, out CacheEntry c)
            && now >= c.Tick
            && now - c.Tick < CacheWindowTicks
            && c.HediffCount == hCount)
            return c.List;

        IReadOnlyList<Hediff> list;
        try
        {
            List<Hediff> raw = pawn.GetBreastList();
            list = (raw != null && raw.Count > 0) ? raw : Array.Empty<Hediff>();
        }
        catch
        {
            list = Array.Empty<Hediff>();
        }
        if (id != 0)
            BreastsCache[id] = new CacheEntry { List = list, Tick = now, HediffCount = hCount };
        return list;
    }

    public static IReadOnlyList<Hediff> GetAllSexPartsCached(this Pawn pawn)
    {
        if (pawn?.health?.hediffSet?.hediffs == null)
            return Array.Empty<Hediff>();
        int id = pawn.thingIDNumber;
        int now = Find.TickManager?.TicksGame ?? 0;
        int hCount = pawn.health.hediffSet.hediffs.Count;
        if (id != 0
            && AllPartsCache.TryGetValue(id, out CacheEntry c)
            && now >= c.Tick
            && now - c.Tick < CacheWindowTicks
            && c.HediffCount == hCount)
            return c.List;

        IReadOnlyList<Hediff> list;
        try
        {
            List<Hediff> raw = Genital_Helper.get_AllPartsHediffList(pawn);
            list = (raw != null && raw.Count > 0) ? raw : Array.Empty<Hediff>();
        }
        catch
        {
            list = Array.Empty<Hediff>();
        }
        if (id != 0)
            AllPartsCache[id] = new CacheEntry { List = list, Tick = now, HediffCount = hCount };
        return list;
    }

    internal static void Prune(int now)
    {
        PruneDict(BreastsCache, now);
        PruneDict(AllPartsCache, now);
    }

    static void PruneDict(Dictionary<int, CacheEntry> dict, int now)
    {
        if (dict.Count == 0) return;
        int maxAge = CacheWindowTicks * 16;
        List<int> stale = null;
        foreach (var kv in dict)
        {
            if (now < kv.Value.Tick || now - kv.Value.Tick >= maxAge)
            {
                stale ??= new List<int>();
                stale.Add(kv.Key);
            }
        }
        if (stale == null) return;
        for (int i = 0; i < stale.Count; i++)
            dict.Remove(stale[i]);
    }

    internal static void Clear()
    {
        BreastsCache.Clear();
        AllPartsCache.Clear();
    }
}
