using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Verse;
using Verse.AI;
using RimWorld;
using UnityEngine;
using RimWorld.Planet;
using MilkCum.CattleConditioning.Ideo;
using MilkCum.Core;
using MilkCum.Core.Settings;
using MilkCum.Fluids.Lactation.Hediffs;
using MilkCum.Integration.DubsBadHygiene;
using static RimWorld.ChildcareUtility;

namespace MilkCum.Fluids.Lactation.Helpers;

public static class ChildcareHelper
{
    public static bool CanBreastfeedNow(this Pawn mom, Pawn baby, out BreastfeedFailReason? reason)
    {
        if (!mom.CanBreastfeedEver(baby)) { reason = null; return false; }
        if (!baby.IsAdult())
        {
            if (CanMomBreastfeedBabyNow(mom, baby, out reason))
            {
                if (!mom.AllowedToBreastFeed(baby)) { reason = BreastfeedFailReason.BabyForbiddenToMom; return false; }
                return true;
            }
            return false;
        }
        else if (!mom.IsLactating())
        {
            reason = BreastfeedFailReason.MomNotEnoughMilk;
            return false;
        }
        if (!mom.AllowedToBreastFeed(baby)) { reason = BreastfeedFailReason.BabyForbiddenToMom; return false; }
        reason = null;
        return true;
    }
    public static bool SuckleFromLactatingPawn(Pawn baby, Pawn feeder, int delta = 1)
    {
        if (!baby.TryGetFoodOrEnergyNeed(out float wanted, out float maxLevel)) { return false; }

        var comp = feeder.CompEquallyMilkable();
        var lactatingHediff = feeder.LactatingHediffWithComps();
        var lactatingComp = lactatingHediff?.TryGetComp<HediffComp_EqualMilkingLactating>();

        if (comp == null || lactatingComp == null)
            return false;

        // 吸奶流速：按「被吸的那一侧」的满度与容量算挤出乳压（GetMilkingFlowRateForSingleSide），避免未吸的一侧影响吸奶时间
        float flowPerSecond = comp.GetMilkingFlowRateForSingleSide();
        float ratePerTick = flowPerSecond / 60f * (float)delta;

        // 池体积与营养分离：抽走 pool 单位，消费者获得 pool × 营养密度 × 品质因子（病奶更稀、初乳更浓）
        float milkQuality = comp.CurrentMilkQuality();
        float toDrainPool = Mathf.Min(ratePerTick, comp.Fullness);
        if (baby.needs?.food != null)
            toDrainPool = Mathf.Min(toDrainPool, MilkNutritionEconomy.NutritionToPoolVolume(wanted, milkQuality));
        else if (baby.needs?.energy != null)
            toDrainPool = Mathf.Min(toDrainPool, MilkNutritionEconomy.NutritionToPoolVolume(wanted * MilkCumSettings.nutritionToEnergyFactor, milkQuality));

        var drainedKeys = new List<string>();
        float actualDrained = comp.DrainForConsume(toDrainPool, drainedKeys, singleSideOnly: true);
        lactatingHediff.OnGatheredLetdownByKeys(drainedKeys, MilkingStimulusSource.Baby);
        lactatingComp.SyncChargeFromPool();

        comp.breastfedAmount += actualDrained;

        float nutritionEquivalent = MilkNutritionEconomy.PoolVolumeToNutrition(actualDrained, milkQuality);
        if (actualDrained > 0f)
            MilkCumSettings.PoolTickLog($"吸奶 {feeder.Name} -> {baby.Name} 池-{actualDrained:F4} 营养+{nutritionEquivalent:F4}");
        if (baby.needs.food != null)
        {
            baby.needs.food.CurLevel = Mathf.Min(baby.needs.food.CurLevel + nutritionEquivalent, baby.needs.food.MaxLevel);
        }
        else if (baby.needs.energy != null)
        {
            baby.needs.energy.CurLevel = Mathf.Min(baby.needs.energy.CurLevel + nutritionEquivalent / MilkCumSettings.nutritionToEnergyFactor, baby.needs.energy.MaxLevel);
        }

        DubsBadHygieneIntegration.SatisfyThirst(baby, actualDrained);

        // 畜化开启时：吸奶成功则挂/刷新未断奶（对齐 HC Suckle Postfix）
        if (actualDrained > 0f && MilkCumSettings.cattleConditioningSystemEnabled && MilkCumDefOf.Unweaned != null && baby.health != null)
        {
            Hediff uw = baby.health.GetOrAddHediff(MilkCumDefOf.Unweaned);
            if (uw != null)
                uw.Severity = 1f;
        }

        Caravan caravan = baby.GetCaravan();
        if (caravan != null && feeder.GetCaravan() == caravan)
            feeder.mindState.BreastfeedCaravan(baby, nutritionEquivalent / maxLevel);
        baby.ideo?.IncreaseIdeoExposureIfBabyTick(feeder.Ideo, 1);

        bool stillWant = (baby.needs.food != null ? baby.needs.food.CurLevel < maxLevel - 0.01f : (baby.needs.energy?.CurLevel ?? 0f) < maxLevel - 0.01f) && comp.Fullness > 0f;
        return stillWant;
    }

