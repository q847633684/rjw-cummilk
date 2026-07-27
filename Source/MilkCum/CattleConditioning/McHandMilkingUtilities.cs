using System.Collections.Generic;
using System.Linq;
using MilkCum.Core;
using MilkCum.Core.Settings;
using MilkCum.Fluids.Lactation.Comps;
using MilkCum.Fluids.Lactation.Helpers;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace MilkCum.CattleConditioning;

/// <summary>畜化「HC 式手挤」派发条件与乳池排空（不经原版 Milk Job 的逐 tick 条）。</summary>
public static class McHandMilkingDispatch
{
    public static bool ShouldUseMcHandMilkHumanJob(Pawn milker, Pawn target)
    {
        if (MilkCumDefOf.MC_HandMilkHuman == null)
            return false;
        if (!MilkCumSettings.cattleConditioningSystemEnabled || !MilkCumSettings.cattleConditioningHandMilkHcStyleJob)
            return false;
        if (milker == null || target == null)
            return false;
        if (target.IsEntity)
            return false;
        if (!target.RaceProps.Humanlike)
            return false;
        if (milker == target)
        {
            Building_Milking spot = milker.Map?.listerBuildings.AllBuildingsColonistOfClass<Building_Milking>()
                .Where(x => x.CanBeUsedBy(milker) && milker.CanReserveAndReach(x, PathEndMode.OnCell, Danger.Deadly))
                .OrderByDescending(x => x.YieldOffset())
                .ThenBy(x => x.PositionHeld.DistanceToSquared(milker.PositionHeld))
                .FirstOrDefault();
            if (spot != null && milker.GetStatValue(StatDefOf.AnimalGatherYield) + spot.YieldOffset() > 0f)
                return false;
        }
        return true;
    }
}

/// <summary>手挤结算：按与 <see cref="Fluids.Lactation.Jobs.JobDriver_MilkCumMilk"/> 手挤分支相同的流速逻辑排空整瓶量，再 SpawnBottles。</summary>
public static class McHandMilkingPoolSession
{
    private const float Eps = 0.001f;

    /// <returns>实际排空池单位数；0 表示未挤出。</returns>
    public static float DrainHandMilkPoolBurst(Pawn target, Pawn doer, List<string> drainScratch, HashSet<string> sessionKeys)
    {
        drainScratch ??= new List<string>();
        sessionKeys ??= new HashSet<string>();
        sessionKeys.Clear();
        var comp = target?.CompEquallyMilkable();
        if (comp == null)
            return 0f;
        float amountToTake = Mathf.Floor(comp.Fullness);
        if (amountToTake < 1f)
            return 0f;
        float totalDrained = 0f;
        int safety = 0;
        const int maxIterations = 200000;
        while (totalDrained < amountToTake - Eps && safety++ < maxIterations)
        {
            float flowPerSecond = comp.GetMilkingFlowRate(false, null);
            float ratePerTick = flowPerSecond / 60f;
            drainScratch.Clear();
            float remaining = amountToTake - totalDrained;
            float drain = Mathf.Min(ratePerTick, remaining, comp.Fullness);
            if (drain <= Eps)
                break;
            float got = comp.DrainForConsume(drain, drainScratch);
            if (got <= Eps)
                break;
            for (int i = 0; i < drainScratch.Count; i++)
                sessionKeys.Add(drainScratch[i]);
            target.LactatingHediffWithComps()?.OnGatheredLetdownByKeys(drainScratch, MilkingStimulusSource.Hand);
            target.LactatingHediffComp()?.SyncChargeFromPool();
            totalDrained += got;
        }
        if (totalDrained > 0f)
        {
            CattleConditioningUtility.NotifyPoolDrained(target, totalDrained);
            // 本路径仅用于畜化 HC 手挤；跳过 EM_* 被挤者记忆，改由 NotifyAfterHandMilking 写 MC_*，并补挤奶者/旁观。
            comp.SpawnBottlesForDrainedAmount(totalDrained, doer, null, sessionKeys, skipMilkingMoodMemories: true);
        }
        return totalDrained;
    }
}

/// <summary>HC 式社交/历史/无文化心情（与 Human Cattle 的 DoPostHandmilking 同思路，Def 为本 mod 自有）。</summary>
public static class McHandMilkingSocial
{
    /// <summary>机挤是否由畜化层接管被挤者心情（为 true 时跳过 EM_Allowed/ForcedMilking，改写 MC_MachineMilkedMemory）。</summary>
    public static bool OwnsMachineMilkingMoodLayer(Pawn milked, Building_Milking building)
    {
        if (milked == null || building == null || !milked.RaceProps.Humanlike)
            return false;
        return MilkCumSettings.cattleConditioningSystemEnabled && MilkCumSettings.cattleConditioningMachineMilkSocial;
    }

