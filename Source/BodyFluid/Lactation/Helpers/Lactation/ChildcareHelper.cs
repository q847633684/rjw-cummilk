using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Verse;
using Verse.AI;
using RimWorld;
using UnityEngine;
using RimWorld.Planet;
using BodyFluid.Core;
using static RimWorld.ChildcareUtility;
using BodyFluid.Compat;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

public static class ChildcareHelper
{
    public static bool CanBreastfeedNow(this Pawn mom, Pawn baby, out BreastfeedFailReason? reason, bool ignoreSucklerList = false)
    {
        if (!mom.CanBreastfeedEver(baby)) { reason = null; return false; }
        if (!mom.HasAnyIntactNipple()) { reason = BreastfeedFailReason.MomNotEnoughMilk; return false; }
        // 锁具权限不在此判断：哺乳/吸奶由菜单/JobGiver/`CanMomBreastfeedBabyNow` 走统一权限层。
        // 原版 JobDriver_Breastfeed 经 Breastfeed toil 内临时开锁（有钥才能扣池）。
        if (baby.IsBabyForNursing())
        {
            if (CanMomBreastfeedBabyNow(mom, baby, out reason))
            {
                if (!mom.AllowedToBreastFeed(baby, ignoreSucklerList)) { reason = BreastfeedFailReason.BabyForbiddenToMom; return false; }
                return true;
            }
            return false;
        }
        else if (!baby.IsAdult())
        {
            reason = BreastfeedFailReason.BabyTooOld;
            return false;
        }
        else if (!mom.IsLactating())
        {
            reason = BreastfeedFailReason.MomNotEnoughMilk;
            return false;
        }
        else if (mom.Comp_BodyFluidMilkable() is Comp_BodyFluidMilkable adultMilk && !adultMilk.HasSuckleSource())
        {
            reason = BreastfeedFailReason.MomNotEnoughMilk;
            return false;
        }
        if (!mom.AllowedToBreastFeed(baby, ignoreSucklerList)) { reason = BreastfeedFailReason.BabyForbiddenToMom; return false; }
        reason = null;
        return true;
    }
    public static bool SuckleFromLactatingPawn(Pawn baby, Pawn feeder, int delta = 1)
    {
        Hediff lactating = feeder?.LactatingHediff();
        HediffComp_Chargeable hediffComp_Chargeable = lactating?.TryGetComp<HediffComp_Chargeable>();
        Comp_BodyFluidMilkable milkable = feeder?.Comp_BodyFluidMilkable();
        ThingDef milkDef = feeder?.MilkDef();
        if (hediffComp_Chargeable == null || milkable == null || milkDef?.ingestible == null) return false;
        if (!baby.TryGetFoodOrEnergyNeed(out float wanted, out float maxLevel)) { return false; }
        float effectiveTime = BodyFluidSettings.breastfeedTime / BodyFluidSettings.GetRaceDrugDeltaSMultiplier(feeder);
        float capMult = Mathf.Clamp(1f + BodyFluidSettings.breastfeedCapacityFactor * (feeder.MilkAmount() - 1f), 0.5f, 2f);
        effectiveTime *= capMult;
        effectiveTime /= BodyFluid.Compat.RjwGenesCompat.OrgasmRushDrainFactor(feeder);
        if (effectiveTime <= 0f) return false;
        float toConsumeInTicks = maxLevel * ((float)delta) / effectiveTime;
        if (milkDef.ingestible.CachedNutrition <= 0)
        {
            float nonNutritionConsumed = hediffComp_Chargeable.GreedyConsume(toConsumeInTicks);
            // 进度按池单位：累计 breastfedAmount，× MilkAmount ≥ 1 时记一次完整哺乳
            milkable.breastfedAmount += nonNutritionConsumed / Mathf.Max(1f, feeder.MilkAmount());
            bool okNonNutri = nonNutritionConsumed != wanted
                && Mathf.Approximately(nonNutritionConsumed, toConsumeInTicks)
                && !Mathf.Approximately(milkable.breastfedAmount * feeder.MilkAmount(), 1f);
            if (okNonNutri && feeder != null)
                BodyFluid.RJW.RJWLustIntegration.OnSuckleFromLactatingPawn(feeder, baby);
            return okNonNutri;
        }
        float toConsume = Mathf.Min(toConsumeInTicks, wanted);
        float consumed = baby.TryConsumeBreastMilk(hediffComp_Chargeable, toConsume);
        Caravan caravan = baby.GetCaravan();
        if (caravan != null && feeder.GetCaravan() == caravan)
        {
            feeder.mindState.BreastfeedCaravan(baby, consumed / maxLevel);
        }
        Pawn_IdeoTracker ideo = baby.ideo;
        ideo?.IncreaseIdeoExposureIfBabyTick(feeder.Ideo, 1);
        // consumed 对食物需求为营养，对机械体能源需求为能源单位（×nutritionToEnergyFactor）；先折回营养再算池单位
        float nutriPer = MilkNutrition.PerPoolUnit(feeder);
        float consumedNutrition = baby.needs?.food != null
            ? consumed
            : (BodyFluidSettings.nutritionToEnergyFactor > 1E-4f ? consumed / BodyFluidSettings.nutritionToEnergyFactor : consumed);
        float poolDrained = nutriPer > 1E-6f ? consumedNutrition / nutriPer : consumedNutrition;
        milkable.breastfedAmount += poolDrained / Mathf.Max(1f, feeder.MilkAmount());
        bool ok = consumed != wanted && Mathf.Approximately(consumed, toConsume);
        if (ok && feeder != null)
            BodyFluid.RJW.RJWLustIntegration.OnSuckleFromLactatingPawn(feeder, baby);
        return ok;
    }
    /// <summary>吸奶期间 ForceWait 续期长度；须覆盖拉长后的 breastfeedTime。</summary>
    public const int SuckleForceWaitTicks = 800;
    const float MaxSuckleSeparation = 2.5f;

