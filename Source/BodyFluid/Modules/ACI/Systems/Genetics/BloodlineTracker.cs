using System;
using System.Collections.Generic;
using System.Linq;
using BodyFluid.ACI.Core.Constants;
using BodyFluid.ACI.Core.Utilities;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace BodyFluid.ACI.Systems.Genetics;

public class BloodlineTracker : WorldComponent
{
    private Dictionary<int, int> pawnGenerations = new Dictionary<int, int>();

    private Dictionary<int, int> lastCalculatedTicks = new Dictionary<int, int>();

    private readonly BodyFluid.ACI.Core.Utilities.LRUCache<int, int> _generationCache;

    public BloodlineTracker(World world)
        : base(world)
    {
        GameConstants.Cache.Initialize();
        _generationCache = new BodyFluid.ACI.Core.Utilities.LRUCache<int, int>(GameConstants.Cache.MaxRelationshipCacheSize / 4);
    }

    public int GetGeneration(Pawn pawn)
    {
        if (!PawnHelper.IsValidForGenetics(pawn) || !ShouldTrackPawn(pawn))
        {
            return 0;
        }
        int thingIDNumber = pawn.thingIDNumber;
        if (_generationCache.TryGetValue(thingIDNumber, out var value) && !NeedsRecalculation(thingIDNumber))
        {
            return value;
        }
        if (NeedsRecalculation(thingIDNumber))
        {
            int val = CalculateGenerationOptimized(pawn);
            val = Math.Max(0, Math.Min(val, 3));
            SetGeneration(pawn, val); // OPT-04：按实例写入，免去 O(N) 全世界查找。
            return val;
        }
        if (!pawnGenerations.TryGetValue(thingIDNumber, out var value2))
        {
            return 0;
        }
        return value2;
    }

    private int CalculateGenerationOptimized(Pawn pawn)
    {
        Pawn mother = pawn.GetMother();
        Pawn father = pawn.GetFather();
        if (mother == null || father == null)
        {
            return 0;
        }
        if (!FamilyUtility.AreRelatedByBlood(mother, father))
        {
            return 0;
        }
        return BloodlineGenerationMath.NextGeneration(
            true,
            GetParentGeneration(mother),
            GetParentGeneration(father));
    }

    private int GetParentGeneration(Pawn parent, int depth = 0)
    {
        if (depth > 10)
        {
            LogUtility.Warning("Generation calculation depth exceeded for " + parent.LabelShort);
            return 0;
        }
        if (_generationCache.TryGetValue(parent.thingIDNumber, out var value))
        {
            return value;
        }
        if (pawnGenerations.TryGetValue(parent.thingIDNumber, out var value2) && !NeedsRecalculation(parent.thingIDNumber))
        {
            _generationCache.Set(parent.thingIDNumber, value2);
            return value2;
        }
        Pawn mother = parent.GetMother();
        Pawn father = parent.GetFather();
        if (mother == null || father == null || !FamilyUtility.AreRelatedByBlood(mother, father))
        {
            _generationCache.Set(parent.thingIDNumber, 0);
            return 0;
        }
        // BUG-14：父系祖先世代一并计入（与 CalculateGenerationOptimized 取父母最大值口径一致），封顶 3。
        int num = BloodlineGenerationMath.NextGeneration(
            true,
            GetParentGeneration(mother, depth + 1),
            GetParentGeneration(father, depth + 1));
        _generationCache.Set(parent.thingIDNumber, num);
        return num;
    }

    /// <summary>OPT-04：按实例写入，避免 FindPawnById 全图/全世界 O(N) 扫描。</summary>
    public void SetGeneration(Pawn pawn, int generation)
    {
        if (pawn != null && ShouldTrackPawn(pawn))
        {
            int pawnId = pawn.thingIDNumber;
            int value = Math.Max(0, Math.Min(generation, 3));
            pawnGenerations[pawnId] = value;
            lastCalculatedTicks[pawnId] = Find.TickManager.TicksGame;
            _generationCache.Set(pawnId, value);
        }
    }

    /// <summary>保留旧签名（兼容外部按 ID 调用）；有实例时走实例版。</summary>
    public void SetGeneration(int pawnId, int generation)
    {
        Pawn pawn = FindPawnById(pawnId);
        if (pawn != null)
        {
            SetGeneration(pawn, generation);
        }
    }

    public void InvalidateGeneration(int pawnId)
    {
        lastCalculatedTicks.Remove(pawnId);
        _generationCache.Remove(pawnId);
    }