    /// <summary>
    /// 性交过程中吸奶：可在饱食时微量扣池（刺激/喷乳），营养仍按空位封顶；
    /// <b>不</b>累加 <c>breastfedAmount</c>（避免污染下次哺乳结算）；Lust 由调用方显式通知。
    /// </summary>
    public static bool TrySuckleDuringSex(Pawn suckler, Pawn feeder, int delta, float amountScale)
    {
        if (suckler == null || feeder == null || delta <= 0) return false;
        if (!suckler.TryGetFoodOrEnergyNeed(out float wanted, out float maxLevel)) return false;

        var comp = feeder.CompEquallyMilkable();
        var lactatingHediff = feeder.LactatingHediffWithComps();
        var lactatingComp = lactatingHediff?.TryGetComp<HediffComp_EqualMilkingLactating>();
        if (comp == null || lactatingComp == null) return false;

        float scale = Mathf.Clamp(amountScale, 0.05f, 1f);
        float flowPerSecond = comp.GetMilkingFlowRateForSingleSide();
        float ratePerTick = flowPerSecond / 60f * delta * scale;

        float milkQuality = comp.CurrentMilkQuality();
        float toDrainPool = Mathf.Min(ratePerTick, comp.Fullness);
        if (toDrainPool <= PoolModelConstants.Epsilon) return false;

        if (wanted > PoolModelConstants.Epsilon)
        {
            if (suckler.needs?.food != null)
                toDrainPool = Mathf.Min(toDrainPool, MilkNutritionEconomy.NutritionToPoolVolume(wanted, milkQuality));
            else if (suckler.needs?.energy != null)
                toDrainPool = Mathf.Min(toDrainPool, MilkNutritionEconomy.NutritionToPoolVolume(wanted * MilkCumSettings.nutritionToEnergyFactor, milkQuality));
        }
        else
            toDrainPool = Mathf.Min(toDrainPool, ratePerTick * 0.35f);

        if (toDrainPool <= PoolModelConstants.Epsilon) return false;

        var drainedKeys = new List<string>();
        float actualDrained = comp.DrainForConsume(toDrainPool, drainedKeys, singleSideOnly: true);
        if (actualDrained <= PoolModelConstants.Epsilon) return false;

        lactatingHediff.OnGatheredLetdownByKeys(drainedKeys, MilkingStimulusSource.Baby);
        lactatingComp.SyncChargeFromPool();

        float nutritionEquivalent = MilkNutritionEconomy.PoolVolumeToNutrition(actualDrained, milkQuality);
        if (suckler.needs.food != null)
            suckler.needs.food.CurLevel = Mathf.Min(suckler.needs.food.CurLevel + nutritionEquivalent, suckler.needs.food.MaxLevel);
        else if (suckler.needs.energy != null)
            suckler.needs.energy.CurLevel = Mathf.Min(
                suckler.needs.energy.CurLevel + nutritionEquivalent / MilkCumSettings.nutritionToEnergyFactor,
                suckler.needs.energy.MaxLevel);

        DubsBadHygieneIntegration.SatisfyThirst(suckler, actualDrained);
        MilkCumSettings.PoolTickLog($"性交吸奶 {feeder.Name} -> {suckler.Name} 池-{actualDrained:F4}");
        return true;
    }

