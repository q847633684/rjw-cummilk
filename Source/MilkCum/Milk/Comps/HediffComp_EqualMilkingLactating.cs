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

public partial class HediffComp_EqualMilkingLactating : HediffComp_Lactating
{

    /// <summary>水池模型（L 驱动）：当前泌乳量 L。唯一状态量；每日衰减 = 1/(B_T×E)+k×L；泌乳结束 L≤0。</summary>
    private float currentLactationAmount;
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
        if (!EqualMilkingSettings.enableInflammationModel || Mathf.Abs(delta) < 1E-6f) return;
        currentInflammation = Mathf.Max(0f, currentInflammation + delta);
    }
    /// <summary>挤奶 L 刺激：当日已累计量，每游戏日重置。</summary>
    private float milkingLStimulusAccumulatedThisDay;
    private int lastMilkingLStimulusDayTick = -1;
    /// <summary>吸吮刺激度 S∈[0,1]：勤吸/泵开着抬高，衰减约 12h 半衰期；制动 L 衰减。</summary>
    private float suckStimulusLevel;
    public float SuckStimulusLevel => Mathf.Clamp01(suckStimulusLevel);
    /// <summary>耐受动态：有效耐受 E∈[0,1]，dE/dt = μ·L − ν·E；用于 E_tol 计算。</summary>
    private float effectiveToleranceE;
    /// <summary>药物诱发泌乳累计 tick（不因补药重置 ageTicks）；供长期药物泌乳心情。</summary>
    private int drugLactationAccumulatedTicks;
    /// <summary>上次判定时是否为永久泌乳，用于从非永久变为永久时 SetDirty 刷新阶段名。</summary>
    private bool cachedWasPermanentLactation;
    /// <summary>最近一次 TryMergeWith 并入的 other.Severity（供补药 ΔL 校正）。</summary>
    float lastMergedDrugSeverity;
    /// <summary>最近一次 TryMergeWith 进水前的 L。</summary>
    float lactationAmountBeforeLastMerge;
    /// <summary>是否有尚未被 Postfix 消费的合并记录（仅吞服 Lactating 窗口内可置位）。</summary>
    bool pendingDrugMerge;

    public CompEquallyMilkable CompEquallyMilkable => this.Pawn.CompEquallyMilkable();
    public HediffWithComps_EqualMilkingLactating Parent => this.parent as HediffWithComps_EqualMilkingLactating;

    /// <summary>剩余天数（游戏日）。dL/dt = -(a+k×L)；a 与 GetDailyLactationDecay 共用 GetDurationDecayBaseA。</summary>
    public float RemainingDays
    {
        get
        {
            float L = currentLactationAmount;
            if (L <= 0f) return 0f;
            float a = GetDurationDecayBaseA();
            float k = PoolModelConstants.NegativeFeedbackK;
            if (a <= 0f) return 0f;
            if (k <= 0f)
                return L / a;
            float arg = 1f + k * L / a;
            if (arg <= 1f) return 0f;
            return (1f / k) * Mathf.Log(arg);
        }
    }

    /// <summary>累加吸吮刺激度 S（挤奶/吸奶/便携泵）。</summary>
    public void NotifySuckStimulus(float amount)
    {
        if (amount <= 0f) return;
        suckStimulusLevel = Mathf.Clamp01(suckStimulusLevel + amount);
    }

    /// <summary>基础衰减项 a = 1/(B_T×E)×需求制动（S/淤积）；炎症 η·I 另加。</summary>
    float GetDurationDecayBaseA()
    {
        float eff = GetEffectiveDrugFactor();
        if (eff <= 0f) return 0f;
        float bT = EqualMilkingSettings.GetEffectiveBaseValueTForDecay();
        float a = 1f / (bT * eff);
        float demandBrake = 1f - 0.65f * SuckStimulusLevel;
        float undrainedDays = CompEquallyMilkable?.undrainedDayAccum ?? 0f;
        float stasisAccel = Mathf.Clamp((undrainedDays - 0.5f) * 0.5f, 0f, 1.5f);
        a *= Mathf.Max(0.25f, demandBrake + stasisAccel);
        if (EqualMilkingSettings.enableInflammationModel)
            a += EqualMilkingSettings.lactationDecayInflammationEta * Mathf.Max(0f, currentInflammation);
        return a;
    }
    /// <summary>当前泌乳量 L（规格：基础值 = 总容量，归一化 1）。</summary>
    public float CurrentLactationAmount => currentLactationAmount;

    /// <summary>相对标准催乳素单剂（0.5 severity）的等效剂数；表格列与悬停共用。</summary>
    public float EquivalentDrugDoses
    {
        get
        {
            float oneDoseL = 0.5f * PoolModelConstants.DoseToLFactor;
            if (oneDoseL <= 0f || currentLactationAmount <= 0f) return 0f;
            return currentLactationAmount / oneDoseL;
        }
    }

    /// <summary>是否为永久泌乳（基因或动物设置）：L 不衰减；括号阶段名与悬停「剩余时间」均据此显示「永久」。</summary>
    public bool IsPermanentLactation =>
        Pawn.genes?.HasActiveGene(EMDefOf.EM_Permanent_Lactation) == true
        || (EqualMilkingSettings.femaleAnimalAdultAlwaysLactating && Pawn.IsAdultFemaleAnimalOfColony());

    public override void CompExposeData()
    {
        base.CompExposeData();
        Scribe_Values.Look(ref currentLactationAmount, "PoolCurrentLactationAmount", 0f);
        List<string> letdownKeys = null;
        List<float> letdownVals = null;
        if (Scribe.mode == LoadSaveMode.Saving && letdownReflexByKey != null && letdownReflexByKey.Count > 0)
        {
            letdownKeys = letdownReflexByKey.Keys.ToList();
            letdownVals = letdownReflexByKey.Values.ToList();
        }
        Scribe_Collections.Look(ref letdownKeys, "EM.LetdownReflexKeys", LookMode.Value);
        Scribe_Collections.Look(ref letdownVals, "EM.LetdownReflexVals", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit && letdownKeys != null && letdownVals != null && letdownKeys.Count == letdownVals.Count)
        {
            letdownReflexByKey ??= new Dictionary<string, float>();
            letdownReflexByKey.Clear();
            for (int i = 0; i < letdownKeys.Count; i++)
                if (!string.IsNullOrEmpty(letdownKeys[i]))
                    letdownReflexByKey[letdownKeys[i]] = Mathf.Clamp01(letdownVals[i]);
        }
        Scribe_Values.Look(ref currentInflammation, "EM.Inflammation", 0f);
        Scribe_Values.Look(ref milkingLStimulusAccumulatedThisDay, "EM.MilkingLStimulusAccumulatedThisDay", 0f);
        Scribe_Values.Look(ref lastMilkingLStimulusDayTick, "EM.LastMilkingLStimulusDayTick", -1);
        Scribe_Values.Look(ref effectiveToleranceE, "EM.EffectiveToleranceE", 0f);
        Scribe_Values.Look(ref drugLactationAccumulatedTicks, "EM.DrugLactationAccumulatedTicks", 0);
        Scribe_Values.Look(ref suckStimulusLevel, "EM.SuckStimulusLevel", 0f);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            currentInflammation = Mathf.Max(0f, currentInflammation);
            effectiveToleranceE = Mathf.Clamp01(effectiveToleranceE);
            drugLactationAccumulatedTicks = Mathf.Max(0, drugLactationAccumulatedTicks);
            suckStimulusLevel = Mathf.Clamp01(suckStimulusLevel);
        }
    }

    /// <summary>耐受动态：dE/dt = μ·L − ν·E。Δt 单位：游戏日。</summary>
    public void UpdateToleranceDynamic(float L, float deltaTDays)
    {
        if (!EqualMilkingSettings.enableToleranceDynamic || deltaTDays <= 0f) return;
        float mu = Mathf.Max(0f, EqualMilkingSettings.toleranceDynamicMu);
        float nu = Mathf.Max(0.001f, EqualMilkingSettings.toleranceDynamicNu);
        float dE = (mu * L - nu * effectiveToleranceE) * deltaTDays;
        effectiveToleranceE = Mathf.Clamp01(effectiveToleranceE + dE);
    }

    /// <summary>耐受动态：当前 E，供 GetProlactinToleranceFactor 使用。</summary>
    public float GetEffectiveToleranceE() => Mathf.Clamp01(effectiveToleranceE);

    /// <summary>四层模型：炎症 I 离散更新。dI/dt = α·P²·FullGate + β·Injury + γ·BadHygiene − ρ·I；Δt 单位：小时。
    /// FullGate：仅当连续满池（≥95%）达到 LongFullTicksThreshold（与 MTB/满池信同一阈值，约 1 游戏日）后，满池压力项才计入；挤奶使满度跌破阈值会清零计时。见 记忆库/逻辑.md 12.8。</summary>
    public void UpdateInflammation(float P, float deltaTHours, int ticksFullPool = 0)
    {
        if (!EqualMilkingSettings.enableInflammationModel || deltaTHours <= 0f) return;
        float alpha = Mathf.Max(0f, EqualMilkingSettings.inflammationAlpha);
        float beta = Mathf.Max(0f, EqualMilkingSettings.inflammationBeta);
        float gamma = Mathf.Max(0f, EqualMilkingSettings.inflammationGamma);
        float rho = Mathf.Max(0.001f, EqualMilkingSettings.inflammationRho);
        float injury = CompEquallyMilkable != null && CompEquallyMilkable.HasTorsoOrBreastInjury(Pawn) ? 1f : 0f;
        float badHygiene = Pawn != null ? DubsBadHygieneCompat.GetHygieneRiskFactorForMastitis(Pawn) : 0f;
        // 满池压力：池满一段时间未挤才开闸；未满或刚满时只靠伤/卫生推 I，且 ρ 仍可恢复
        float pressureTerm = ticksFullPool >= MilkRiskTipHelper.LongFullTicksThreshold
            ? alpha * P * P
            : 0f;
        float dI = (pressureTerm + beta * injury + gamma * badHygiene - rho * currentInflammation) * deltaTHours;
        currentInflammation = Mathf.Max(0f, currentInflammation + dI);
    }

    /// <summary>有效炎症临界 I_crit（含奶质量保护与易感基因）；悬停风险与触发共用。见 记忆库/逻辑.md §12。</summary>
    public float GetEffectiveInflammationCrit()
    {
        float crit = Mathf.Max(0.01f, EqualMilkingSettings.inflammationCrit);
        if (EqualMilkingSettings.enableMilkQuality)
            crit *= 1f + EqualMilkingSettings.milkQualityProtectionFactor * GetMilkQuality();
        if (Pawn != null)
            crit *= Mathf.Max(0.01f, Pawn.GetMastitisMtbGeneMultiplier());
        return crit;
    }

    /// <summary>四层模型：若 I>I_crit 且允许乳腺炎，则挂 EM_Mastitis（与现有 MTB 判定并存）。启用质量时有效 I_crit 随 MilkQuality 提高。</summary>
    public void TryTriggerMastitisFromInflammation()
    {
        if (!EqualMilkingSettings.enableInflammationModel || !EqualMilkingSettings.allowMastitis) return;
        if (EMDefOf.EM_Mastitis == null || Pawn == null || !Pawn.RaceProps.Humanlike || !Pawn.IsLactating()) return;
        float crit = GetEffectiveInflammationCrit();
        if (currentInflammation < crit) return;
        BodyPartRecord targetPart = Pawn.CompEquallyMilkable()?.PickMastitisPart()
            ?? Pawn.GetBreastOrChestPart();
        var existing = Pawn.health.hediffSet.hediffs.FirstOrDefault(h =>
            h.def == EMDefOf.EM_Mastitis && (targetPart == null || h.Part == targetPart));
        if (existing != null)
        {
            if (existing.Severity < 0.99f)
                existing.Severity = Mathf.Min(1f, existing.Severity + 0.1f);
        }
        else
            Pawn.health.AddHediff(EMDefOf.EM_Mastitis, targetPart ?? Pawn.GetBreastOrChestPart());
        currentInflammation = Mathf.Max(0f, currentInflammation - crit * 0.5f);
    }

    /// <summary>四层模型（阶段3.3）：MilkQuality = f(Hunger, I) ∈ [0,1]，再加饮食/作息/应激轻量修正。见 记忆库/逻辑.md §12.14。</summary>
    public float GetMilkQuality()
    {
        if (!EqualMilkingSettings.enableMilkQuality || Pawn == null) return 1f;
        float hunger = Pawn.needs?.food != null ? Mathf.Clamp01(Pawn.needs.food.CurLevel) : 1f;
        float w = Mathf.Clamp(EqualMilkingSettings.milkQualityInflammationWeight, 0f, 2f);
        float fromInflammation = Mathf.Clamp01(1f - w * currentInflammation);
        float q = hunger * fromInflammation;
        q += LactationPhysiologyHelper.GetQualityOffset(Pawn);
        var milk = CompEquallyMilkable;
        if (milk != null && milk.combatStress > 0.3f)
            q -= 0.08f * Mathf.Clamp01(milk.combatStress);
        // 劣质（含乳腺炎封顶）不被初乳保底抬成优质
        if (milk != null && LactationPhysiologyHelper.IsInColostrumPeriod(milk)
            && !MilkQualityHelper.IsPoor(q))
            q = Mathf.Max(q, LactationPhysiologyHelper.ColostrumQualityFloor);
        return Mathf.Clamp01(q);
    }

    /// <summary>挤奶/吸奶时 L 微幅刺激（任意预设）+ 抬高吸吮刺激度 S。</summary>
    public void AddMilkingLStimulus()
    {
        NotifySuckStimulus(0.35f);
        float perEvent = Mathf.Clamp(EqualMilkingSettings.milkingLStimulusPerEvent, 0f, 1f);
        float capEvent = Mathf.Clamp(EqualMilkingSettings.milkingLStimulusCapPerEvent, 0f, 1f);
        float capDay = Mathf.Clamp(EqualMilkingSettings.milkingLStimulusCapPerDay, 0f, 1f);
        int now = Find.TickManager.TicksGame;
        if (lastMilkingLStimulusDayTick < 0 || now - lastMilkingLStimulusDayTick >= 60000)
        {
            milkingLStimulusAccumulatedThisDay = 0f;
            lastMilkingLStimulusDayTick = now;
        }
        float room = Mathf.Max(0f, capDay - milkingLStimulusAccumulatedThisDay);
        float toAdd = Mathf.Min(perEvent, capEvent, room);
        if (toAdd <= 0f) return;
        currentLactationAmount += toAdd;
        milkingLStimulusAccumulatedThisDay += toAdd;
    }

    /// <summary>归一化基础值 = 总容量（规格：基础值 = 总容量），当前实现为 1。</summary>
    public static float GetBaseValueNormalized(Pawn pawn = null) => 1f;

    /// <summary>有效药效系数：统一使用 EqualMilkingSettings.GetProlactinToleranceFactor。</summary>
    public float GetEffectiveDrugFactor()
    {
        return EqualMilkingSettings.GetProlactinToleranceFactor(Pawn);
    }

    /// <summary>每日衰减 D = a + k×L；a 含 S/淤积制动与可选 η·I。</summary>
    public float GetDailyLactationDecay(float lactationAmount)
    {
        float a = GetDurationDecayBaseA();
        return LactationAmountMath.DailyDecay(lactationAmount, a, PoolModelConstants.NegativeFeedbackK);
    }

    /// <summary>当前 L 下的每日衰减（用于显示）。</summary>
    public float GetDailyLactationDecay() => GetDailyLactationDecay(currentLactationAmount);

    /// <summary>吃药时进水：ΔL = Δs × C_dose。Δs 为本次实际生效的 Lactating 严重度增量（已包含一次耐受削弱）。允许负值校正，但 L 不下穿 0。</summary>
    public void AddFromDrug(float deltaSeverity)
    {
        currentLactationAmount = LactationAmountMath.ApplyDrugDelta(
            currentLactationAmount, deltaSeverity, PoolModelConstants.DoseToLFactor, floor: 0f);
    }

    /// <summary>TryMergeWith 路径：同步 L；仅在服药吞服窗口内置 pending，供 Postfix 校正。</summary>
    public void RecordAndApplyDrugMerge(float mergedSeverity)
    {
        lactationAmountBeforeLastMerge = currentLactationAmount;
        lastMergedDrugSeverity = Mathf.Max(0f, mergedSeverity);
        // 基因/调试器等非吞服合并：仍进水，但不挂 pending，避免串到下次吃药
        if (DrugMergeIngestionScope.IsActive)
            pendingDrugMerge = true;
        if (lastMergedDrugSeverity > 0f)
            AddFromDrug(lastMergedDrugSeverity);
    }

    /// <summary>吞服 Prefix：清掉残留 pending，避免非服药合并串值。</summary>
    public void ClearPendingDrugMerge()
    {
        pendingDrugMerge = false;
        lastMergedDrugSeverity = 0f;
        lactationAmountBeforeLastMerge = currentLactationAmount;
    }

    /// <summary>消费一次合并记录（供 ingestion Postfix）。无待消费记录时返回 false。</summary>
    public bool TryConsumePendingDrugMerge(out float actualMergedSeverity, out float lBefore)
    {
        if (!pendingDrugMerge)
        {
            actualMergedSeverity = 0f;
            lBefore = currentLactationAmount;
            return false;
        }
        pendingDrugMerge = false;
        actualMergedSeverity = lastMergedDrugSeverity;
        lBefore = lactationAmountBeforeLastMerge;
        return true;
    }

    /// <summary>补药校正后钳制：L 不低于 floor（通常为补药前 L）。</summary>
    public void EnsureLactationAtLeast(float floor)
    {
        if (currentLactationAmount < floor)
            currentLactationAmount = floor;
    }

    /// <summary>分娩时累加：L += 基础值 × 胎生基因（不乘有效药效系数）。</summary>
    public void AddFromBirth()
    {
        currentLactationAmount += GetBaseValueNormalized(Pawn) * Pawn.GetBirthLactationGeneMultiplier();
    }

    /// <summary>雕塑周期等：一次性抬 L（带上限防刷）。</summary>
    public void AddLactationBias(float amount)
    {
        if (amount <= 0f) return;
        currentLactationAmount = Mathf.Max(0f, currentLactationAmount + amount);
    }

    /// <summary>药物诱发泌乳已持续 tick（补药不重置）。</summary>
    public int DrugLactationAccumulatedTicks => drugLactationAccumulatedTicks;

    public override void CompPostTick(ref float severityAdjustment)
    {
        if (!Pawn.IsMilkable())
        {
            base.CompPostTick(ref severityAdjustment);
            return;
        }
        if (Pawn.HasDrugInducedLactation())
            drugLactationAccumulatedTicks++;
        else
            drugLactationAccumulatedTicks = 0;
        // 水池模型（L 驱动）：每 200 tick 更新。永久泌乳/动物：不衰减 L，仅 L≤0 时设为基础值，避免池满时流速=0 仍衰减导致 L→0→重置 的波动。见 记忆库/要点.md。
        if (Pawn.IsHashIntervalTick(200))
        {
            // S 衰减：约 12h 半衰期（30000 tick），永久泌乳亦衰减
            suckStimulusLevel *= Mathf.Exp(-200f / 30000f);
            if (suckStimulusLevel < 1e-4f) suckStimulusLevel = 0f;

            bool permanentOrAnimal = Pawn.genes?.HasActiveGene(EMDefOf.EM_Permanent_Lactation) == true
                || (EqualMilkingSettings.femaleAnimalAdultAlwaysLactating && Pawn.IsAdultFemaleAnimalOfColony());
            if (permanentOrAnimal)
            {
                if (currentLactationAmount < PoolModelConstants.LactationEndEpsilon)
                    currentLactationAmount = PoolModelConstants.BaseValueTBirth;
                if (!cachedWasPermanentLactation)
                {
                    cachedWasPermanentLactation = true;
                    Parent?.SetDirty();
                }
                // 不衰减 L，池满时流速=0 但 L 保持，池空后流速自然恢复
            }
            else
            {
                cachedWasPermanentLactation = false;
                float step = 200f / 60000f;
                float dailyDecay = GetDailyLactationDecay(currentLactationAmount);
                currentLactationAmount = LactationAmountMath.ApplyDecayStep(
                    currentLactationAmount, dailyDecay, step, PoolModelConstants.LactationEndEpsilon);
                if (currentLactationAmount <= 0f)
                {
                    ResetAndRemoveLactating();
                    return;
                }
            }
        }
        this.Charge = CompEquallyMilkable != null ? CompEquallyMilkable.Fullness : 0f;
    }

    /// <summary>泌乳结束：清空双池、移除 Lactating hediff。</summary>
    private void ResetAndRemoveLactating()
    {
        currentLactationAmount = 0f;
        drugLactationAccumulatedTicks = 0;
        CompEquallyMilkable?.ClearPools();
        Pawn.health.RemoveHediff(parent);
    }
    /// <summary>灌满期间额外营养/天：与产奶流速平衡，flow（池单位/天）× 奶物品 Nutrition（1 池=1 件）；满池后不额外消耗。</summary>
    public float ExtraNutritionPerDay()
    {
        if (Pawn.needs?.food == null) return 0f;
        float flow = GetFlowPerDay();
        return flow * MilkNutrition.PerPoolUnit(Pawn);
    }
    /// <summary>机械体灌满期间额外能量/天：flow × 奶 Nutrition × nutritionToEnergyFactor（与人形营养 1:1 同口径）；满池后不额外消耗。</summary>
    public float ExtraEnergyPerDay()
    {
        if (Pawn.needs?.energy == null) return 0f;
        float flow = GetFlowPerDay();
        return flow * MilkNutrition.PerPoolUnit(Pawn) * EqualMilkingSettings.nutritionToEnergyFactor;
    }

    public override string CompTipStringExtra
    {
        get
        {
            try
            {
            if (!Pawn.IsMilkable())
                return base.CompTipStringExtra;
            var lines = new List<string>();
            float maxF = Mathf.Max(0.01f, CompEquallyMilkable?.maxFullness ?? 1f);
            float totalMilk = CompEquallyMilkable != null ? CompEquallyMilkable.Fullness : Charge;
            // 舒适满（maxFullness）用于状态文案；流速停显用撑大硬顶口径（IsPoolFullForNutrition）
            bool atComfortFull = totalMilk >= maxF;
            bool flowStopped = CompEquallyMilkable?.IsPoolFullForNutrition() ?? atComfortFull;
            float reabsorbed = CompEquallyMilkable != null ? CompEquallyMilkable.GetReabsorbedNutritionPerDay() : 0f;
            bool isShrinking = reabsorbed > 0f;
            float growthSpeed = PawnUtility.BodyResourceGrowthSpeed(Pawn);

            // 状态与停流/扣粮口径对齐：舒适满但仍在灌撑大 →「撑大中」；硬顶停流才「池满」
            TaggedString stateLabel;
            if (growthSpeed == 0f)
                stateLabel = "LactatingStoppedBecauseHungry".Translate().Colorize(ColorLibrary.RedReadable);
            else if (flowStopped)
                stateLabel = isShrinking ? "EM.LactatingStateFullShrinking".Translate() : "EM.LactatingStateFull".Translate();
            else if (atComfortFull)
                stateLabel = "EM.LactatingStateStretching".Translate();
            else
                stateLabel = "EM.LactatingStateProducing".Translate();
            string milkStr = totalMilk.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute);
            string maxStr = maxF.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute);
            string pct = (totalMilk / maxF).ToStringPercent();
            lines.Add("EM.TipStateStorage".Translate(stateLabel, milkStr, maxStr, pct));

            // 适应 → TipCapAdapt；仅撑大硬顶 → TipCapStretch（勿把 ×1.2 误标为适应）
            if (CompEquallyMilkable != null)
            {
                float adaptMult = CompEquallyMilkable.GetAdaptationCapacityMultiplier();
                float hardCap = CompEquallyMilkable.GetStretchTotalCapacity();
                string hardStr = hardCap.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute);
                if (adaptMult > 1.005f)
                {
                    string adaptPct = ((adaptMult - 1f) * 100f).ToString("F0") + "%";
                    lines.Add("EM.TipCapAdapt".Translate(hardStr, adaptPct));
                }
                else if (hardCap > maxF + 0.01f)
                    lines.Add("EM.TipCapStretch".Translate(hardStr));
            }

            // 流速 + 预计满池；非 1.0 因子摘要
            if (growthSpeed > 0f)
            {
                if (flowStopped)
                {
                    if (isShrinking)
                        lines.Add("EM.TipFlowFullReabsorb".Translate(reabsorbed.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute)));
                    else
                        lines.Add("EM.TipFlowFull".Translate());
                }
                else
                {
                    var b = GetFlowPerDayBreakdown();
                    string flowStr = b.TotalFlow.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute);
                    if (!atComfortFull && b.TotalFlow > 1E-5f)
                    {
                        float daysToFull = (maxF - totalMilk) / b.TotalFlow;
                        string eta = daysToFull >= 1f
                            ? "EM.TipEtaDays".Translate(daysToFull.ToString("F1"))
                            : "EM.TipEtaHours".Translate((daysToFull * 24f).ToString("F1"));
                        lines.Add("EM.TipFlowEta".Translate(flowStr, eta));
                    }
                    else
                        lines.Add("EM.TipFlow".Translate(flowStr));

                    string mods = BuildFlowModSummary(b);
                    if (!string.IsNullOrEmpty(mods))
                        lines.Add("EM.TipFlowMods".Translate(mods));
                }
            }

            ThingDef milkDef = Pawn.MilkDef();
            if (milkDef != null)
            {
                float estiItems = CompEquallyMilkable != null ? totalMilk : Charge;
                string productLine = "EM.TipProductShort".Translate(
                    milkDef.label,
                    estiItems.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute));
                if (EqualMilkingSettings.enableMilkQuality)
                    productLine += " · " + "EM.TipQualityShort".Translate(GetMilkQuality().ToStringPercent());
                lines.Add(productLine);
            }

            if (Pawn.needs?.food != null)
            {
                float applied = FoodEnergyHelper.GetAppliedLactationExtraNutritionPerDay(Pawn, out _, out bool poolFullNow);
                float fillOnce = FoodEnergyHelper.GetFillCycleNutritionEstimate(Pawn);
                string fillStr = fillOnce.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute);
                if (poolFullNow)
                    lines.Add("EM.TipHungerFull".Translate(fillStr));
                else if (growthSpeed > 0f && applied > 1E-5f)
                    lines.Add("EM.TipHungerFilling".Translate(
                        applied.ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute),
                        fillStr));
                else if (fillOnce > 1E-5f)
                    lines.Add("EM.TipHungerFillOnly".Translate(fillStr));
            }
            else if (growthSpeed > 0f && !flowStopped && Pawn.needs?.energy != null)
            {
                lines.Add("EM.TipMechEnergy".Translate(
                    ExtraEnergyPerDay().ToStringByStyle(ToStringStyle.FloatMaxTwo, ToStringNumberSense.Absolute)));
            }

            string daysStr = IsPermanentLactation ? Lang.Permanent : RemainingDays.ToString("F1");
            float doses = EquivalentDrugDoses;
            float tolFactor = GetEffectiveDrugFactor();
            bool showTol = Pawn.health?.hediffSet?.GetFirstHediffOfDef(EMDefOf.EM_Prolactin_Tolerance) != null
                && tolFactor < 0.99f;
            int absorbTicks = WorldComponent_EqualMilkingAbsorptionDelay.GetRemainingTicksForPawn(Pawn);
            string absorbStr = absorbTicks > 0 ? (absorbTicks / 2500f).ToString("F1") : null;
            if (doses > 0f)
            {
                string doseStr = doses.ToString("F1");
                if (showTol && absorbStr != null)
                    lines.Add("EM.TipCycleDoseTolAbsorb".Translate(daysStr, doseStr, tolFactor.ToStringPercent(), absorbStr));
                else if (showTol)
                    lines.Add("EM.TipCycleDoseTol".Translate(daysStr, doseStr, tolFactor.ToStringPercent()));
                else if (absorbStr != null)
                    lines.Add("EM.TipCycleDoseAbsorb".Translate(daysStr, doseStr, absorbStr));
                else
                    lines.Add("EM.TipCycleDose".Translate(daysStr, doseStr));
            }
            else if (absorbStr != null)
                lines.Add("EM.TipCycleAbsorb".Translate(daysStr, absorbStr));
            else
                lines.Add("EM.TipCycle".Translate(daysStr));

            string riskBlock = MilkRiskTipHelper.BuildRiskTipBlock(Pawn);
            if (!string.IsNullOrEmpty(riskBlock))
            {
                lines.Add("");
                lines.Add(riskBlock);
            }

            return lines.Count > 0 ? string.Join("\n", lines) : base.CompTipStringExtra;
            }
            catch (Exception ex)
            {
                Log.Warning($"[MilkCum] HediffWithComps_EqualMilkingLactating.CompTipStringExtra: {ex.Message}");
                return base.CompTipStringExtra;
            }
        }
    }

    /// <summary>括号内「天数 · 满度%」，统一标点。</summary>
    public override string CompLabelInBracketsExtra
    {
        get
        {
            float maxF = Mathf.Max(0.01f, CompEquallyMilkable?.maxFullness ?? 1f);
            float fullness = CompEquallyMilkable != null ? CompEquallyMilkable.Fullness : Charge;
            string pct = (fullness / maxF).ToStringPercent();
            string body = IsPermanentLactation
                ? "EM.TipLabelPermFullness".Translate(Lang.Permanent, pct)
                : "EM.TipLabelDaysFullness".Translate(RemainingDays.ToString("F1"), pct);
            return base.CompLabelInBracketsExtra + body;
        }
    }
    public void SetMilkFullness(float fullness)
    {
        CompEquallyMilkable?.SetFullness(fullness);
        if (fullness < Charge) Parent?.OnGathered(Charge - fullness);
        this.Charge = fullness;
    }
    /// <summary>吸奶/消费后：将 Charge 同步为当前池总满度。triggerGathered 默认 true；逐 tick 吸奶应传 false，避免打满当日 L 刺激。</summary>
    public void SyncChargeFromPool(bool triggerGathered = true)
    {
        float oldCharge = Charge;
        Charge = CompEquallyMilkable != null ? CompEquallyMilkable.Fullness : 0f;
        if (triggerGathered && CompEquallyMilkable != null && oldCharge > Charge)
            Parent?.OnGathered(oldCharge - Charge);
    }
    new public HediffCompProperties_EqualMilkingLactating Props
    {
        get
        {
            return (HediffCompProperties_EqualMilkingLactating)this.props;
        }
    }
}

public class HediffCompProperties_EqualMilkingLactating : HediffCompProperties_Chargeable
{
    public HediffCompProperties_EqualMilkingLactating()
    {
        compClass = typeof(HediffComp_EqualMilkingLactating);
    }
}
