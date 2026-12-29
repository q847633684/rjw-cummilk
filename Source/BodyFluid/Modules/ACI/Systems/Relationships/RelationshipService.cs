using BodyFluid.ACI.Core.Constants;
using BodyFluid.ACI.Core.Utilities;
using BodyFluid.ACI.Patches.Harmony;
using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Verse;

namespace BodyFluid.ACI.Systems.Relationships;

public class RelationshipService
{
    public class RelationshipCacheEntry
    {
        public readonly Lazy<bool> IsBloodRelationLazy;

        public readonly Lazy<IReadOnlyList<PawnRelationDef>> RelationsLazy;

        public RelationshipCacheEntry(Pawn pawn1, Pawn pawn2)
        {
            IsBloodRelationLazy = new Lazy<bool>(() => ComputeBloodRelation(pawn1, pawn2), LazyThreadSafetyMode.ExecutionAndPublication);
            RelationsLazy = new Lazy<IReadOnlyList<PawnRelationDef>>(() => ComputeRelations(pawn1, pawn2), LazyThreadSafetyMode.ExecutionAndPublication);
        }

        private static bool ComputeBloodRelation(Pawn pawn1, Pawn pawn2)
        {
            try
            {
                return pawn1.relations.FamilyByBlood.Contains<Pawn>(pawn2);
            }
            catch (Exception ex)
            {
                LogUtility.LogException("Checking blood relationship between " + pawn1.LabelShort + " and " + pawn2.LabelShort, ex, LogUtility.LogCategory.Relationships);
                return false;
            }
        }

        private static IReadOnlyList<PawnRelationDef> ComputeRelations(Pawn pawn1, Pawn pawn2)
        {
            try
            {
                IReadOnlyList<PawnRelationDef> readOnlyList = pawn1.GetRelations(pawn2)?.ToList();
                return readOnlyList ?? _emptyRelations;
            }
            catch (Exception ex)
            {
                LogUtility.LogException("Getting relations between " + pawn1.LabelShort + " and " + pawn2.LabelShort, ex, LogUtility.LogCategory.Relationships);
                return _emptyRelations;
            }
        }
    }

    private readonly BodyFluid.ACI.Core.Utilities.LRUCache<long, RelationshipCacheEntry> _cache;

    private static readonly IReadOnlyList<PawnRelationDef> _emptyRelations = new List<PawnRelationDef>(0);

    public RelationshipService()
    {
        GameConstants.Cache.Initialize();
        _cache = new BodyFluid.ACI.Core.Utilities.LRUCache<long, RelationshipCacheEntry>(GameConstants.Cache.MaxRelationshipCacheSize, delegate
        {
        });
    }

    private RelationshipCacheEntry GetOrAddEntry(Pawn pawn1, Pawn pawn2)
    {
        long pairKey = GetPairKey(pawn1.thingIDNumber, pawn2.thingIDNumber);
        if (_cache.TryGetValue(pairKey, out RelationshipCacheEntry value))
        {
            return value;
        }
        RelationshipCacheEntry relationshipCacheEntry = new RelationshipCacheEntry(pawn1, pawn2);
        _cache.Set(pairKey, relationshipCacheEntry);
        return relationshipCacheEntry;
    }

    public bool AreRelatedByBlood(Pawn pawn1, Pawn pawn2)
    {
        if (!PawnHelper.AreBothValidForRelationships(pawn1, pawn2))
        {
            return false;
        }
        if (pawn1 == pawn2)
        {
            return true;
        }
        return GetOrAddEntry(pawn1, pawn2).IsBloodRelationLazy.Value;
    }

    public IReadOnlyList<PawnRelationDef> GetRelations(Pawn pawn1, Pawn pawn2)
    {
        if (!PawnHelper.AreBothValidForRelationships(pawn1, pawn2))
        {
            return _emptyRelations;
        }
        return GetOrAddEntry(pawn1, pawn2).RelationsLazy.Value;
    }

    public void ClearCache()
    {
        _cache.Clear();
    }

    public void InvalidateCacheForPawn(Pawn pawn)
    {
        if (pawn == null)
        {
            return;
        }
        int thingIDNumber = pawn.thingIDNumber;
        List<long> list = new List<long>();
        foreach (long key in _cache.Keys)
        {
            int num = (int)(key >> 32);
            int num2 = (int)(key & 0xFFFFFFFFu);
            if (num == thingIDNumber || num2 == thingIDNumber)
            {
                list.Add(key);
            }
        }
        foreach (long item in list)
        {
            _cache.Remove(item);
        }
    }

    private static long GetPairKey(int id1, int id2)
    {
        if (id1 > id2)
        {
            int num = id2;
            id2 = id1;
            id1 = num;
        }
        return (long)(((ulong)(uint)id1 << 32) | (uint)id2);
    }

    public (int count, int capacity) GetCacheStats()
    {
        return (count: _cache.Count, capacity: _cache.Capacity);
    }
}