    internal static Toil Breastfeed(Pawn pawn, Pawn baby, Action readyForNextToil)
    {
        Toil toil = ToilMaker.MakeToil("Breastfeed");
        toil.initAction = delegate
        {
            baby.jobs.StartJob(MakeBabySuckleJob(pawn), JobCondition.InterruptForced);
            if (baby.CarriedBy == null)
            {
                baby.jobs.posture = PawnPosture.LayingInBed;
            }
        };
        toil.AddBreastfeedActions(pawn, baby, readyForNextToil);
        return toil;
    }
    internal static Toil ActiveSuckle(Pawn pawn, Pawn baby, Action readyForNextToil)
    {
        Toil toil = ToilMaker.MakeToil("SuckleFrom");
        toil.initAction = delegate
        {
            PawnUtility.ForceWait(pawn, 400, baby, true);
        };
        toil.AddBreastfeedActions(pawn, baby, readyForNextToil);
        toil.AddFinishAction(delegate
        {
            if (pawn.CurJobDef == JobDefOf.Wait_MaintainPosture)
            {
                pawn.jobs.EndCurrentJob(JobCondition.InterruptForced);
            }
        });
        return toil;
    }
    private static void AddBreastfeedActions(this Toil toil, Pawn pawn, Pawn baby, Action readyForNextToil)
    {
        List<Apparel> temporarilyRemovedApparel = null;
        toil.AddPreInitAction(delegate
        {
            temporarilyRemovedApparel = TryTemporarilyUnequipOuterwearForBreastfeed(pawn);
        });
        toil.AddSuckleTickAction(pawn, baby, readyForNextToil);
        toil.AddFinishAction(BreastfeedFinishAction(pawn, baby));
        toil.AddFinishAction(delegate
        {
            TryReequipTemporarilyRemovedApparel(pawn, temporarilyRemovedApparel);
        });
        toil.WithProgressBar(TargetIndex.A, GetBreastfeedProgress(pawn, baby), false, -0.5f, false);
        toil.handlingFacing = true;
        toil.defaultCompleteMode = ToilCompleteMode.Never;
        toil.WithEffect(EffecterDefOf.Breastfeeding, TargetIndex.A);
        toil.WithEffect(pawn.MilkDef().ingestible.ingestEffectEat, TargetIndex.A);
        toil.FailOnDestroyedOrNull(TargetIndex.A);
    }
    private static Action BreastfeedFinishAction(Pawn pawn, Pawn baby)
    {
        return delegate
        {
            var comp = pawn.CompEquallyMilkable();
            // ????? Drain?breastfedAmount ?????1 ? = 1 ???amountFed ?????
            float amountFed = comp?.breastfedAmount ?? 0f;
            if (comp != null)
                comp.breastfedAmount = 0f;
            // 一次吸奶增加 5 天泌乳时间
            if (amountFed > 0f)
            {
                var lactatingComp = pawn.LactatingHediffWithComps()?.TryGetComp<HediffComp_EqualMilkingLactating>();
                lactatingComp?.AddRemainingDays(5f);
            }
            if (amountFed >= 1f - float.Epsilon)
            {
                baby.needs?.mood?.thoughts.memories.TryGainMemory(ThoughtDefOf.BreastfedMe, pawn, null);
                pawn.needs?.mood?.thoughts.memories.TryGainMemory(ThoughtDefOf.BreastfedBaby, baby, null);
                // 3.1 哺乳关系/记忆：吸满约 1 瓶后给双方 EM_NursedBy / EM_NursedSomeone 记忆，用于社交与关系
                if (MilkCumDefOf.EM_NursedBy != null)
                    baby.needs?.mood?.thoughts.memories.TryGainMemory(MilkCumDefOf.EM_NursedBy, pawn, null);
                if (MilkCumDefOf.EM_NursedSomeone != null)
                    pawn.needs?.mood?.thoughts.memories.TryGainMemory(MilkCumDefOf.EM_NursedSomeone, baby, null);
                // 非名单且非湿妈 → 记紧急冷却（ADR-009）
                if (!MilkPermissionExtensions.IsAllowedBreastfeed(pawn, baby)
                    && !EmergencyNursingHelper.AllowsWetNurse(pawn, baby))
                    EmergencyNursingHelper.NotifyEmergencyNursingSucceeded(baby);
                NursingPrivacyHelper.TryApplyAfterBreastfeed(pawn, baby);
                McHumanMilkIngestHistory.TryNotifyBreastfed(baby, pawn);
                McHumanMilkProvisionHistory.TryNotify(pawn, baby);
                McHumanMilkNursingHistory.TryNotifyAfterBreastfeed(baby, pawn);
                McIdeologyHumanMilkNeedUtility.TrySatisfyHumanMilkProductNeed(baby);
                McIdeologyHumanMilkNeedUtility.TrySatisfyNursingComfortNeed(baby);
                ThingDef milkDef = pawn.MilkDef();
                if (milkDef.ingestible.outcomeDoers != null)
                {
                    foreach (IngestionOutcomeDoer ingestionOutcomeDoer in milkDef.ingestible.outcomeDoers)
                    {
                        ingestionOutcomeDoer.DoIngestionOutcome(baby, ThingMaker.MakeThing(milkDef), Mathf.CeilToInt(amountFed));
                    }
                }
            }
            if (baby.CurJobDef == JobDefOf.BabySuckle)
            {
                baby.jobs.EndCurrentJob(JobCondition.Succeeded);
            }
            if (pawn.Downed && pawn.carryTracker.CarriedThing != null)
            {
                pawn.carryTracker.TryDropCarriedThing(pawn.Position, ThingPlaceMode.Near, out Thing thing, null);
            }
        };
    }
    private static Func<float> GetBreastfeedProgress(Pawn pawn, Pawn baby)
    {
        if (pawn.MilkDef().ingestible.CachedNutrition > 0)
        {
            return () => baby.needs?.food?.CurLevelPercentage ?? baby.needs.energy.CurLevelPercentage;
        }
        // 无 CachedNutrition 时用 breastfedAmount 表示进度（或池满度）
        return () => pawn.CompEquallyMilkable()?.breastfedAmount ?? 0f;
    }
    internal static bool IsMomsFault(this BreastfeedFailReason? reason)
    {
        if (reason == null) { return false; }
        return reason.Value switch
        {
            BreastfeedFailReason.MomNotEnoughMilk or
            BreastfeedFailReason.MomInMentalState or
            BreastfeedFailReason.MomBeingCarried or
            BreastfeedFailReason.MomNotLactating or
            BreastfeedFailReason.MomNotOnMap or
            BreastfeedFailReason.MomDead or
            BreastfeedFailReason.MomInIncompatibleFactionToHauler => true,
            _ => false,
        };
    }

