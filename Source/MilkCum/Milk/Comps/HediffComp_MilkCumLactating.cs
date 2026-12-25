using MilkCum.Compat;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Data;
using MilkCum.Milk.Helpers;
using MilkCum.Milk.World;
using RimWorld;
using Verse;
using UnityEngine;
using System;
using System.Text;
using System.Collections.Generic;
using System.Linq;
using rjw;

namespace MilkCum.Milk.Comps;

public partial class HediffComp_MilkCumLactating : HediffComp_Lactating
{
    static readonly List<BreastPoolEntry> LactatingPoolScratch = new(8);

    static IReadOnlyList<BreastPoolEntry> PoolEntriesFor(Pawn pawn)
    {
        if (pawn == null) return null;
        pawn.GetBreastPoolEntries(LactatingPoolScratch);
        return LactatingPoolScratch;
    }

    /// <summary>四层模型：喷乳反射 R∈[0,1]，按「哪对乳房的哪一侧」分别存储（key 与 breastFullness 一致，如 HumanBreast_L）。挤奶/吸奶某侧仅提升该侧 R。</summary>
    private Dictionary<string, float> letdownReflexByKey;
    /// <summary>四层模型：炎症负荷 I≥0。每 60 tick 离散更新；I>I_crit 触发乳腺炎。</summary>
    private float currentInflammation;
    /// <summary>当前炎症 I，供风险提示与治疗。</summary>
    public float CurrentInflammation => Mathf.Max(0f, currentInflammation);

    /// <summary>治疗/药物：降低炎症。</summary>
    public void ReduceInflammation(float amount)
    {
        if (amount <= 0f) return;
        currentInflammation = Mathf.Max(0f, currentInflammation - amount);
    }

    /// <summary>挤奶台模式对炎症的脉冲；enableInflammationModel 关则忽略。</summary>
    public void AddInflammationPulse(float delta)
    {
        if (!MilkCumSettings.enableInflammationModel || Mathf.Abs(delta) < 1E-6f) return;
        currentInflammation = Mathf.Max(0f, currentInflammation + delta);
    }
    /// <summary>吸吮刺激度 S∈[0,1]：勤吸/泵开着抬高，衰减约 12h 半衰期；参与喷乳和显示。</summary>
    private float suckStimulusLevel;
    public float SuckStimulusLevel => Mathf.Clamp01(suckStimulusLevel);
    /// <summary>耐受动态：有效耐受 E∈[0,1]，dE/dt = μ·Severity − ν·E；用于 E_tol 计算。</summary>
    private float effectiveToleranceE;
    /// <summary>药物诱发泌乳累计 tick（不因补药重置 ageTicks）；供长期药物泌乳心情。</summary>
    private int drugLactationAccumulatedTicks;
    /// <summary>上次判定时是否为永久泌乳，用于从非永久变为永久时 SetDirty 刷新阶段名。</summary>
    private bool cachedWasPermanentLactation;
    /// <summary>最近一次 TryMergeWith 并入的 other.Severity。</summary>
    float lastMergedDrugSeverity;
    /// <summary>是否有尚未被 Postfix 消费的合并记录（仅吞服 Lactating 窗口内可置位）。</summary>
    bool pendingDrugMerge;

    CompMilkCumMilkable cachedMilkable;
    public CompMilkCumMilkable CompMilkCumMilkable
    {
        get
        {
            if (cachedMilkable == null || cachedMilkable.parent != Pawn)
                cachedMilkable = Pawn.CompMilkCumMilkable();
            return cachedMilkable;
        }
    }
    public HediffWithComps_MilkCumLactating Parent => this.parent as HediffWithComps_MilkCumLactating;

    /// <summary>停止有效排空后还剩的回乳储备天数。只读，不初始化储备。显示前先调用 EnsureReserveInitialized。</summary>
    public float RemainingDays => Mathf.Max(0f, weaningReserveDays);

    /// <summary>累加吸吮刺激度 S（挤奶/吸奶/便携泵）。</summary>
    public void NotifySuckStimulus(float amount)
    {
        if (amount <= 0f) return;
        suckStimulusLevel = Mathf.Clamp01(suckStimulusLevel + amount);
    }

    /// <summary>当前产量档，等于 Lactating Severity。</summary>
    public float CurrentLactationAmount => parent?.Severity ?? 0f;

    /// <summary>相对标准催乳素单剂（0.5 severity）的等效剂数；表格列与悬停共用。</summary>
    public float EquivalentDrugDoses
    {
        get
        {
            float severity = parent?.Severity ?? 0f;
            if (severity <= 0f) return 0f;
            return severity / 0.5f;
        }
    }