    internal static Toil Breastfeed(Pawn pawn, Pawn baby, Action readyForNextToil)
    {
        Toil toil = ToilMaker.MakeToil("Breastfeed");
        BodyFluid.Lactation.AccessExecutionSession gateSession = new BodyFluid.Lactation.AccessExecutionSession();
        toil.initAction = delegate
        {
            if (BodyFluid.Lactation.BodyPortResolver.IsMouthBlocked(baby, out _)
                || !BodyFluid.Lactation.AccessExecutor.TryBeginPortSession(pawn, pawn, BodyFluid.Data.UnifiedBodyPort.Breasts, gateSession))
            {
                pawn.jobs.EndCurrentJob(JobCondition.Incompletable);
                return;
            }
            if (!baby.IsBabyForNursing())
            {
                // 非婴儿：原地等，不抱、不躺婴儿姿势
                PawnUtility.ForceWait(baby, SuckleForceWaitTicks, pawn, true);
            }
            else
            {
                baby.jobs.StartJob(MakeBabySuckleJob(pawn), JobCondition.InterruptForced);
                if (baby.CarriedBy == null)
                    baby.jobs.posture = PawnPosture.LayingInBed;
            }
        };
        toil.FailOn(() => !BodyFluid.Lactation.AccessPolicy.CanUsePort(pawn, pawn, BodyFluid.Data.UnifiedBodyPort.Breasts, out _));
        toil.AddFinishAction(delegate { BodyFluid.Lactation.AccessExecutor.Restore(gateSession); });
        toil.AddBreastfeedActions(pawn, baby, readyForNextToil, pinFeeder: false);
        toil.AddFinishAction(() => BodyFluid.RJW.RJWLustIntegration.OnBreastfeedComplete(pawn, baby));
        return toil;
    }

    internal static Toil ActiveSuckle(Pawn pawn, Pawn baby, Action readyForNextToil)
    {
        Toil toil = ToilMaker.MakeToil("SuckleFrom");
        toil.initAction = delegate
        {
            PawnUtility.ForceWait(pawn, SuckleForceWaitTicks, baby, true);
        };
        toil.AddBreastfeedActions(pawn, baby, readyForNextToil, pinFeeder: true);
        toil.AddFinishAction(delegate
        {
            if (pawn.CurJobDef == JobDefOf.Wait_MaintainPosture || pawn.CurJobDef == JobDefOf.Wait)
                pawn.jobs.EndCurrentJob(JobCondition.InterruptForced);
        });
        return toil;
    }