    /// <summary>哺乳时临时脱下外层衣物（外套、盔甲、头盔），结束后恢复；失败时静默回退，不影响哺乳流程。</summary>
    private static List<Apparel> TryTemporarilyUnequipOuterwearForBreastfeed(Pawn pawn)
    {
        var removed = new List<Apparel>();
        if (pawn?.apparel == null || pawn.inventory?.innerContainer == null) return removed;
        try
        {
            var worn = pawn.apparel.WornApparel != null ? new List<Apparel>(pawn.apparel.WornApparel) : null;
            if (worn == null || worn.Count == 0) return removed;
            foreach (var apparel in worn)
            {
                if (apparel?.def?.apparel?.layers == null) continue;
                bool isOuterOrHelmet = apparel.def.apparel.layers.Contains(ApparelLayerDefOf.Shell)
                    || apparel.def.apparel.layers.Contains(ApparelLayerDefOf.Overhead);
                if (!isOuterOrHelmet) continue;
                pawn.apparel.Remove(apparel);
                pawn.inventory.innerContainer.TryAdd(apparel);
                removed.Add(apparel);
            }
        }
        catch (Exception ex)
        {
            Log.Warning($"[MilkCum] TryTemporarilyUnequipOuterwearForBreastfeed: {ex.Message}");
        }
        return removed;
    }

    private static void TryReequipTemporarilyRemovedApparel(Pawn pawn, List<Apparel> removed)
    {
        if (pawn?.apparel == null || pawn.inventory?.innerContainer == null || removed == null || removed.Count == 0) return;
        try
        {
            for (int i = removed.Count - 1; i >= 0; i--)
            {
                var apparel = removed[i];
                if (apparel == null || apparel.Destroyed) continue;
                if (!pawn.inventory.innerContainer.Contains(apparel)) continue;
                if (!pawn.apparel.CanWearWithoutDroppingAnything(apparel.def)) continue;
                pawn.inventory.innerContainer.Remove(apparel);
                pawn.apparel.Wear(apparel);
            }
        }
        catch (Exception ex)
        {
            Log.Warning($"[MilkCum] TryReequipTemporarilyRemovedApparel: {ex.Message}");
        }
    }
}