    public void RemovePawn(int pawnId)
    {
        pawnGenerations.Remove(pawnId);
        lastCalculatedTicks.Remove(pawnId);
        _generationCache.Remove(pawnId);
    }

    public void CleanupDeadPawnsExternal()
    {
        HashSet<int> relevantPawnIds = (from p in PawnsFinder.AllMapsWorldAndTemporary_Alive.Where(ShouldTrackPawn)
            select p.thingIDNumber).ToHashSet();
        foreach (int item in pawnGenerations.Keys.Where((int key) => !relevantPawnIds.Contains(key)).ToList())
        {
            RemovePawn(item);
        }
    }

    public void PerformDeepCleanupExternal()
    {
        foreach (int item in pawnGenerations.Keys.Where((int key) => FindPawnById(key) == null).ToList())
        {
            RemovePawn(item);
        }
        int currentTick = Find.TickManager.TicksGame;
        foreach (int item2 in (from kvp in lastCalculatedTicks
            where currentTick - kvp.Value > 1800000
            select kvp.Key).ToList())
        {
            InvalidateGeneration(item2);
        }
    }

    public void ClearCache()
    {
        pawnGenerations.Clear();
        lastCalculatedTicks.Clear();
        _generationCache.Clear();
    }

    private bool ShouldTrackPawn(Pawn pawn)
    {
        if (pawn == null || pawn.Dead)
        {
            return false;
        }
        if (PawnHelper.IsPlayerColonist(pawn))
        {
            return true;
        }
        if (pawn.IsPrisonerOfColony)
        {
            return true;
        }
        if (IsRelatedToTrackedPawn(pawn))
        {
            return true;
        }
        Pawn mother = pawn.GetMother();
        Pawn father = pawn.GetFather();
        if (mother != null && father != null && FamilyUtility.AreRelatedByBlood(mother, father))
        {
            return true;
        }
        return false;
    }

    private bool IsRelatedToTrackedPawn(Pawn pawn)
    {
        if (!PawnHelper.IsValidForRelationships(pawn))
        {
            return false;
        }
        if (PawnHelper.IsPlayerColonist(pawn))
        {
            return true;
        }
        if (pawn.IsPrisonerOfColony)
        {
            return true;
        }
        IEnumerable<Pawn> enumerable = pawn.relations?.FamilyByBlood;
        if (enumerable == null || !enumerable.Any())
        {
            return false;
        }
        return enumerable.Take(5).Any((Pawn relative) => relative != null && !relative.Dead && (PawnHelper.IsPlayerColonist(relative) || pawnGenerations.ContainsKey(relative.thingIDNumber)));
    }

    private bool NeedsRecalculation(int pawnId)
    {
        if (lastCalculatedTicks.TryGetValue(pawnId, out var value))
        {
            return Find.TickManager.TicksGame - value > 60000;
        }
        return true;
    }

    private static Pawn? FindPawnById(int id)
    {
        if (id <= 0)
        {
            return null;
        }
        return PawnsFinder.AllMapsWorldAndTemporary_AliveOrDead.FirstOrDefault((Pawn p) => p.thingIDNumber == id);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref pawnGenerations, "pawnGenerations", LookMode.Value, LookMode.Value);
        Scribe_Collections.Look(ref lastCalculatedTicks, "lastCalculatedTicks", LookMode.Value, LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            if (pawnGenerations == null)
            {
                pawnGenerations = new Dictionary<int, int>();
            }
            if (lastCalculatedTicks == null)
            {
                lastCalculatedTicks = new Dictionary<int, int>();
            }
        }
    }

    public void RecalculateAllGenerations()
    {
        lastCalculatedTicks.Clear();
        _generationCache.Clear();
        foreach (Pawn item in PawnsFinder.AllMapsWorldAndTemporary_Alive.Where((Pawn p) => PawnHelper.IsValidForGenetics(p) && ShouldTrackPawn(p)).ToList())
        {
            try
            {
                GetGeneration(item);
            }
            catch (Exception ex)
            {
                LogUtility.LogException("Failed to recalculate generation for pawn " + PawnHelper.GetSafeName(item), ex, LogUtility.LogCategory.Genetics);
            }
        }
    }

    public (int generationCount, int tickCount) GetCacheStats()
    {
        return (generationCount: pawnGenerations.Count, tickCount: lastCalculatedTicks.Count);
    }
}