    /// <summary>是否为永久泌乳（基因或动物设置）：U 不下降；括号阶段名与悬停「剩余时间」均据此显示「永久」。</summary>
    public bool IsPermanentLactation =>
        Pawn != null && (Pawn.genes?.HasActiveGene(MilkCumDefOf.MilkCum_Permanent_Lactation) == true
        || (MilkCumSettings.femaleAnimalAdultAlwaysLactating && Pawn.IsAdultFemaleAnimalOfColony()));

    public override void CompExposeData()
    {
        base.CompExposeData();
        ExposeHormoneData();
        Scribe_Collections.Look(ref letdownReflexByKey, "MilkCum.LetdownReflexByKey", LookMode.Value, LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            letdownReflexByKey ??= new Dictionary<string, float>();
            var keys = new List<string>(letdownReflexByKey.Keys);
            for (int i = 0; i < keys.Count; i++)
            {
                string key = keys[i];
                if (string.IsNullOrEmpty(key))
                    letdownReflexByKey.Remove(key);
                else
                    letdownReflexByKey[key] = Mathf.Clamp01(letdownReflexByKey[key]);
            }
        }
        Scribe_Values.Look(ref currentInflammation, "MilkCum.Inflammation", 0f);
        Scribe_Values.Look(ref effectiveToleranceE, "MilkCum.EffectiveToleranceE", 0f);
        Scribe_Values.Look(ref drugLactationAccumulatedTicks, "MilkCum.DrugLactationAccumulatedTicks", 0);
        Scribe_Values.Look(ref suckStimulusLevel, "MilkCum.SuckStimulusLevel", 0f);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            currentInflammation = Mathf.Max(0f, currentInflammation);
            effectiveToleranceE = Mathf.Clamp01(effectiveToleranceE);
            drugLactationAccumulatedTicks = Mathf.Max(0, drugLactationAccumulatedTicks);
            suckStimulusLevel = Mathf.Clamp01(suckStimulusLevel);
        }
    }

    /// <summary>Lactating 被任意方式移除时同步清空双池与缓存（原全局 RemoveHediff 补丁的原生化）。</summary>
    public override void CompPostPostRemoved()
    {
        Pawn p = Pawn;
        if (p == null) return;
        p.CompMilkCumMilkable()?.ClearPools();
        LactatingStateCache.ClearLactatingStateCache(p);
    }

    /// <summary>耐受动态：dE/dt = μ·Severity − ν·E。Δt 单位：游戏日。</summary>
    public void UpdateToleranceDynamic(float severity, float deltaTDays)
    {
        if (!MilkCumSettings.enableToleranceDynamic || deltaTDays <= 0f) return;
        float mu = Mathf.Max(0f, MilkCumSettings.toleranceDynamicMu);
        float nu = Mathf.Max(0.001f, MilkCumSettings.toleranceDynamicNu);
        float dE = (mu * severity - nu * effectiveToleranceE) * deltaTDays;
        effectiveToleranceE = Mathf.Clamp01(effectiveToleranceE + dE);
    }

    /// <summary>耐受动态：当前 E，供 GetProlactinToleranceFactor 使用。</summary>
    public float GetEffectiveToleranceE() => Mathf.Clamp01(effectiveToleranceE);

    /// <summary>四层模型：炎症 I 离散更新。dI/dt = α·P²·clogScale·FullGate + β·Injury + γ·BadHygiene − ρ·I；Δt 单位：小时。
    /// FullGate：连续满池达 LongFullTicksThreshold 后才计入压力项；全免疫乳腺炎时压力项为 0；clogScale 为容量加权堵塞倍率（ImmuneToClog→0）。见 记忆库/逻辑.md 12.8。</summary>
    public void UpdateInflammation(float P, float deltaTHours, int ticksFullPool = 0)
    {
        if (!MilkCumSettings.enableInflammationModel || deltaTHours <= 0f) return;
        float alpha = Mathf.Max(0f, MilkCumSettings.inflammationAlpha);
        float beta = Mathf.Max(0f, MilkCumSettings.inflammationBeta);
        float gamma = Mathf.Max(0f, MilkCumSettings.inflammationGamma);
        float rho = Mathf.Max(0.001f, MilkCumSettings.inflammationRho);
        float injury = CompMilkCumMilkable != null && CompMilkCumMilkable.HasTorsoOrBreastInjury(Pawn) ? 1f : 0f;
        float badHygiene = Pawn != null ? DubsBadHygieneCompat.GetHygieneRiskFactorForMastitis(Pawn) : 0f;
        var poolEntries = PoolEntriesFor(Pawn);
        bool mastitisOk = MilkCum.RJW.RJWBreastTypeProfile.AggregateAnyMastitisSusceptible(poolEntries);
        // 满池压力：池满一段时间未挤才开闸；全免疫乳腺炎则跳过；堵塞按侧满度与该侧倍率计入（ImmuneToClog→0）
        float pressureTerm = 0f;
        if (mastitisOk && ticksFullPool >= MilkRiskTipHelper.LongFullTicksThreshold)
        {
            var milk = Pawn?.CompMilkCumMilkable();
            float clogPressure = milk != null
                ? MilkCum.RJW.RJWBreastTypeProfile.AggregateClogPressure(poolEntries, milk.GetFullnessForKey, milk.GetAdaptationCapacityMultiplier())
                : P * P * MilkCum.RJW.RJWBreastTypeProfile.AggregateClogGainMult(poolEntries);
            if (milk != null && milk.InPostDrugWithdrawalWindow)
                clogPressure *= 1.35f; // 停药大池：满池压力更易推堵塞
            pressureTerm = alpha * clogPressure;
        }
        float mastitisRiskMult = MilkCum.RJW.RJWBreastTypeProfile.AggregateMastitisRiskMult(poolEntries);
        float dI = ((pressureTerm + gamma * badHygiene) * mastitisRiskMult + beta * injury - rho * currentInflammation) * deltaTHours;
        currentInflammation = Mathf.Max(0f, currentInflammation + dI);
    }

    /// <summary>有效炎症临界 I_crit（含奶质量保护与易感基因）；悬停风险与触发共用。见 记忆库/逻辑.md §12。</summary>
    public float GetEffectiveInflammationCrit()
    {
        float crit = Mathf.Max(0.01f, MilkCumSettings.inflammationCrit);
        if (MilkCumSettings.enableMilkQuality)
            crit *= 1f + MilkCumSettings.milkQualityProtectionFactor * GetMilkQuality();
        if (Pawn != null)
            crit *= Mathf.Max(0.01f, Pawn.GetMastitisMtbGeneMultiplier());
        return crit;
    }

    /// <summary>四层模型：若 I>I_crit 且允许乳腺炎，则挂 MilkCum_Mastitis（与现有 MTB 判定并存）。启用质量时有效 I_crit 随 MilkQuality 提高。</summary>
    public void TryTriggerMastitisFromInflammation()
    {
        if (!MilkCumSettings.enableInflammationModel || !MilkCumSettings.allowMastitis) return;
        if (MilkCumDefOf.MilkCum_Mastitis == null || Pawn == null || !Pawn.RaceProps.Humanlike || !Pawn.IsLactating()) return;
        if (!MilkCum.RJW.RJWBreastTypeProfile.AggregateAnyMastitisSusceptible(PoolEntriesFor(Pawn))) return;
        float crit = GetEffectiveInflammationCrit();
        if (currentInflammation < crit) return;
        var milk = Pawn.CompMilkCumMilkable();
        if (milk == null || !milk.TryPickMastitisTarget(out BodyPartRecord targetPart, out string sideKey)) return;
        if (string.IsNullOrEmpty(sideKey)) return;
        milk.ApplyMastitisHit(targetPart, sideKey, 0.1f);
        currentInflammation = Mathf.Max(0f, currentInflammation - crit * 0.5f);
    }

    /// <summary>四层模型（阶段3.3）：MilkQuality = f(Hunger, I) ∈ [0,1]，再加饮食/作息/应激轻量修正。见 记忆库/逻辑.md §12.14。</summary>
    public float GetMilkQuality()
    {
        if (!MilkCumSettings.enableMilkQuality || Pawn == null) return 1f;
        float hunger = Pawn.needs?.food != null ? Mathf.Clamp01(Pawn.needs.food.CurLevel) : 1f;
        float w = Mathf.Clamp(MilkCumSettings.milkQualityInflammationWeight, 0f, 2f);
        float fromInflammation = Mathf.Clamp01(1f - w * currentInflammation);
        float q = hunger * fromInflammation;
        q += LactationPhysiologyHelper.GetQualityOffset(Pawn);
        var milk = CompMilkCumMilkable;
        if (milk != null && milk.combatStress > 0.3f)
            q -= 0.08f * Mathf.Clamp01(milk.combatStress);
        // 劣质（含乳腺炎封顶）不被初乳保底抬成优质
        if (milk != null && LactationPhysiologyHelper.IsInColostrumPeriod(milk)
            && !MilkQualityHelper.IsPoor(q))
            q = Mathf.Max(q, LactationPhysiologyHelper.ColostrumQualityFloor);
        q = Mathf.Clamp01(q);
        var entries = PoolEntriesFor(Pawn);
        float floor = MilkCum.RJW.RJWBreastTypeProfile.AggregateMinQualityFloor(entries);
        float cap = MilkCum.RJW.RJWBreastTypeProfile.AggregateMaxQualityCap(entries);
        if (cap < floor) cap = floor;
        return Mathf.Clamp(q, floor, cap);
    }

    /// <summary>归一化基础值 = 总容量（规格：基础值 = 总容量），当前实现为 1。</summary>
    public static float GetBaseValueNormalized(Pawn pawn = null) => 1f;

    /// <summary>有效药效系数：统一使用 MilkCumSettings.GetProlactinToleranceFactor。</summary>
    public float GetEffectiveDrugFactor()
    {
        return MilkCumSettings.GetProlactinToleranceFactor(Pawn);
    }

    /// <summary>调试或兼容入口：按 severity/0.5 × 基准日增减回乳储备 U，不另加 Severity。</summary>
    public void AddFromDrug(float deltaSeverity)
    {
        float days = deltaSeverity / 0.5f * MilkCumSettings.baselineMilkDurationDays;
        if (!reserveInitialized)
        {
            weaningReserveDays = 0f;
            reserveInitialized = true;
            if (Find.TickManager != null)
                lastEffectiveEmptyTick = Find.TickManager.TicksGame;
        }
        AddReserveDays(days, rememberGrant: true);
        if (parent != null && parent.Severity >= 0.5f)
            severityFloorActive = true;
        if (deltaSeverity > 0f)
            MarkDrugInducedLactation();
    }

    /// <summary>BUG-13：Dev 面板统一经此调整泌乳档位与储备，避免 UI 直接改写 Severity 绕过领域逻辑。</summary>
    public void DevAdjustLactation(float severityDelta)
    {
        if (parent == null) return;
        parent.Severity = Mathf.Max(0f, parent.Severity + severityDelta);
        AddFromDrug(severityDelta);
        if (parent.Severity <= 0f && Pawn?.health != null)
            Pawn.health.RemoveHediff(parent);
    }

    /// <summary>TryMergeWith 路径：只记录合并，不加 U。仅在服药吞服窗口内置 pending。</summary>
    public void RecordAndApplyDrugMerge(float mergedSeverity, float severityBefore)
    {
        EnsureReserveInitialized();
        severityBeforeLastMerge = severityBefore;
        uBeforeLastMerge = weaningReserveDays;
        lastMergedDrugSeverity = Mathf.Max(0f, mergedSeverity);
        if (DrugMergeIngestionScope.IsActive)
            pendingDrugMerge = true;
    }

    /// <summary>吞服 Prefix：清掉残留 pending，避免非服药合并串值。</summary>
    public void ClearPendingDrugMerge()
    {
        pendingDrugMerge = false;
        lastMergedDrugSeverity = 0f;
        severityBeforeLastMerge = parent?.Severity ?? 0f;
        uBeforeLastMerge = weaningReserveDays;
    }

    /// <summary>消费一次合并记录（供 ingestion Postfix）。无待消费记录时返回 false。</summary>
    public bool TryConsumePendingDrugMerge(out float actualMergedSeverity, out float severityBefore, out float uBefore)
    {
        if (!pendingDrugMerge)
        {
            actualMergedSeverity = 0f;
            severityBefore = parent?.Severity ?? 0f;
            uBefore = weaningReserveDays;
            return false;
        }
        pendingDrugMerge = false;
        actualMergedSeverity = lastMergedDrugSeverity;
        severityBefore = severityBeforeLastMerge;
        uBefore = uBeforeLastMerge;
        return true;
    }

    /// <summary>补药校正后钳制：U 不低于 floor（通常为补药前储备）。</summary>
    public void EnsureLactationAtLeast(float floor)
    {
        if (weaningReserveDays < floor)
            weaningReserveDays = floor;
    }

    /// <summary>分娩时写入或叠加 birthInducedMilkDurationDays，不乘药物耐受。落地 Severity 至少 0.5。</summary>
    public void AddFromBirth()
    {
        float gene = Pawn != null ? Pawn.GetBirthLactationGeneMultiplier() : 1f;
        float days = MilkCumSettings.birthInducedMilkDurationDays * gene;
        // BUG-09：产前热身写的短储备不参与叠加，分娩重置为出生储备（避免 7 天全额 + 出生储备叠到 17 天）。
        if (prenatalWarmupActive)
        {
            prenatalWarmupActive = false;
            weaningReserveDays = 0f;
            lastGrantedReserve = 0f;
            grantRestoreAvailable = false;
            reserveInitialized = true;
            if (Find.TickManager != null)
                lastEffectiveEmptyTick = Find.TickManager.TicksGame;
        }
        else if (!reserveInitialized)
        {
            weaningReserveDays = 0f;
            reserveInitialized = true;
            if (Find.TickManager != null)
                lastEffectiveEmptyTick = Find.TickManager.TicksGame;
        }
        weaningReserveDays += Mathf.Max(0f, days);
        lastGrantedReserve = weaningReserveDays;
        grantRestoreAvailable = true;
        if (parent != null && parent.Severity < 0.5f)
            parent.Severity = 0.5f;
        severityFloorActive = true;
        // 分娩清诱导标志：同步 Comp 缓存，避免误开「停药退奶」整包
        ClearDrugInducedLactation();
        CompMilkCumMilkable?.AcknowledgeDrugInducedClearedWithoutWithdrawal();
    }

    /// <summary>雕塑周期等：只增加少量 U，不抬 Severity。</summary>
    public void AddLactationBias(float amount)
    {
        if (amount <= 0f) return;
        EnsureReserveInitialized();
        weaningReserveDays += amount;
    }

    /// <summary>药物诱发泌乳已持续 tick（补药不重置）。</summary>
    public int DrugLactationAccumulatedTicks => drugLactationAccumulatedTicks;

    public override void CompPostTickInterval(ref float severityAdjustment, int delta)
    {
        if (Pawn == null || !Pawn.IsMilkable())
        {
            base.CompPostTickInterval(ref severityAdjustment, delta);
            return;
        }
        // 可挤奶：不调 base 灌充（避免原版 TryCharge 与自写双扣）。Charge 独立于乳池。
        if (DrugInducedLactation)
            drugLactationAccumulatedTicks += delta;
        else
            drugLactationAccumulatedTicks = 0;
        // 激素层：每 200 tick 维持或消耗回乳储备 U，并回落 Severity。永久旁路不因 U 结束。
        if (Pawn.IsHashIntervalTick(200, delta))
        {
            // S 衰减：约 12h 半衰期（30000 tick），永久泌乳亦衰减
            suckStimulusLevel *= Mathf.Exp(-200f / 30000f);
            if (suckStimulusLevel < 1e-4f) suckStimulusLevel = 0f;
            TickHormoneLayer();
            if (parent == null || Pawn.health?.hediffSet?.hediffs.Contains(parent) != true)
                return;
        }
        var milk = CompMilkCumMilkable;
        milk?.AccumulateAddedNutritionCredit(delta);
        TickIndependentCharge(delta, milk);
    }

    /// <summary>
    /// 原版速率灌 Charge（×BodyResourceGrowthSpeed）；foodCost=gain×basis，经 pendingCredit 冲抵后净扣。
    /// basis=0 仍灌不扣；停产或满槽跳过。
    /// </summary>
    void TickIndependentCharge(int delta, CompMilkCumMilkable milk)
    {
        if (delta <= 0 || Props.ticksToFullCharge <= 0) return;
        if (Pawn?.needs?.food == null)
        {
            milk?.ClearChargeNutritionRateCache();
            return;
        }

        float growth = PawnUtility.BodyResourceGrowthSpeed(Pawn);
        if (growth <= 0f)
        {
            milk?.ClearChargeNutritionRateCache();
            return;
        }

        float full = Props.fullChargeAmount;
        float room = full - Charge;
        if (room <= 1e-4f)
        {
            milk?.ClearChargeNutritionRateCache();
            return;
        }

        float desired = full / Props.ticksToFullCharge * delta * growth;
        if (desired <= 1e-8f) return;

        float basis = FoodEnergyHelper.LactationExtraNutritionBasisFactor();
        float foodCostDesired = desired * basis;
        // 已被 pending 盖住的部分不再二次卡 CurLevel；仅净扣受饱食限制
        float credit = milk?.PendingAddedNutritionCredit ?? 0f;
        float netNeed = Mathf.Max(0f, foodCostDesired - credit);
        float affordableDesired = basis > 1e-8f
            ? Mathf.Min(desired, netNeed <= 1e-8f ? desired : (credit + Mathf.Min(netNeed, Pawn.needs.food.CurLevel)) / basis)
            : desired;
        float actualGain = Mathf.Min(affordableDesired, room);
        if (actualGain <= 1e-8f)
        {
            milk?.ClearChargeNutritionRateCache();
            return;
        }

        Charge = Charge + actualGain;
        float foodCost = actualGain * basis;
        milk?.PayChargeFoodCost(foodCost, delta);
    }

    /// <summary>泌乳结束：清空双池、移除 Lactating hediff。</summary>
    private void ResetAndRemoveLactating()
    {
        weaningReserveDays = 0f;
        suckStimulusLevel = 0f;
        ClearDrugInducedLactation();
        CompMilkCumMilkable?.ClearPools();
        Pawn.health.RemoveHediff(parent);
    }
    /// <summary>流速估算的额外营养/天（未乘 basis）。实扣以 UpdateMilkPools 实测为准；本方法仅作无缓存回退。</summary>
    public float ExtraNutritionPerDay()
    {
        if (Pawn.needs?.food == null) return 0f;
        float flow = GetFlowPerDay();
        return flow * MilkNutrition.PerPoolUnit(Pawn);
    }
    /// <summary>流速估算的额外能量/天（未乘 basis）。实扣以 UpdateMilkPools 实测为准；本方法仅作无缓存回退。</summary>
    public float ExtraEnergyPerDay()
    {
        if (Pawn.needs?.energy == null) return 0f;
        float flow = GetFlowPerDay();
        return flow * MilkNutrition.PerPoolUnit(Pawn) * MilkCumSettings.nutritionToEnergyFactor;
    }

    // OPT-01：悬停文案按 tick 快照缓存，同 tick 内重复查询（每帧渲染）直接复用。
    int _tipCacheTick = -1;
    string _tipCache;

    public override string CompTipStringExtra
    {
        get
        {
            int now = Find.TickManager != null ? Find.TickManager.TicksGame : -1;
            if (now == _tipCacheTick)
                return _tipCache ?? base.CompTipStringExtra;
            _tipCacheTick = now;
            try
            {
            if (!Pawn.IsMilkable())
                return _tipCache = base.CompTipStringExtra;
            var lines = new List<string>();
            float maxF = Mathf.Max(0.01f, CompMilkCumMilkable?.maxFullness ?? 1f);
            float totalMilk = CompMilkCumMilkable != null ? CompMilkCumMilkable.Fullness : Charge;
            // 舒适满（maxFullness）用于状态文案；流速停显用撑大硬顶口径（IsPoolFullForNutrition）
            bool atComfortFull = totalMilk >= maxF;
            bool flowStopped = CompMilkCumMilkable?.IsPoolFullForNutrition() ?? atComfortFull;
            float reabsorbed = CompMilkCumMilkable != null ? CompMilkCumMilkable.GetReabsorbedNutritionPerDay() : 0f;
            bool isShrinking = reabsorbed > 0f;
            float growthSpeed = PawnUtility.BodyResourceGrowthSpeed(Pawn);

            // 状态与停流/扣粮口径对齐：舒适满但仍在灌撑大 →「撑大中」；硬顶停流才「池满」
            TaggedString stateLabel;
            if (growthSpeed == 0f)
                stateLabel = "LactatingStoppedBecauseHungry".Translate().Colorize(ColorLibrary.RedReadable);
            else if (flowStopped)
                stateLabel = isShrinking ? "MilkCum.LactatingStateFullShrinking".Translate() : "MilkCum.LactatingStateFull".Translate();
            else if (atComfortFull)
                stateLabel = "MilkCum.LactatingStateStretching".Translate();
            else
                stateLabel = "MilkCum.LactatingStateProducing".Translate();
            string milkStr = totalMilk.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute);
            string maxStr = maxF.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute);
            string pct = (totalMilk / maxF).ToStringPercent();
            lines.Add("MilkCum.TipStateStorage".Translate(stateLabel, milkStr, maxStr, pct));

            // 适应 → TipCapAdapt；仅撑大硬顶 → TipCapStretch（勿把 ×1.2 误标为适应）
            if (CompMilkCumMilkable != null)
            {
                float adaptMult = CompMilkCumMilkable.GetAdaptationCapacityMultiplier();
                float hardCap = CompMilkCumMilkable.GetStretchTotalCapacity();
                string hardStr = hardCap.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute);
                if (adaptMult > 1.005f)
                {
                    string adaptPct = ((adaptMult - 1f) * 100f).ToString("F0") + "%";
                    lines.Add("MilkCum.TipCapAdapt".Translate(hardStr, adaptPct));
                }
                else if (hardCap > maxF + 0.01f)
                    lines.Add("MilkCum.TipCapStretch".Translate(hardStr));
            }

            // 流速 + 预计满池；非 1.0 因子摘要
            if (growthSpeed > 0f)
            {
                if (flowStopped)
                {
                    if (isShrinking)
                        lines.Add("MilkCum.TipFlowFullReabsorb".Translate(reabsorbed.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute)));
                    else
                        lines.Add("MilkCum.TipFlowFull".Translate());
                }
                else
                {
                    var b = GetFlowPerDayBreakdown();
                    string flowStr = b.TotalFlow.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute);
                    if (!atComfortFull && b.TotalFlow > 1E-5f)
                    {
                        float daysToFull = (maxF - totalMilk) / b.TotalFlow;
                        string eta = daysToFull >= 1f
                            ? "MilkCum.TipEtaDays".Translate(daysToFull.ToString("F1"))
                            : "MilkCum.TipEtaHours".Translate((daysToFull * 24f).ToString("F1"));
                        lines.Add("MilkCum.TipFlowEta".Translate(flowStr, eta));
                    }
                    else
                        lines.Add("MilkCum.TipFlow".Translate(flowStr));

                    string mods = BuildFlowModSummary(b);
                    if (!string.IsNullOrEmpty(mods))
                        lines.Add("MilkCum.TipFlowMods".Translate(mods));
                }
            }

            ThingDef milkDef = Pawn.MilkDef();
            if (milkDef != null)
            {
                // 路线 A：预计产瓶数与 IsMilkReadyToGather 同口径，读取双库合计当量
                float estiItems = CompMilkCumMilkable != null ? CompMilkCumMilkable.TotalPoolEquivalent() : Charge;
                string productLine = "MilkCum.TipProductShort".Translate(
                    milkDef.label,
                    estiItems.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute));
                if (MilkCumSettings.enableMilkQuality)
                    productLine += " · " + "MilkCum.TipQualityShort".Translate(GetMilkQuality().ToStringPercent());
                lines.Add(productLine);
            }

            float fert = LactationPhysiologyHelper.GetRjwLactationFertilityMultiplier(Pawn, stageAlreadyApplied: false);
            if (Mathf.Abs(fert - 1f) >= 0.02f)
                lines.Add("MilkCum.TipFertilityLactating".Translate(fert.ToStringPercent()));

            if (CompMilkCumMilkable != null && CompMilkCumMilkable.lactationParity > 0)
                lines.Add("MilkCum.TipParity".Translate(CompMilkCumMilkable.lactationParity));

            // 4.1 初乳剩余小时数
            if (CompMilkCumMilkable != null && LactationPhysiologyHelper.IsInColostrumPeriod(CompMilkCumMilkable) && Find.TickManager != null)
            {
                float remHours = Mathf.Max(0f, (LactationPhysiologyHelper.ColostrumDurationTicks - (Find.TickManager.TicksGame - CompMilkCumMilkable.lactationBirthTick)) / 2500f);
                lines.Add("MilkCum.TipColostrumRemaining".Translate(remHours.ToString("0.0")));
            }

            if (Pawn.needs?.food != null)
            {
                FoodEnergyHelper.GetLactationHungerBreakdown(Pawn,
                    out float resident, out float chargeNet, out float poolNet, out float reabsorb, out bool dualFull);
                float fillOnce = FoodEnergyHelper.GetFillCycleNutritionEstimate(Pawn);
                string fillStr = fillOnce.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute);
                float total = Mathf.Max(0f, resident + chargeNet + poolNet - reabsorb);
                if (dualFull && total <= 1E-5f)
                    lines.Add("MilkCum.TipHungerFull".Translate(fillStr));
                else
                {
                    if (resident > 1E-5f)
                        lines.Add("MilkCum.TipHungerResident".Translate(
                            resident.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute)));
                    if (chargeNet > 1E-5f)
                        lines.Add("MilkCum.TipHungerCharge".Translate(
                            chargeNet.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute)));
                    if (poolNet > 1E-5f)
                        lines.Add("MilkCum.TipHungerPool".Translate(
                            poolNet.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute)));
                    if (reabsorb > 1E-5f)
                        lines.Add("MilkCum.TipHungerReabsorb".Translate(
                            reabsorb.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute)));
                    if (total > 1E-5f)
                        lines.Add("MilkCum.TipHungerTotal".Translate(
                            total.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute),
                            fillStr));
                    else if (fillOnce > 1E-5f)
                        lines.Add("MilkCum.TipHungerFillOnly".Translate(fillStr));
                }
                // 库存：Charge | 池 | 合计
                float charge = Charge;
                float pool = CompMilkCumMilkable?.Fullness ?? 0f;
                float totalNut = CompMilkCumMilkable?.TotalNutrition() ?? charge;
                lines.Add("MilkCum.TipDualStore".Translate(
                    charge.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute),
                    pool.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute),
                    totalNut.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute)));
            }
            else if (Pawn.needs?.energy != null)
            {
                float energyPerDay = CompMilkCumMilkable != null && CompMilkCumMilkable.LastNutritionSettleTick >= 0
                    ? CompMilkCumMilkable.LastAppliedEnergyPerDay
                    : ExtraEnergyPerDay() * FoodEnergyHelper.LactationExtraNutritionBasisFactor();
                if (growthSpeed > 0f && !flowStopped && energyPerDay > 1E-5f)
                    lines.Add("MilkCum.TipMechEnergy".Translate(
                        energyPerDay.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute)));
                float pool = CompMilkCumMilkable?.Fullness ?? 0f;
                lines.Add("MilkCum.TipDualStoreMech".Translate(
                    pool.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute)));
            }

            if (!IsPermanentLactation)
                EnsureReserveInitialized();
            string daysStr = IsPermanentLactation
                ? Lang.Permanent
                : (IsMaintained
                    ? "MilkCum.TipMaintained".Translate(RemainingDays.ToString("F1"))
                    : RemainingDays.ToString("F1"));
            float yieldSev = parent?.Severity ?? 0f;
            lines.Add("MilkCum.TipYield".Translate(
                LactationHormoneMath.YieldMult(yieldSev).ToString("F2"),
                yieldSev.ToString("F2")));
            float doses = EquivalentDrugDoses;
            float tolFactor = GetEffectiveDrugFactor();
            bool showTol = Pawn.health?.hediffSet?.GetFirstHediffOfDef(MilkCumDefOf.MilkCum_Prolactin_Tolerance) != null
                && tolFactor < 0.99f;
            if (showTol)
            {
                float tolPct = Mathf.Clamp01(1f - tolFactor);
                string advice = tolPct >= 0.45f
                    ? "MilkCum.TipTolAdvicePause".Translate()
                    : (tolPct >= 0.25f ? "MilkCum.TipTolAdviceSwitch".Translate() : "MilkCum.TipTolAdviceOk".Translate());
                lines.Add("MilkCum.TipToleranceAdvice".Translate(tolPct.ToStringPercent(), tolFactor.ToStringPercent(), advice));
            }
            int absorbTicks = WorldComponent_MilkCumAbsorptionDelay.GetRemainingTicksForPawn(Pawn);
            string absorbStr = absorbTicks > 0 ? (absorbTicks / 2500f).ToString("F1") : null;
            if (doses > 0f)
            {
                string doseStr = doses.ToString("F1");
                if (showTol && absorbStr != null)
                    lines.Add("MilkCum.TipCycleDoseTolAbsorb".Translate(daysStr, doseStr, tolFactor.ToStringPercent(), absorbStr));
                else if (showTol)
                    lines.Add("MilkCum.TipCycleDoseTol".Translate(daysStr, doseStr, tolFactor.ToStringPercent()));
                else if (absorbStr != null)
                    lines.Add("MilkCum.TipCycleDoseAbsorb".Translate(daysStr, doseStr, absorbStr));
                else
                    lines.Add("MilkCum.TipCycleDose".Translate(daysStr, doseStr));
            }
            else if (absorbStr != null)
                lines.Add("MilkCum.TipCycleAbsorb".Translate(daysStr, absorbStr));
            else
                lines.Add("MilkCum.TipCycle".Translate(daysStr));

            string riskBlock = MilkRiskTipHelper.BuildRiskTipBlock(Pawn);
            if (!string.IsNullOrEmpty(riskBlock))
            {
                lines.Add("");
                lines.Add(riskBlock);
            }

            return _tipCache = lines.Count > 0 ? string.Join("\n", lines) : base.CompTipStringExtra;
            }
            catch (Exception ex)
            {
                Log.Warning($"[MilkCum] HediffWithComps_MilkCumLactating.CompTipStringExtra: {ex.Message}");
                return _tipCache = base.CompTipStringExtra;
            }
        }
    }

    /// <summary>括号内「天数 · 满度%」，统一标点。</summary>
    public override string CompLabelInBracketsExtra
    {
        get
        {
            if (!IsPermanentLactation)
                EnsureReserveInitialized();
            float maxF = Mathf.Max(0.01f, CompMilkCumMilkable?.maxFullness ?? 1f);
            float fullness = CompMilkCumMilkable != null ? CompMilkCumMilkable.Fullness : Charge;
            string pct = (fullness / maxF).ToStringPercent();
            string body = IsPermanentLactation
                ? "MilkCum.TipLabelPermFullness".Translate(Lang.Permanent, pct)
                : "MilkCum.TipLabelDaysFullness".Translate(RemainingDays.ToString("F1"), pct);
            return base.CompLabelInBracketsExtra + body;
        }
    }
    public void SetMilkFullness(float fullness)
    {
        CompMilkCumMilkable?.SetFullness(fullness);
    }

    /// <summary>历史 API：双库并行后 Charge 不再镜像池满度；保留空实现以免外部调用崩。</summary>
    public void SyncChargeFromPool(bool triggerGathered = true) { }

    /// <summary>历史 API：不再把池水位写入 Charge。</summary>
    internal void SetChargeFromPool(float fullness) { }

    /// <summary>从 Charge 扣营养量（双库取奶用）；返回实际扣除。</summary>
    internal float DrainChargeNutrition(float want)
    {
        if (want <= 1e-8f || Charge <= 1e-8f) return 0f;
        float take = Mathf.Min(want, Charge);
        Charge = Charge - take;
        return take;
    }
    new public HediffCompProperties_MilkCumLactating Props
    {
        get
        {
            return (HediffCompProperties_MilkCumLactating)this.props;
        }
    }
}

public class HediffCompProperties_MilkCumLactating : HediffCompProperties_Chargeable
{
    public HediffCompProperties_MilkCumLactating()
    {
        compClass = typeof(HediffComp_MilkCumLactating);
    }
}
