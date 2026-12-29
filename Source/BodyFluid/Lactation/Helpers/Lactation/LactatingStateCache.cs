using System.Collections.Generic;
using RimWorld;
using Verse;

namespace BodyFluid.Lactation;

public static class LactatingStateCache
{
    private const int LactatingStateCacheTicks = 60;
    private static readonly Dictionary<Pawn, (bool value, int tick)> Cache = new();

    /// <summary>统一泌乳判断：本体 Lactating 或 RJW 系 BodyFluid_Lactating_Drug / BodyFluid_Lactating_Permanent / BodyFluid_Heavy_Lactating_Permanent。带 60 tick 缓存。</summary>
    public static bool IsInLactatingState(this Pawn pawn)
    {
        if (pawn?.health?.hediffSet == null) return false;
        int now = Find.TickManager.TicksGame;
        if (Cache.TryGetValue(pawn, out var cached)
            && now >= cached.tick
            && now - cached.tick < LactatingStateCacheTicks)
            return cached.value;
        bool value = pawn.health.hediffSet.HasHediff(HediffDefOf.Lactating)
            || (DefDatabase<HediffDef>.GetNamedSilentFail("BodyFluid_Lactating_Drug") is HediffDef d1 && pawn.health.hediffSet.HasHediff(d1))
            || (DefDatabase<HediffDef>.GetNamedSilentFail("BodyFluid_Lactating_Permanent") is HediffDef d2 && pawn.health.hediffSet.HasHediff(d2))
            || (DefDatabase<HediffDef>.GetNamedSilentFail("BodyFluid_Heavy_Lactating_Permanent") is HediffDef d3 && pawn.health.hediffSet.HasHediff(d3));
        Cache[pawn] = (value, now);
        return value;
    }

    /// <summary>清除泌乳缓存（如 hediff 变更时可调，非必须）。</summary>
    public static void ClearLactatingStateCache(Pawn pawn = null)
    {
        if (pawn == null) Cache.Clear();
        else Cache.Remove(pawn);
    }

    /// <summary>修剪已销毁 Pawn 或过期条目。</summary>
    internal static void PruneLactatingStateCache(int now)
    {
        if (Cache.Count == 0) return;
        List<Pawn> stale = null;
        foreach (var kv in Cache)
        {
            Pawn p = kv.Key;
            if (p == null || p.Destroyed || now < kv.Value.tick
                || now - kv.Value.tick >= LactatingStateCacheTicks * 8)
            {
                stale ??= new List<Pawn>();
                stale.Add(p);
            }
        }
        if (stale == null) return;
        for (int i = 0; i < stale.Count; i++)
            Cache.Remove(stale[i]);
    }
}