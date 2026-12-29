using System.Collections.Generic;
using System.Linq;
using BodyFluid.ACI.Core.Constants;
using BodyFluid.ACI.Core.Utilities;
using RimWorld;
using Verse;

namespace BodyFluid.ACI.Systems.Ideology;

public sealed class PreceptHandler
{
    private readonly BodyFluid.ACI.Core.Utilities.LRUCache<(int pawnId, string preceptDefName), bool> _cache;

    public PreceptHandler()
    {
        GameConstants.Cache.Initialize();
        _cache = new BodyFluid.ACI.Core.Utilities.LRUCache<(int, string), bool>(GameConstants.Cache.MaxPreceptCacheSize);
    }

    public bool PawnHasPrecept(Pawn pawn, string preceptDefName)
    {
        if (pawn?.Ideo == null || string.IsNullOrEmpty(preceptDefName) || !ModsConfig.IdeologyActive)
        {
            return false;
        }
        var key = (pawn.thingIDNumber, preceptDefName);
        if (_cache.TryGetValue(key, out var value))
        {
            return value;
        }
        bool flag = CheckPreceptInternal(pawn, preceptDefName);
        _cache.Set(key, flag);
        return flag;
    }

    public void ClearCacheForPawn(Pawn pawn)
    {
        if (pawn == null)
        {
            return;
        }
        int id = pawn.thingIDNumber;
        List<(int, string)> list = new List<(int, string)>();
        foreach (var key in _cache.Keys)
        {
            if (key.pawnId == id)
            {
                list.Add(key);
            }
        }
        foreach (var item in list)
        {
            _cache.Remove(item);
        }
    }

    public void CleanupStaleEntries()
    {
        HashSet<int> aliveIds = PawnsFinder.AllMapsWorldAndTemporary_Alive.Select((Pawn p) => p.thingIDNumber).ToHashSet();
        List<(int, string)> list = new List<(int, string)>();
        foreach (var key in _cache.Keys)
        {
            if (!aliveIds.Contains(key.pawnId))
            {
                list.Add(key);
            }
        }
        foreach (var item in list)
        {
            _cache.Remove(item);
        }
    }

    public void ClearCache()
    {
        _cache.Clear();
    }

    private static bool CheckPreceptInternal(Pawn pawn, string preceptDefName)
    {
        return (pawn.Ideo?.PreceptsListForReading)?.Any((Precept precept) => precept?.def?.defName == preceptDefName) ?? false;
    }
}