    private static void AddBreastfeedActions(this Toil toil, Pawn pawn, Pawn baby, Action readyForNextToil, bool pinFeeder)
    {
        AddSuckleTickAction(toil, pawn, baby, readyForNextToil, pinFeeder);
        // pinFeeder=true → ActiveSuckle（别人来吸）；false → Breastfeed（自己亲喂）
        toil.AddFinishAction(BreastfeedFinishAction(pawn, baby, isActiveSuckle: pinFeeder));
        toil.WithProgressBar(TargetIndex.A, GetBreastfeedProgress(pawn, baby), false, -0.5f, false);
        toil.handlingFacing = true;
        toil.defaultCompleteMode = ToilCompleteMode.Never;
        toil.WithEffect(EffecterDefOf.Breastfeeding, TargetIndex.A);
        EffecterDef ingestEat = pawn?.MilkDef()?.ingestible?.ingestEffectEat;
        if (ingestEat != null)
            toil.WithEffect(ingestEat, TargetIndex.A);
        toil.FailOnDestroyedOrNull(TargetIndex.A);
    }

    static void AddSuckleTickAction(Toil toil, Pawn pawn, Pawn baby, Action readyForNextToil, bool pinFeeder)
    {
        int nextPrivacyCheck = 0;
        int sinceRenew = 0;
        int chestDropSessionTick = 0;
        bool sessionStarted = false;
        toil.tickIntervalAction = delegate (int interval)
        {
            if (!sessionStarted)
            {
                sessionStarted = true;
                LactationPhysiologyHelper.BeginSessionDrain(pawn.Comp_BodyFluidMilkable());
            }
            if (pawn.Destroyed || baby.Destroyed || pawn.Dead || baby.Dead)
            {
                readyForNextToil.Invoke();
                return;
            }
            // 隔空吸：双方拉开则结束
            if (pawn.Position.DistanceTo(baby.Position) > MaxSuckleSeparation)
            {
                readyForNextToil.Invoke();
                return;
            }
            // 约每 200 tick 续一次 ForceWait，覆盖拉长后的 breastfeedTime
            sinceRenew += interval;
            if (sinceRenew >= 200)
            {
                sinceRenew = 0;
                if (pinFeeder)
                    PawnUtility.ForceWait(pawn, SuckleForceWaitTicks, baby, true);
                else if (!baby.IsBabyForNursing())
                    PawnUtility.ForceWait(baby, SuckleForceWaitTicks, pawn, true);
            }

            int now = Find.TickManager.TicksGame;
            if (now >= nextPrivacyCheck)
            {
                nextPrivacyCheck = now + 60;
                PrivacyPleaseCompat.CheckMilkingPrivacy(pawn);
            }

            pawn.GainComfortFromCellIfPossible(interval);
            if (pawn.RaceProps.Humanlike)
            {
                chestDropSessionTick += interval;
                MilkingChestDropVisualHelper.TryTickSession(pawn, chestDropSessionTick);
            }
            int effInterval = Mathf.Max(1, Mathf.RoundToInt(interval * IdeoCompat.WetNurseSpeedMultiplier(pawn)));
            if (!ChildcareUtility.SuckleFromLactatingPawn(baby, pawn, effInterval))
                readyForNextToil.Invoke();
        };
    }
    static void TryExclusiveNursingBond(Pawn mother, Pawn baby)
    {
        if (mother == null || baby == null || BodyFluidDefOf.BodyFluid_ExclusiveNursingBond == null) return;
        var sucklers = mother.Comp_BodyFluidMilkable()?.allowedSucklers;
        if (sucklers == null) return;
        int alive = 0;
        bool includesBaby = false;
        for (int i = 0; i < sucklers.Count; i++)
        {
            Pawn s = sucklers[i];
            if (s == null || s.Destroyed) continue;
            alive++;
            if (s == baby) includesBaby = true;
        }
        if (!includesBaby || alive != 1) return;
        mother.needs?.mood?.thoughts?.memories?.TryGainMemory(BodyFluidDefOf.BodyFluid_ExclusiveNursingBond, baby);
        baby.needs?.mood?.thoughts?.memories?.TryGainMemory(BodyFluidDefOf.BodyFluid_ExclusiveNursingBond, mother);
    }

