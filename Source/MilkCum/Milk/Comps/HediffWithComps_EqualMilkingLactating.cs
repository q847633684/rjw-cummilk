using MilkCum.Core;
using MilkCum.Milk.Comps;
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
public class HediffWithComps_EqualMilkingLactating : HediffWithComps
{
    /// <summary>Granularity: 4 steps per severity (0.25). Stage table covers 0..MaxSeverityForStages; higher severity uses last stage. maxSteps=81, count=162; if future allows severity>20 (e.g. large dose), display stays at last stage—not a bug, just a note.</summary>
    private const int SeverityStepsPerUnit = 4;
    private const int MaxSeverityForStages = 20;
    private HediffStage[] hediffStages;
    private HediffStage vanillaStage;
    private bool isDirty = true;
    public override HediffStage CurStage => GetCurStage();
    public override int CurStageIndex
    {
        get
        {
            try
            {
                // 与 GetCurStage 同口径：不可挤奶类人走 vanilla 档
                if (!pawn.IsMilkable() && pawn.RaceProps.Humanlike)
                    return 0;
                var comp = pawn.CompEquallyMilkable();
                int raw = GetStageIndex(this.Severity, (comp?.Fullness ?? 0f) >= Mathf.Max(0.01f, comp?.maxFullness ?? 1f));
                // 信息卡/原版会用 CurStageIndex 访问 def.stages[index]，必须落在 [0, def.stages.Count-1]，否则闪退
                if (def.stages == null || def.stages.Count == 0)
                    return 0;
                return Mathf.Min(raw, def.stages.Count - 1);
            }
            catch (Exception ex)
            {
                Log.WarningOnce($"[MilkCum] CurStageIndex failed for {pawn?.LabelShort}: {ex.Message}", Gen.HashCombineInt(pawn?.thingIDNumber ?? 0, 0x4C53));
                return 0;
            }
        }
    }
    public override void PostTick()
    {
        if (isDirty)
        {
            isDirty = false;
            this.GenStages();
        }
        base.PostTick();
        // 放在 base 之后：本 tick 内 CompPostTick 可能改 Severity，收尾再钳制
        if (!pawn.IsMilkable() && pawn.RaceProps.Humanlike && this.Severity > 1f)
            this.Severity = 0.9999f;
    }
    public override bool TryMergeWith(Hediff other)
    {
        if (other == null || other.def != this.def)
            return false;
        this.Severity += other.Severity;
        // 大剂量合并（≥1）：阶段表按整档显示「永久」等，对齐到整数档。
        // 会抹掉原有小数进度（如 1.75→合并 1 → Floor(2.75)=2）；小剂量合并不 Floor，保留进度。
        if (other.Severity >= 1f)
            this.Severity = Mathf.Floor(this.Severity);
        if (other.Severity >= 1f || this.Severity >= 1f)
            this.ageTicks = 0;
        // 水池模型：合并进来的 Severity 也需同步进 L，否则仅吃药走 ingestion postfix 会令 L 增加，调试/基因/其他来源合并会导致 Severity 高但 L 低、产奶流速异常
        if (other.Severity > 0f && comps != null)
        {
            foreach (var c in comps)
                if (c is HediffComp_EqualMilkingLactating comp) { comp.AddFromDrug(other.Severity); break; }
        }
        return true;
    }
    public void SetDirty()
    {
        isDirty = true;
    }
    private HediffComp_EqualMilkingLactating LactatingComp => this.TryGetComp<HediffComp_EqualMilkingLactating>();

    public void OnGathered()
    {
        if (this.Severity < 1f)
            this.Severity = Mathf.Min(1f, this.Severity + 0.5f); // 挤奶时最多推到 1，不直接变永久；永久=成瘾且满足需求不衰减
        LactatingComp?.AddMilkingLStimulus();
    }
    public void OnGathered(float fullness)
    {
        // 吸奶扣掉的池量不是严重度。未满 1 时最多推到 1，已经 ≥1 不再累加。
        if (this.Severity < 1f)
            this.Severity = Mathf.Min(1f, this.Severity + Mathf.Max(0f, fullness));
        LactatingComp?.AddMilkingLStimulus();
    }
    /// <summary>挤奶/吸奶后按被扣量的池侧添加喷乳反射刺激（仅被操作的该侧 R 升高）。stimulusMult 供挤奶台温和/强力。</summary>
    public void OnGatheredLetdownByKeys(IEnumerable<string> drainedKeys, float stimulusMult = 1f)
    {
        if (drainedKeys == null) return;
        var comp = LactatingComp;
        foreach (string key in drainedKeys)
            comp?.AddLetdownReflexStimulus(key, stimulusMult);
    }