    public static void NotifyAfterHandMilking(Pawn doer, Pawn milked)
    {
        if (milked == null)
            return;
        if (doer != null && doer != milked && MilkCumDefOf.MC_Interaction_HandMilked != null)
            milked.interactions?.TryInteractWith(doer, MilkCumDefOf.MC_Interaction_HandMilked);
        if (MilkCumDefOf.MC_HandMilkedHistory != null)
        {
            Pawn doerForLog = doer ?? milked;
            Find.HistoryEventsManager.RecordEvent(new HistoryEvent(MilkCumDefOf.MC_HandMilkedHistory, milked.Named(HistoryEventArgsNames.Victim), doerForLog.Named(HistoryEventArgsNames.Doer)));
        }
        TryGainCattleMilkedFallbackMemory(milked, MilkCumDefOf.MC_HandMilkedMemory, MilkCumDefOf.MC_HandMilkedHistory);
        // 畜化轨仍写挤奶者 EM 心情与旁观（被挤者走 MC_* / Ideo）。
        MilkingMoodHelper.ApplyEmMilkerMoods(milked, doer);
        MilkingMoodHelper.TryApplyMilkingObserved(milked, doer);
    }

    /// <summary>机挤台完成一批乳池产出后的社交/历史（对齐 HC <c>DoPostMachinemilking</c>；无文化时一条记忆）。</summary>
    public static void NotifyAfterMachineMilkingIfApplicable(Pawn doer, Pawn milked, Building_Milking building, float poolUnitsSpawned)
    {
        if (poolUnitsSpawned <= 0f || building == null || milked == null || !milked.RaceProps.Humanlike)
            return;
        if (!MilkCumSettings.cattleConditioningSystemEnabled || !MilkCumSettings.cattleConditioningMachineMilkSocial)
            return;
        NotifyAfterMachineMilking(doer, milked);
    }

    public static void NotifyAfterMachineMilking(Pawn doer, Pawn milked)
    {
        if (milked == null)
            return;
        if (doer != null && doer != milked && MilkCumDefOf.MC_Interaction_MachineMilked != null)
            milked.interactions?.TryInteractWith(doer, MilkCumDefOf.MC_Interaction_MachineMilked);
        if (MilkCumDefOf.MC_MachineMilkedHistory != null)
        {
            Pawn doerForLog = doer ?? milked;
            Find.HistoryEventsManager.RecordEvent(new HistoryEvent(MilkCumDefOf.MC_MachineMilkedHistory, milked.Named(HistoryEventArgsNames.Victim), doerForLog.Named(HistoryEventArgsNames.Doer)));
        }
        TryGainCattleMilkedFallbackMemory(milked, MilkCumDefOf.MC_MachineMilkedMemory, MilkCumDefOf.MC_MachineMilkedHistory);
        MilkingMoodHelper.ApplyEmMilkerMoods(milked, doer);
        MilkingMoodHelper.TryApplyMilkingObserved(milked, doer);
    }

    /// <summary>
    /// 无 Ideo，或有 Ideo 但没有任何戒律监听该 HistoryEvent 时，写 MC_* 多阶段兜底。
    /// 有对应 PreceptComp 时交给 Ideo，避免双写。
    /// </summary>
    private static void TryGainCattleMilkedFallbackMemory(Pawn milked, ThoughtDef memoryDef, HistoryEventDef historyDef)
    {
        if (milked?.needs?.mood?.thoughts?.memories == null || memoryDef == null)
            return;
        if (IdeoAppliesSelfThoughtForHistory(milked.Ideo, historyDef))
            return;
        int stage = CattleConditioningUtility.FallbackMilkedMemoryStage(milked, memoryDef);
        var mem = ThoughtMaker.MakeThought(memoryDef, stage);
        milked.needs.mood.thoughts.memories.TryGainMemory(mem);
    }

    private static bool IdeoAppliesSelfThoughtForHistory(RimWorld.Ideo ideo, HistoryEventDef historyDef)
    {
        if (ideo == null || historyDef == null)
            return false;
        var precepts = ideo.PreceptsListForReading;
        if (precepts == null)
            return false;
        for (int i = 0; i < precepts.Count; i++)
        {
            Precept precept = precepts[i];
            var comps = precept?.def?.comps;
            if (comps == null)
                continue;
            for (int j = 0; j < comps.Count; j++)
            {
                if (comps[j] is PreceptComp_SelfTookMemoryThought self && self.eventDef == historyDef)
                    return true;
            }
        }
        return false;
    }
}