    private static Action BreastfeedFinishAction(Pawn pawn, Pawn baby, bool isActiveSuckle)
    {
        return delegate
        {
            var milkCompEarly = pawn?.Comp_BodyFluidMilkable();
            float amountFed = 0f;
            float completeThreshold = 1f;
            if (milkCompEarly != null)
            {
                amountFed = milkCompEarly.breastfedAmount * pawn.MilkAmount();
                // 成人吸奶碰到炎侧：疼痛+炎症；婴儿路径不记
                if ((isActiveSuckle || !baby.IsBabyForNursing())
                    && milkCompEarly.qualityPoolDrainedKeysValid
                    && milkCompEarly.qualityPoolDrainedKeys.Count > 0)
                {
                    LactationSocialHelper.NotifyInflamedSideContact(
                        pawn, milkCompEarly.qualityPoolDrainedKeys.ToList());
                }
                milkCompEarly.breastfedAmount = 0f;
                // 小胸 maxFullness<1 时：吸干整池也达不到绝对 1，改用 Min(1, maxFullness) 作为完整哺乳门槛
                completeThreshold = Mathf.Min(1f, Mathf.Max(0.001f, milkCompEarly.maxFullness));
                if (amountFed < completeThreshold - float.Epsilon)
                    LactationPhysiologyHelper.EndSessionDrain(milkCompEarly);
            }
            if (milkCompEarly != null && amountFed >= completeThreshold - float.Epsilon)
            {
                // ActiveSuckle + 不在吸奶名单 = 持钥强行；勿与亲喂/紧急奶妈路径混用
                bool forcedSuckle = isActiveSuckle
                    && pawn.RaceProps.Humanlike
                    && baby != null
                    && !MilkPermissionExtensions.IsAllowedSuckler(pawn, baby);
                if (forcedSuckle)
                {
                    if (BodyFluidDefOf.BodyFluid_ForcedMilking != null)
                        pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(BodyFluidDefOf.BodyFluid_ForcedMilking);
                }
                else
                {
                    baby.needs?.mood?.thoughts.memories.TryGainMemory(ThoughtDefOf.BreastfedMe, pawn, null);
                    pawn.needs?.mood?.thoughts.memories.TryGainMemory(ThoughtDefOf.BreastfedBaby, baby, null);
                    if (BodyFluidDefOf.BodyFluid_NursedBy != null)
                        baby.needs?.mood?.thoughts.memories.TryGainMemory(BodyFluidDefOf.BodyFluid_NursedBy, pawn, null);
                    if (BodyFluidDefOf.BodyFluid_NursedSomeone != null)
                        pawn.needs?.mood?.thoughts.memories.TryGainMemory(BodyFluidDefOf.BodyFluid_NursedSomeone, baby, null);
                    IdeoCompat.NotifyConsensualNursing(pawn, baby);
                    TryExclusiveNursingBond(pawn, baby);
                    BodyFluid.Compat.AciLactationCompat.NotifyBloodKinBreastfeed(pawn, baby);
                }
                SexperienceCompat.LearnFromMilking(pawn, 25f);
                // 成人主动吸奶完成时才可能触发伴侣嫉妒（婴儿亲喂不算；判空与 IsAdult 在内部）
                EcoSocialHelper.NotifyPartnerJealousy(baby, pawn);
                var milkComp = pawn.Comp_BodyFluidMilkable();
                // 与挤奶盖章同口径：优先用吸奶 Drain 写入的 lastSuckleMilkQuality（已含病对封顶）
                if (BodyFluidSettings.enableMilkQuality)
                {
                    float q = milkComp?.lastSuckleMilkQuality ?? -1f;
                    if (q < 0f)
                    {
                        q = pawn.LactatingHediffComp()?.GetMilkQuality() ?? 1f;
                        // 无 Drain 记录时：母体有乳腺炎则按病对封顶（保守）
                        if (MilkQualityHelper.MotherHasMastiticPair(pawn))
                            q = Mathf.Min(q, MilkQualityHelper.MastitisDrainQualityCap);
                    }
                    MilkQualityHelper.ApplyIngestThoughts(baby, q);
                    if (milkComp != null) milkComp.lastSuckleMilkQuality = -1f;
                }
                if (milkComp != null && LactationPhysiologyHelper.IsInColostrumPeriod(milkComp))
                    LactationPhysiologyHelper.TryGiveColostrumImmunity(baby, true);
                // 完整哺乳：抬 S；按已有效排空维持回乳储备；刷新未挤计时
                if (milkComp != null)
                {
                    pawn.LactatingHediffWithComps()?.OnGathered();
                    pawn.LactatingHediffComp()?.NotifyCompleteNursingSession();
                    LactationPhysiologyHelper.ApplyNursingOxytocin(pawn);
                    LactationPhysiologyHelper.NotifyGatherIntensity(milkComp, MilkingIntensityMode.Normal, 1f);
                    LactationPhysiologyHelper.EndSessionDrain(milkComp);
                    milkComp.MarkGatheredNow();
                }
                LactationSocialHelper.NotifyBreastfeedAmbience(pawn);
                LactationSocialHelper.RecordNursingBond(pawn, baby);
                LactationSocialHelper.NotifyMilkConsumed(baby, pawn);
                // 人奶供给戒律：哺乳也算向他人提供人奶
                IdeoCompat.NotifyMilkProvided(baby, pawn);
                LactationSocialHelper.TryMomTeaChatOnActivity(pawn);
                BodyFluid.Lactation.GameComponent_MilkFlavorMemory.Get()?.RecordNonBioNurse(pawn, baby);
                LactationSocialHelper.EvaluateKinshipFluidEthics(pawn, baby, LactationSocialHelper.FluidEthicsAction.DirectSuckle);
                LactationSocialHelper.NotifyDairyWetNurseEthics(pawn, baby);
                ThingDef milkDef = pawn.MilkDef();
                if (milkDef?.ingestible?.outcomeDoers != null)
                {
                    foreach (IngestionOutcomeDoer ingestionOutcomeDoer in milkDef.ingestible.outcomeDoers)
                    {
                        ingestionOutcomeDoer.DoIngestionOutcome(baby, ThingMaker.MakeThing(milkDef), Mathf.CeilToInt(amountFed));
                    }
                }
                if (milkDef?.defName == "BodyFluid_HighmateNectarMilk")
                {
                    ThoughtDef nectarThought = DefDatabase<ThoughtDef>.GetNamedSilentFail("BodyFluid_HighmateNectarThought");
                    if (nectarThought != null)
                        baby.needs?.mood?.thoughts?.memories?.TryGainMemory(nectarThought);
                }
            }
            if (baby.CurJobDef == JobDefOf.BabySuckle)
            {
                baby.jobs.EndCurrentJob(JobCondition.Succeeded);
            }
            // 非婴儿被喂时走 ForceWait；结束后须解开，避免原地罚站
            else if (!baby.IsBabyForNursing()
                && (baby.CurJobDef == JobDefOf.Wait_MaintainPosture || baby.CurJobDef == JobDefOf.Wait))
            {
                baby.jobs.EndCurrentJob(JobCondition.InterruptForced);
            }
            if (pawn.Downed && pawn.carryTracker.CarriedThing != null)
            {
                pawn.carryTracker.TryDropCarriedThing(pawn.Position, ThingPlaceMode.Near, out Thing thing, null);
            }
        };
    }
    private static Func<float> GetBreastfeedProgress(Pawn pawn, Pawn baby)
    {
        if ((pawn?.MilkDef()?.ingestible?.CachedNutrition ?? 0f) > 0f)
        {
            return () => baby?.needs?.food?.CurLevelPercentage ?? baby?.needs?.energy?.CurLevelPercentage ?? 0f;
        }
        return () =>
        {
            var milkComp = pawn?.Comp_BodyFluidMilkable();
            return milkComp != null ? milkComp.breastfedAmount / (1f / Mathf.Max(0.001f, pawn.MilkAmount())) : 0f;
        };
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
}