    /// <summary>设计原则 5：stages 由 XML 移除，此处 C# 动态生成；capMods 在 GenStage 内设置（当前 Clear 由 EM_LactatingGain 等独立 Hediff 提供能力），避免与 Def 静态阶段冲突。</summary>
    private void GenStages()
    {
        int maxSteps = MaxSeverityForStages * SeverityStepsPerUnit + 1;
        int count = maxSteps * 2;
        if (hediffStages == null || hediffStages.Length != count)
            hediffStages = new HediffStage[count];
        bool isPermanent = this.TryGetComp<HediffComp_EqualMilkingLactating>()?.IsPermanentLactation ?? false;
        for (int i = 0; i < maxSteps; i++)
        {
            float severity = (float)i / SeverityStepsPerUnit;
            GenStage(ref hediffStages[i * 2], severity, false, isPermanent);
            GenStage(ref hediffStages[i * 2 + 1], severity, true, isPermanent);
        }
        this.vanillaStage = new HediffStage { fertilityFactor = 0.05f };
    }
    /// <summary>Stage 名留空；「永久 · 满度%」只由 CompLabelInBracketsExtra 显示，避免与 stage.label 重复。</summary>
    private void GenStage(ref HediffStage stage, float severity, bool isFull, bool isPermanentLactation)
    {
        _ = isPermanentLactation;
        if (stage == null) { stage = new HediffStage(); }
        stage.label = "";
        // 额外饥饿/能量改为由 ExtraNutritionPerDay/GetFlowPerDay 与 Need_Food/Need 补丁 1:1 施加，此处不再用 offset 增加饥饿
        stage.hungerRateFactorOffset = 0f;
        stage.fertilityFactor = EqualMilkingSettings.LactationStageFertilityFactor;
        if (stage.capMods != null) stage.capMods.Clear();
    }
    private int GetStageIndex(float severity, bool isFull)
    {
        int maxStep = MaxSeverityForStages * SeverityStepsPerUnit;
        int step = Mathf.Min((int)(severity * SeverityStepsPerUnit), maxStep);
        return step * 2 + (isFull ? 1 : 0);
    }
    private HediffStage GetCurStage()
    {
        try
        {
            if (this.hediffStages == null || this.hediffStages.Length == 0 || this.hediffStages[0] == null)
                GenStages();
            if (hediffStages == null || hediffStages.Length == 0)
                return vanillaStage ?? (vanillaStage = new HediffStage { fertilityFactor = 0.05f });
            // 只读：Severity 钳制见 PostTick，避免 UI/信息卡 getter 写副作用
            if (!pawn.IsMilkable() && pawn.RaceProps.Humanlike)
                return vanillaStage ?? (vanillaStage = new HediffStage { fertilityFactor = 0.05f });
            var comp = pawn.CompEquallyMilkable();
            int raw = GetStageIndex(this.Severity, (comp?.Fullness ?? 0f) >= Mathf.Max(0.01f, comp?.maxFullness ?? 1f));
            int idx = Mathf.Clamp(raw, 0, hediffStages.Length - 1);
            HediffStage stage = hediffStages[idx];
            if (stage != null)
                stage.fertilityFactor = EqualMilkingSettings.LactationStageFertilityFactor;
            return stage;
        }
        catch (Exception ex)
        {
            Log.WarningOnce($"[MilkCum] GetCurStage failed for {pawn?.LabelShort}: {ex.Message}", Gen.HashCombineInt(pawn?.thingIDNumber ?? 0, 0x4753));
            return vanillaStage ?? (vanillaStage = new HediffStage { fertilityFactor = 0.05f });
        }
    }
    public override bool Visible => pawn.IsMilkable() || pawn.RaceProps.Humanlike; //Milkable or breastfeedable in vanilla.
}
public class HediffComp_EqualMilkingLactating : HediffComp_Lactating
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
    /// <summary>耐受动态：有效耐受 E∈[0,1]，dE/dt = μ·L − ν·E；用于 E_tol 计算。</summary>
    private float effectiveToleranceE;
    /// <summary>药物诱发泌乳累计 tick（不因补药重置 ageTicks）；供长期药物泌乳心情。</summary>
    private int drugLactationAccumulatedTicks;
    /// <summary>上次判定时是否为永久泌乳，用于从非永久变为永久时 SetDirty 刷新阶段名。</summary>
    private bool cachedWasPermanentLactation;

    public CompEquallyMilkable CompEquallyMilkable => this.Pawn.CompEquallyMilkable();
    public HediffWithComps_EqualMilkingLactating Parent => this.parent as HediffWithComps_EqualMilkingLactating;

    /// <summary>剩余天数（游戏日）。dL/dt = -(a+k×L)，a=1/(B_T×E)；炎症开启时 a 再加 η·I，与 GetDailyLactationDecay 同一条 D。精确解 T = (1/k)×ln(1 + k×L/a)。</summary>
    public float RemainingDays
    {
        get
        {
            float L = currentLactationAmount;
            if (L <= 0f) return 0f;
            float eff = GetEffectiveDrugFactor();
            if (eff <= 0f) return 0f;
            float bT = EqualMilkingSettings.GetEffectiveBaseValueTForDecay();
            float a = 1f / (bT * eff);
            if (EqualMilkingSettings.enableInflammationModel)
                a += EqualMilkingSettings.lactationDecayInflammationEta * Mathf.Max(0f, currentInflammation);
            float k = PoolModelConstants.NegativeFeedbackK;
            if (a <= 0f) return 0f;
            if (k <= 0f)
                return L / a;
            float arg = 1f + k * L / a;
            if (arg <= 1f) return 0f;
            return (1f / k) * Mathf.Log(arg);
        }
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
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            currentInflammation = Mathf.Max(0f, currentInflammation);
            effectiveToleranceE = Mathf.Clamp01(effectiveToleranceE);
            drugLactationAccumulatedTicks = Mathf.Max(0, drugLactationAccumulatedTicks);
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
        float badHygiene = Pawn != null ? DubsBadHygieneIntegration.GetHygieneRiskFactorForMastitis(Pawn) : 0f;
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

    /// <summary>四层模型：挤奶/吸奶时 L 微幅刺激，单次与每日带上限。</summary>
    public void AddMilkingLStimulus()
    {
        if (!EqualMilkingSettings.enableInflammationModel) return;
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

    /// <summary>四层模型：当前喷乳反射 R∈[0,1]（用于总览显示）。未启用时返回 1；启用时为各侧 R 的加权平均，无数据时不低于 letdownReflexMin。</summary>
    public float GetLetdownReflex()
    {
        if (!EqualMilkingSettings.enableLetdownReflex) return 1f;
        var entries = Pawn?.GetBreastPoolEntries();
        if ((entries?.Count ?? 0) == 0) return Mathf.Clamp01(EqualMilkingSettings.letdownReflexMin);
        float sumR = 0f;
        int n = 0;
        foreach (var e in entries)
        {
            float r = GetLetdownReflexForSide(e.Key);
            float minR = Mathf.Clamp01(EqualMilkingSettings.letdownReflexMin);
            sumR += Mathf.Max(minR, r);
            n++;
        }
        return n > 0 ? Mathf.Clamp01(sumR / n) : Mathf.Clamp01(EqualMilkingSettings.letdownReflexMin);
    }

    /// <summary>指定侧（poolKey_L / poolKey_R）的 R 值；无记录时返回 0（流速倍率里会与 min 合并）。</summary>
    private float GetLetdownReflexRaw(string sideKey)
    {
        if (string.IsNullOrEmpty(sideKey) || letdownReflexByKey == null || !letdownReflexByKey.TryGetValue(sideKey, out float r))
            return 0f;
        return Mathf.Clamp01(r);
    }

    /// <summary>指定侧的 R，无记录时为 0（用于显示/平均）。</summary>
    public float GetLetdownReflexForSide(string sideKey)
    {
        if (!EqualMilkingSettings.enableLetdownReflex) return 1f;
        return GetLetdownReflexRaw(sideKey);
    }

    /// <summary>
    /// 进水流速的 R 倍率（按侧）：无刺激（无 key）=1。
    /// 加成模式（boost&gt;1）：1+R×(boost−1)，用原始 R、不抬 minR；R≈0 时回到 1（与文档 §12.6 一致）。
    /// 旧模式：倍率=R，衰减后不低于 minR。
    /// </summary>
    public float GetLetdownReflexFlowMultiplier(string sideKey)
    {
        if (!EqualMilkingSettings.enableLetdownReflex) return 1f;
        if (string.IsNullOrEmpty(sideKey) || letdownReflexByKey == null || !letdownReflexByKey.TryGetValue(sideKey, out float rVal))
            return 1f;
        float rRaw = Mathf.Clamp01(rVal);
        float boost = Mathf.Clamp(EqualMilkingSettings.letdownReflexBoostMultiplier, 1f, 3f);
        if (boost > 1f)
        {
            if (rRaw < 1E-5f) return 1f;
            return Mathf.Max(1f, 1f + rRaw * (boost - 1f));
        }
        float minR = Mathf.Clamp01(EqualMilkingSettings.letdownReflexMin);
        return Mathf.Max(minR, rRaw);
    }

    /// <summary>进水流速的 R 倍率（全侧平均，用于总产奶效率一行显示）。</summary>
    public float GetLetdownReflexFlowMultiplier()
    {
        if (!EqualMilkingSettings.enableLetdownReflex) return 1f;
        var entries = Pawn?.GetBreastPoolEntries();
        if ((entries?.Count ?? 0) == 0) return 1f;
        float sum = 0f;
        foreach (var e in entries)
            sum += GetLetdownReflexFlowMultiplier(e.Key);
        return entries.Count > 0 ? sum / entries.Count : 1f;
    }

    /// <summary>四层模型：各侧 R 指数衰减；仅保留当前池中存在的 key，避免字典无限增长。</summary>
    /// <param name="validKeys">可选；UpdateMilkPools 已有 entries 时传入，避免再扫乳池。</param>
    public void DecayLetdownReflex(float deltaTMinutes, HashSet<string> validKeys = null)
    {
        if (!EqualMilkingSettings.enableLetdownReflex || deltaTMinutes <= 0f) return;
        if (letdownReflexByKey == null || letdownReflexByKey.Count == 0) return;
        float lambda = Mathf.Max(0.001f, EqualMilkingSettings.letdownReflexDecayLambda);
        bool boostMode = EqualMilkingSettings.letdownReflexBoostMultiplier > 1f;
        float minR = Mathf.Clamp01(EqualMilkingSettings.letdownReflexMin);
        validKeys ??= Pawn?.GetBreastPoolEntries()?.Select(e => e.Key).ToHashSet();
        var keys = letdownReflexByKey.Keys.ToList();
        var toRemove = new List<string>();
        foreach (string key in keys)
        {
            if (validKeys != null && !validKeys.Contains(key))
            {
                toRemove.Add(key);
                continue;
            }
            float r = letdownReflexByKey[key] * Mathf.Exp(-lambda * deltaTMinutes);
            if (!boostMode && minR >= 1E-5f && r < minR) r = minR;
            if (r < 1E-5f)
            {
                // 加成模式：清掉 key，使倍率回到「无刺激=1」；旧模式保留 0 亦可
                toRemove.Add(key);
                continue;
            }
            letdownReflexByKey[key] = r;
        }
        foreach (string key in toRemove)
            letdownReflexByKey.Remove(key);
    }

    /// <summary>四层模型：挤奶/吸奶刺激该侧，R += ΔR，Clamp 至 1。stimulusMult 乘在 ΔR 上（温和台 &gt;1，强力台 &lt;1）。</summary>
    public void AddLetdownReflexStimulus(string sideKey, float stimulusMult = 1f)
    {
        if (!EqualMilkingSettings.enableLetdownReflex || string.IsNullOrEmpty(sideKey)) return;
        letdownReflexByKey ??= new Dictionary<string, float>();
        float deltaR = Mathf.Clamp(EqualMilkingSettings.letdownReflexStimulusDeltaR, 0f, 1f);
        deltaR *= Pawn.GetLetdownStimulusGeneMultiplier();
        if (EMDefOf.EM_RitualLetdownBoost != null && Pawn.health?.hediffSet?.HasHediff(EMDefOf.EM_RitualLetdownBoost) == true)
            deltaR *= 1.5f;
        deltaR *= Mathf.Max(0f, stimulusMult);
        float r = GetLetdownReflexRaw(sideKey);
        letdownReflexByKey[sideKey] = Mathf.Min(1f, r + Mathf.Clamp(deltaR, 0f, 1f));
    }

    /// <summary>对当前所有池侧施加一次喷乳刺激（仪式等）；scale 乘在设置 ΔR 上。</summary>
    public void ApplyLetdownStimulusToAllSides(float scale = 1f)
    {
        if (!EqualMilkingSettings.enableLetdownReflex || scale <= 0f) return;
        var entries = Pawn?.GetBreastPoolEntries();
        if (entries == null) return;
        letdownReflexByKey ??= new Dictionary<string, float>();
        float deltaR = Mathf.Clamp(EqualMilkingSettings.letdownReflexStimulusDeltaR * scale, 0f, 1f);
        deltaR *= Pawn.GetLetdownStimulusGeneMultiplier();
        foreach (var e in entries)
        {
            if (string.IsNullOrEmpty(e.Key)) continue;
            float r = GetLetdownReflexRaw(e.Key);
            letdownReflexByKey[e.Key] = Mathf.Min(1f, r + deltaR);
        }
    }

    /// <summary>归一化基础值 = 总容量（规格：基础值 = 总容量），当前实现为 1。</summary>
    public static float GetBaseValueNormalized(Pawn pawn = null) => 1f;

    /// <summary>有效药效系数：统一使用 EqualMilkingSettings.GetProlactinToleranceFactor。</summary>
    public float GetEffectiveDrugFactor()
    {
        return EqualMilkingSettings.GetProlactinToleranceFactor(Pawn);
    }

    /// <summary>流速因子显示用：整数显示为 "1"，否则保留 1～2 位小数。</summary>
    private static string FormatFlowFactor(float v)
    {
        if (float.IsNaN(v) || float.IsInfinity(v)) return "0";
        if (Mathf.Approximately(v, Mathf.Floor(v))) return ((int)v).ToString();
        return v <= 10f ? v.ToString("F2").TrimEnd('0').TrimEnd('.') : v.ToString("F1");
    }

    /// <summary>每日衰减 D(L,E) = 1/(B_T×E) + k×L + η·I（启用炎症时）。B_T 由设置反推。</summary>
    public float GetDailyLactationDecay(float lactationAmount)
    {
        float eff = GetEffectiveDrugFactor();
        if (eff <= 0f) return 0f;
        float bT = EqualMilkingSettings.GetEffectiveBaseValueTForDecay();
        float D = 1f / (bT * eff) + PoolModelConstants.NegativeFeedbackK * lactationAmount;
        if (EqualMilkingSettings.enableInflammationModel)
            D += EqualMilkingSettings.lactationDecayInflammationEta * Mathf.Max(0f, currentInflammation);
        return D;
    }

    /// <summary>当前 L 下的每日衰减（用于显示）。</summary>
    public float GetDailyLactationDecay() => GetDailyLactationDecay(currentLactationAmount);

    /// <summary>吃药时进水：ΔL = Δs × C_dose。Δs 为本次实际生效的 Lactating 严重度增量（已包含一次耐受削弱）。允许负值校正，但 L 不下穿 0。</summary>
    public void AddFromDrug(float deltaSeverity)
    {
        currentLactationAmount = Mathf.Max(0f, currentLactationAmount + deltaSeverity * PoolModelConstants.DoseToLFactor);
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
                float dailyDecay = GetDailyLactationDecay(currentLactationAmount) * step;
                currentLactationAmount = Mathf.Max(0f, currentLactationAmount - dailyDecay);
                if (currentLactationAmount < PoolModelConstants.LactationEndEpsilon)
                    currentLactationAmount = 0f;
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
    /// <summary>当前产奶流速（池单位/天）= 左池流速 + 右池流速；与 CompEquallyMilkable 一致。启用四层时：驱动可用 D_eff=L·H(L)，再乘 PressureFactor(P)×R（见 Docs 第十二节）。</summary>
    internal float GetFlowPerDay()
    {
        var b = GetFlowPerDayBreakdown();
        return b.TotalFlow;
    }

    /// <summary>产奶流速拆解：总流速与各乘数因子，用于悬停显示「产奶效率：1(300%)/天」及「驱动×1 饥饿×1 状态×1 …」。</summary>
    internal FlowBreakdown GetFlowPerDayBreakdown()
    {
        var r = new FlowBreakdown();
        if (CompEquallyMilkable == null) return r;
        float maxF = Mathf.Max(0.001f, CompEquallyMilkable.maxFullness);
        float fullness = CompEquallyMilkable.Fullness;
        float hungerFactor = PawnUtility.BodyResourceGrowthSpeed(Pawn);
        if (currentLactationAmount <= 0f || hungerFactor <= 0f) return r;
        r.Drive = EqualMilkingSettings.GetEffectiveDrive(currentLactationAmount);
        r.Hunger = hungerFactor;
        r.Conditions = Pawn.GetMilkFlowMultiplierFromConditions();
        r.Genes = Pawn.GetMilkFlowMultiplierFromGenes();
        r.Setting = EqualMilkingSettings.defaultFlowMultiplierForHumanlike;
        r.Menstruation = MenstruationIntegration.GetFlowMultiplier(Pawn);
        r.Gonadz = GonadzIntegration.GetEstrogenFlowMultiplier(Pawn);
        float flowLeftMult = Pawn.GetMilkFlowMultiplierFromRJW_Left();
        float flowRightMult = Pawn.GetMilkFlowMultiplierFromRJW_Right();
        r.RjwSum = flowLeftMult + flowRightMult;
        float flow = r.Drive * r.Hunger * r.Conditions * r.Genes * r.Setting * r.Menstruation * r.Gonadz * r.RjwSum;
        var entries = Pawn.GetBreastPoolEntries();
        var milkComp = CompEquallyMilkable;
        // 压力、喷乳反射、状态（如乳腺炎）均按「哪对乳房的哪一侧」分别计算
        if (entries.Count > 0 && milkComp != null)
        {
            float baseWithoutConditions = r.Drive * r.Hunger * r.Genes * r.Setting * r.Menstruation * r.Gonadz;
            float flowWithAllFactors = 0f;
            float sumWeightedLetdown = 0f;
            float sumWeightedPressure = 0f;
            // Conditions 加权：权重不含 conditions 本身，否则 sum(w·C)/sum(w·C) 恒≈1
            float sumWeightForConditions = 0f;
            float sumWeightedConditions = 0f;
            float baseMax = entries.Sum(e => e.Capacity);
            float adaptMult = milkComp.GetAdaptationCapacityMultiplier(baseMax);
            r.SideWeights = new List<(string key, float weight, float flowMult)>(entries.Count);
            foreach (var e in entries)
            {
                float conditionsE = Pawn.GetConditionsForSide(e.Key);
                float stretch = e.Capacity * adaptMult * PoolModelConstants.StretchCapFactor;
                float fullE = milkComp.GetFullnessForKey(e.Key);
                float pressureE = EqualMilkingSettings.enablePressureFactor
                    ? EqualMilkingSettings.GetPressureFactor(fullE / Mathf.Max(0.001f, stretch))
                    : (fullE >= stretch ? 0f : 1f);
                float letdownE = EqualMilkingSettings.enableLetdownReflex ? GetLetdownReflexFlowMultiplier(e.Key) : 1f;
                float weightSansConditions = e.FlowMultiplier * pressureE * letdownE;
                float contrib = conditionsE * weightSansConditions;
                flowWithAllFactors += contrib;
                sumWeightedLetdown += e.FlowMultiplier * letdownE;
                sumWeightedPressure += e.FlowMultiplier * pressureE * letdownE;
                sumWeightForConditions += weightSansConditions;
                sumWeightedConditions += weightSansConditions * conditionsE;
                r.SideWeights.Add((e.Key, contrib, e.FlowMultiplier));
            }
            float stretchTotal = milkComp.GetStretchTotalCapacity(entries, adaptMult);
            r.Pressure = sumWeightedLetdown >= 1E-5f ? sumWeightedPressure / sumWeightedLetdown : (EqualMilkingSettings.enablePressureFactor ? EqualMilkingSettings.GetPressureFactor(fullness / Mathf.Max(0.001f, stretchTotal)) : (fullness >= stretchTotal ? 0f : 1f));
            r.Letdown = r.RjwSum >= 1E-5f ? sumWeightedLetdown / r.RjwSum : (EqualMilkingSettings.enableLetdownReflex ? GetLetdownReflexFlowMultiplier() : 1f);
            r.Conditions = sumWeightForConditions >= 1E-5f ? sumWeightedConditions / sumWeightForConditions : r.Conditions;
            if (flowWithAllFactors >= 1E-5f)
                flow = baseWithoutConditions * flowWithAllFactors;
            else
            {
                float basePerDayFallback = r.Drive * r.Hunger * r.Conditions * r.Genes * r.Setting * r.Menstruation * r.Gonadz;
                flow = basePerDayFallback * r.RjwSum;
                // 回退支与实装一致：关压力时按撑大硬顶停，不用 maxFullness
                if (!EqualMilkingSettings.enablePressureFactor && fullness >= stretchTotal) flow = 0f;
                else if (EqualMilkingSettings.enablePressureFactor) flow *= r.Pressure;
                if (EqualMilkingSettings.enableLetdownReflex) flow *= r.Letdown;
            }
        }
        else
        {
            float stretchTotal = milkComp != null ? milkComp.GetStretchTotalCapacity() : maxF;
            float basePerDay = r.Drive * r.Hunger * r.Conditions * r.Genes * r.Setting * r.Menstruation * r.Gonadz;
            if (EqualMilkingSettings.enablePressureFactor)
            {
                r.Pressure = EqualMilkingSettings.GetPressureFactor(fullness / Mathf.Max(0.001f, stretchTotal));
                flow = basePerDay * r.RjwSum * r.Pressure;
            }
            else
            {
                r.Pressure = fullness >= stretchTotal ? 0f : 1f;
                flow = fullness >= stretchTotal ? 0f : basePerDay * r.RjwSum;
            }
            r.Letdown = EqualMilkingSettings.enableLetdownReflex ? GetLetdownReflexFlowMultiplier() : 1f;
            if (EqualMilkingSettings.enableLetdownReflex) flow *= r.Letdown;
        }
        r.TotalFlow = flow;
        return r;
    }

    /// <summary>产奶流速拆解：总流速与各乘数因子（与 GetFlowPerDay 一致），用于 UI 显示。</summary>
    public struct FlowBreakdown
    {
        public float TotalFlow;
        public float Drive;
        public float Hunger;
        public float Conditions;
        public float Genes;
        public float Setting;
        public float Menstruation;
        public float Gonadz;
        public float RjwSum;
        public float Pressure;
        public float Letdown;
        /// <summary>各侧权重（conditions×flow×pressure×letdown）与流速倍率；供分对分配总流速，避免再扫一遍。</summary>
        public List<(string key, float weight, float flowMult)> SideWeights;
    }

    /// <summary>健康页乳房行悬停：构建单侧（左或右）产奶效率的因子拆解行；状态、压力、喷乳反射按该侧显示（null 时用总览 b 的值）。</summary>
    public static string BuildBreastEfficiencyFactorLine(FlowBreakdown b, float sideMult, bool leftSide, float? letdownForSide = null, float? pressureForSide = null, float? conditionsForSide = null)
    {
        float letdown = letdownForSide ?? b.Letdown;
        float pressure = pressureForSide ?? b.Pressure;
        float conditions = conditionsForSide ?? b.Conditions;
        var parts = new List<string>();
        parts.Add("EM.MilkFlowFactorItem".Translate("EM.MilkFlowDrive".Translate(), FormatFlowFactor(b.Drive)));
        parts.Add("EM.MilkFlowFactorItem".Translate("EM.MilkFlowHunger".Translate(), FormatFlowFactor(b.Hunger)));
        parts.Add("EM.MilkFlowFactorItem".Translate("EM.MilkFlowConditions".Translate(), FormatFlowFactor(conditions)));
        parts.Add("EM.MilkFlowFactorItem".Translate("EM.MilkFlowGenes".Translate(), FormatFlowFactor(b.Genes)));
        parts.Add("EM.MilkFlowFactorItem".Translate("EM.MilkFlowSetting".Translate(), FormatFlowFactor(b.Setting)));
        parts.Add("EM.MilkFlowFactorItem".Translate("EM.MilkFlowMenstruation".Translate(), FormatFlowFactor(b.Menstruation)));
        parts.Add("EM.MilkFlowFactorItem".Translate("EM.MilkFlowGonadz".Translate(), FormatFlowFactor(b.Gonadz)));
        parts.Add("EM.MilkFlowFactorItem".Translate(leftSide ? "EM.PoolLeftBreast".Translate() : "EM.PoolRightBreast".Translate(), FormatFlowFactor(sideMult)));
        parts.Add("EM.MilkFlowFactorItem".Translate("EM.MilkFlowPressure".Translate(), FormatFlowFactor(pressure)));
        parts.Add("EM.MilkFlowFactorItem".Translate("EM.MilkFlowLetdown".Translate(), FormatFlowFactor(letdown)));
        return string.Join(" ", parts);
    }

    /// <summary>健康页乳房悬停 DevMode：返回「生产机制」顺序的因子行（乳房体积、基因、设置、月经、Gonadz、状态、驱动、饥饿、压力、喷乳反射）。</summary>
    public static System.Collections.Generic.List<string> BuildBreastEfficiencyFactorLinesForDevMode(FlowBreakdown b, float sideMult, bool leftSide, float? letdownForSide = null, float? pressureForSide = null, float? conditionsForSide = null)
    {
        float letdown = letdownForSide ?? b.Letdown;
        float pressure = pressureForSide ?? b.Pressure;
        float conditions = conditionsForSide ?? b.Conditions;
        var list = new System.Collections.Generic.List<string>();
        list.Add("EM.MilkFlowFactorLine".Translate("EM.MilkFlowBreastVolume".Translate(), FormatFlowFactor(sideMult)));
        list.Add("EM.MilkFlowFactorLine".Translate("EM.MilkFlowGenes".Translate(), FormatFlowFactor(b.Genes)));
        list.Add("EM.MilkFlowFactorLine".Translate("EM.MilkFlowSetting".Translate(), FormatFlowFactor(b.Setting)));
        list.Add("EM.MilkFlowFactorLine".Translate("EM.MilkFlowMenstruation".Translate(), FormatFlowFactor(b.Menstruation)));
        list.Add("EM.MilkFlowFactorLine".Translate("EM.MilkFlowGonadz".Translate(), FormatFlowFactor(b.Gonadz)));
        list.Add("EM.MilkFlowFactorLine".Translate("EM.MilkFlowConditions".Translate(), FormatFlowFactor(conditions)));
        list.Add("EM.MilkFlowFactorLine".Translate("EM.MilkFlowDrive".Translate(), FormatFlowFactor(b.Drive)));
        list.Add("EM.MilkFlowFactorLine".Translate("EM.MilkFlowHunger".Translate(), FormatFlowFactor(b.Hunger)));
        list.Add("EM.MilkFlowFactorLine".Translate("EM.MilkFlowPressure".Translate(), FormatFlowFactor(pressure)));
        list.Add("EM.MilkFlowFactorLine".Translate("EM.MilkFlowLetdown".Translate(), FormatFlowFactor(letdown)));
        return list;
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

    /// <summary>流速非 1.0 因子短注（|x-1|≥0.02）。Setting 故意省略，避免默认 ×2 常驻。</summary>
    private static string BuildFlowModSummary(FlowBreakdown b)
    {
        var parts = new List<string>();
        void AddIf(string key, float v)
        {
            if (Mathf.Abs(v - 1f) < 0.02f) return;
            parts.Add("EM.TipModItem".Translate(key.Translate(), FormatFlowFactor(v)));
        }
        AddIf("EM.TipModHunger", b.Hunger);
        AddIf("EM.TipModLetdown", b.Letdown);
        AddIf("EM.TipModPressure", b.Pressure);
        AddIf("EM.TipModConditions", b.Conditions);
        AddIf("EM.TipModGenes", b.Genes);
        AddIf("EM.TipModMenstruation", b.Menstruation);
        AddIf("EM.TipModGonadz", b.Gonadz);
        return parts.Count == 0 ? null : string.Join(" · ", parts);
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
    public override string CompDebugString()
    {
        StringBuilder stringBuilder = new();
        stringBuilder.Append(base.CompDebugString());
        if (!base.Pawn.Dead)
        {
            stringBuilder.AppendLine("remainingDays(computed): " + RemainingDays.ToString("F2"));
            stringBuilder.AppendLine("currentLactationAmount(L): " + currentLactationAmount.ToString("F3"));
            stringBuilder.AppendLine("dailyLactationDecay(D): " + GetDailyLactationDecay().ToString("F3"));
            stringBuilder.AppendLine("effectiveDrugFactor(E): " + GetEffectiveDrugFactor().ToString("F3"));
            if (CompEquallyMilkable != null)
            {
                stringBuilder.AppendLine("pool L: " + CompEquallyMilkable.LeftFullness.ToString("F3") + " R: " + CompEquallyMilkable.RightFullness.ToString("F3"));
                stringBuilder.AppendLine("overflowAccumulator: " + CompEquallyMilkable.OverflowAccumulator.ToString("F3"));
            }
            if (Pawn?.RaceProps?.Humanlike == true)
            {
                float hygieneRisk = DubsBadHygieneIntegration.GetHygieneRiskFactorForMastitis(Pawn);
                stringBuilder.AppendLine("hygieneRisk(mastitis): " + hygieneRisk.ToString("F2"));
            }
        }
        return stringBuilder.ToString().TrimEndNewlines();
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
