using System.Collections.Generic;
using System.Linq;
using MilkCum.Core;
using MilkCum.Milk.Data;
using MilkCum.Milk.Helpers;
using MilkCum.Milk.Jobs;
using RimWorld;
using rjw;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Comps;
public class CompEquallyMilkable : CompMilkable
{
    protected Pawn Pawn => parent as Pawn;
    /// <summary>产出周期已移除，挤奶间隔固定为 1 天（水池模型不依赖此值）。</summary>
    protected override int GatherResourcesIntervalDays => 1;
    protected override int ResourceAmount => (int)Pawn.MilkAmount();
    protected override ThingDef ResourceDef => Pawn.MilkDef();
    protected virtual float fResourceAmount => Pawn.MilkAmount();
    public float breastfedAmount = 0f;
    public float maxFullness = 1f;

    /// <summary>水池模型：左乳水位（0～左乳容量），与右乳合计 0～maxFullness；总容量 = 左+右（正常人 1+1=2）。由 SyncLeftRightFromBreastFullness 从 breastFullness 汇总。</summary>
    private float leftFullness;
    /// <summary>水池模型：右乳水位（0～右乳基础容量），与左乳合计 0～maxFullness。</summary>
    private float rightFullness;
    /// <summary>按单乳 key（Part.def.defName 或 defName_L/R）的水位，用于左1/右1/左2/右2 独立进水与展示。有则优先；无则从 left/right 反推。</summary>
    private Dictionary<string, float> breastFullness = new Dictionary<string, float>();

    /// <summary>当前总奶量（0~maxFullness），双池时 = leftFullness + rightFullness；对外只读。</summary>
    public new float Fullness => leftFullness + rightFullness;
    public float LeftFullness => leftFullness;
    public float RightFullness => rightFullness;
    private MilkSettings milkSettings = null;
    public MilkSettings MilkSettings
    {
        get
        {
            if (milkSettings == null)
                EnsureMilkSettings();
            return milkSettings;
        }
    }

    /// <summary>保证逐人权限对象存在（派系来宾等 GetDefaultMilkSetting 可能为 null 时仍用默认全开）。</summary>
    public void EnsureMilkSettings()
    {
        if (milkSettings != null) return;
        if (parent is Pawn pawn)
            milkSettings = pawn.GetDefaultMilkSetting() ?? new MilkSettings();
        else
            milkSettings = new MilkSettings();
    }
    /// <summary>谁可吸奶（嘴）。首次女性预填子女+配偶；之后空=禁止他人吸。</summary>
    internal List<Pawn> allowedSucklers = new();
    /// <summary>谁可徒手挤奶。</summary>
    internal List<Pawn> allowedHandMilkers = new();
    /// <summary>谁可用挤奶台挤奶。</summary>
    internal List<Pawn> allowedMachineMilkers = new();
    /// <summary>谁可吃奶/精液制品。空=仅自己。见 7.4。</summary>
    internal List<Pawn> allowedConsumers = new();
    /// <summary>是否已做过吸奶名单默认预填；为 true 后空名单不再回填。</summary>
    private bool sucklersDefaultsApplied;
    private int updateTick = 0;
    private bool cachedActive = false;
    /// <summary>满池溢出：累计溢出量，达到阈值时生成地面污物（不扣水位）。</summary>
    private float overflowAccumulator = 0f;
    /// <summary>10.8-6：最近一次被挤奶的游戏 tick，用于「长时间未挤奶」心情判定。</summary>
    private int lastGatheredTick = -1;
    /// <summary>规格：连续满池（Fullness≥95% maxFullness）的 tick 数，用于乳腺炎/堵塞触发。</summary>
    private int ticksFullPool;
    /// <summary>3.3 满池事件：上次发送「需要挤奶」信件的 tick，避免刷屏。</summary>
    private int lastFullPoolLetterTick = -1;
    /// <summary>四层模型（阶段3.2）：组织适应导致的容量增量 ≥0，maxFullness = 基础容量 + 本值。</summary>
    private float capacityAdaptation;
    /// <summary>2.3：药物泌乳状态缓存；仅状态变化时增删 EM_LactatingGain，检查间隔 60 tick。</summary>
    private bool cachedWasLactatingWithDrugInduced = false;
    /// <summary>满池溢出累计量（仅 Debug 显示用）。</summary>
    internal float OverflowAccumulator => overflowAccumulator;
    /// <summary>连续满池 tick，供风险提示（≥60000 参与乳腺炎）。</summary>
    public int TicksFullPool => ticksFullPool;
    /// <summary>最近一次吸奶/亲喂 Drain 对应的奶质量（会话态，不入档）；供 BreastfeedFinishAction 与 Gather 同口径。</summary>
    public float lastSuckleMilkQuality = -1f;
    /// <summary>挤奶后组织适应 θ 会话倍率（至 gatherAdaptBiasUntilTick）。</summary>
    float gatherAdaptThetaMult = 1f;
    int gatherAdaptBiasUntilTick = -1;

    /// <summary>分娩触发泌乳的 tick；&lt;0 表示非产后初乳窗。</summary>
    public int lactationBirthTick = -1;
    /// <summary>温和退奶流速系数 1→0.05。</summary>
    public float weaningFactor = 1f;
    public float undrainedDayAccum;
    public float gentleReliefDayAccum;
    public float hardEngorgeDayAccum;
    /// <summary>战乱应激 0~1。</summary>
    public float combatStress;
    public bool lastGatherWasGentle;
    /// <summary>Batch 2：上次伴侣陪护 tick。</summary>
    public int lastSocialComfortTick = -1;
    /// <summary>Batch 2：上次乳腺照护 tick。</summary>
    public int lastBreastCareTick = -1;
    /// <summary>Batch 2：对 nursingBondPartnerId 的依恋累计点。</summary>
    public int nursingBondPoints;
    public int nursingBondPartnerId = -1;
    /// <summary>便携泵开着时的促泌窗（TicksGame 截止，不入档）。</summary>
    public int portablePumpStimUntilTick = -1;
    public bool PortablePumpStimActive =>
        Find.TickManager != null && Find.TickManager.TicksGame <= portablePumpStimUntilTick;

    /// <summary>组织适应容量增量（只读）；雕塑周期等可 AddCapacityAdaptation。</summary>
    public float CapacityAdaptation => capacityAdaptation;

    /// <summary>一次性提高适应容量（钳制到设置上限）。</summary>
    public void AddCapacityAdaptation(float amount)
    {
        if (amount <= 0f) return;
        float baseMax = Mathf.Max(0.01f, Pawn?.GetBreastPoolEntries()?.Sum(e => e.Capacity) ?? maxFullness);
        float capMax = baseMax * Mathf.Max(0f, EqualMilkingSettings.adaptationCapMaxRatio);
        capacityAdaptation = Mathf.Clamp(capacityAdaptation + amount, 0f, capMax);
        maxFullness = baseMax + capacityAdaptation;
    }

    /// <summary>组织适应后各侧容量乘数；条目 Capacity 为基因后基础，本乘数把适应摊进进水/撑大。</summary>
    public float GetAdaptationCapacityMultiplier()
    {
        var entries = Pawn?.GetBreastPoolEntries();
        float baseMax = entries != null && entries.Count > 0 ? entries.Sum(e => e.Capacity) : 0f;
        return GetAdaptationCapacityMultiplier(baseMax);
    }

    /// <summary>已有 baseMax（各侧 Capacity 之和）时避免再扫一遍乳池条目。</summary>
    public float GetAdaptationCapacityMultiplier(float baseMax)
    {
        if (baseMax < 0.01f) return 1f;
        return Mathf.Max(1f, (baseMax + Mathf.Max(0f, capacityAdaptation)) / baseMax);
    }

    /// <summary>撑大硬顶总容量（含组织适应摊入后的各侧 × StretchCapFactor）。</summary>
    public float GetStretchTotalCapacity()
    {
        var entries = Pawn?.GetBreastPoolEntries();
        if (entries == null || entries.Count == 0)
            return Mathf.Max(0.01f, maxFullness * PoolModelConstants.StretchCapFactor);
        float baseMax = entries.Sum(e => e.Capacity);
        return GetStretchTotalCapacity(entries, GetAdaptationCapacityMultiplier(baseMax));
    }

    /// <summary>已有 entries / adaptMult 时避免再扫乳池。</summary>
    public float GetStretchTotalCapacity(IReadOnlyList<BreastPoolEntry> entries, float adaptMult)
    {
        if (entries == null || entries.Count == 0)
            return Mathf.Max(0.01f, maxFullness * PoolModelConstants.StretchCapFactor);
        float sum = 0f;
        for (int i = 0; i < entries.Count; i++)
            sum += entries[i].Capacity * adaptMult * PoolModelConstants.StretchCapFactor;
        return sum;
    }

    /// <summary>舒适满阈值（胀满 hediff / ticksFullPool）：0.95 × maxFullness（含适应，不含撑大）。</summary>
    public float ComfortFullThreshold => 0.95f * maxFullness;

    /// <summary>扣粮/悬停「池满停产」：已达撑大硬顶，且关压力（开压力时硬顶后仍有微量溢出产奶，继续扣粮）。</summary>
    public bool IsPoolFullForNutrition()
    {
        if (Fullness < GetStretchTotalCapacity() - 1E-4f) return false;
        return !EqualMilkingSettings.enablePressureFactor;
    }

    /// <summary>按 key 取该乳当前水位，用于健康页悬停等；无该 key 时返回 0。</summary>
    public float GetFullnessForKey(string key)
    {
        if (string.IsNullOrEmpty(key) || breastFullness == null) return 0f;
        return breastFullness.TryGetValue(key, out float v) ? v : 0f;
    }

    /// <summary>最近一次 UpdateMilkPools 按实际 deltaTicks 折算的回缩营养/天；同 tick 内 Tooltip 直读。</summary>
    private float cachedReabsorbNutritionPerDay;
    private int cachedReabsorbTick = -1;

    /// <summary>回缩保留系数（每 60 tick 一步）：(1−ShrinkPerStep)×健康度。</summary>
    private static float GetShrinkRetentionPerStep(Pawn pawn)
    {
        float healthPercent = 1f;
        if (pawn?.health?.summaryHealth != null)
            healthPercent = Mathf.Clamp(pawn.health.summaryHealth.SummaryHealthPercent, 0.2f, 1f);
        return (1f - PoolModelConstants.ShrinkPerStep) * healthPercent;
    }

    /// <summary>一步回缩会从超基础容量部分吸回的池单位量（未乘营养系数）。</summary>
    private float ComputeReabsorbPoolThisStep(IReadOnlyList<BreastPoolEntry> entries, float adaptMult, float shrinkFactor)
    {
        if (breastFullness == null || entries == null || entries.Count == 0) return 0f;
        float reabsorbed = 0f;
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (!breastFullness.TryGetValue(e.Key, out float cur)) continue;
            float baseCap = e.Capacity * adaptMult;
            if (cur <= baseCap) continue;
            float next = baseCap + (cur - baseCap) * shrinkFactor;
            reabsorbed += cur - next;
        }
        return reabsorbed;
    }

    /// <summary>回缩吸收：超基础容量部分回缩折算为每日补充营养。同 tick 内优先用 UpdateMilkPools 缓存（含 LOD 步进）。</summary>
    public float GetReabsorbedNutritionPerDay()
    {
        if (!EqualMilkingSettings.reabsorbNutritionEnabled || Pawn == null || breastFullness == null) return 0f;
        if (cachedReabsorbTick == Find.TickManager.TicksGame)
            return cachedReabsorbNutritionPerDay;
        var entries = Pawn.GetBreastPoolEntries();
        if (entries.Count == 0) return 0f;
        float baseMax = entries.Sum(e => e.Capacity);
        float adaptMult = GetAdaptationCapacityMultiplier(baseMax);
        float retention = GetShrinkRetentionPerStep(Pawn);
        float reabsorbedPoolPerStep = ComputeReabsorbPoolThisStep(entries, adaptMult, retention);
        if (reabsorbedPoolPerStep <= 0f) return 0f;
        return reabsorbedPoolPerStep * (60000f / 60f) * MilkNutrition.PerPoolUnit(Pawn)
            * Mathf.Clamp01(EqualMilkingSettings.reabsorbNutritionEfficiency);
    }

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        EnsureAllowedLists();
        EnsureMilkSettings();
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref breastfedAmount, "BreastfedAmount", 0f);
        Scribe_Values.Look(ref leftFullness, "PoolLeftFullness", 0f);
        Scribe_Values.Look(ref rightFullness, "PoolRightFullness", 0f);
        Scribe_Values.Look(ref overflowAccumulator, "PoolOverflowAccumulator", 0f);
        Scribe_Values.Look(ref lastGatheredTick, "PoolLastGatheredTick", -1);
        Scribe_Values.Look(ref ticksFullPool, "PoolTicksFull", 0);
        Scribe_Values.Look(ref lastFullPoolLetterTick, "PoolLastFullPoolLetterTick", -1);
        Scribe_Values.Look(ref capacityAdaptation, "EM.CapacityAdaptation", 0f);
        Scribe_Values.Look(ref lactationBirthTick, "EM.LactationBirthTick", -1);
        Scribe_Values.Look(ref weaningFactor, "EM.WeaningFactor", 1f);
        Scribe_Values.Look(ref undrainedDayAccum, "EM.UndrainedDayAccum", 0f);
        Scribe_Values.Look(ref gentleReliefDayAccum, "EM.GentleReliefDayAccum", 0f);
        Scribe_Values.Look(ref hardEngorgeDayAccum, "EM.HardEngorgeDayAccum", 0f);
        Scribe_Values.Look(ref combatStress, "EM.CombatStress", 0f);
        Scribe_Values.Look(ref lastGatherWasGentle, "EM.LastGatherWasGentle", false);
        Scribe_Values.Look(ref lastSocialComfortTick, "EM.LastSocialComfortTick", -1);
        Scribe_Values.Look(ref lastBreastCareTick, "EM.LastBreastCareTick", -1);
        Scribe_Values.Look(ref nursingBondPoints, "EM.NursingBondPoints", 0);
        Scribe_Values.Look(ref nursingBondPartnerId, "EM.NursingBondPartnerId", -1);
        List<string> breastKeys = (Scribe.mode == LoadSaveMode.Saving && breastFullness != null)
            ? breastFullness.Keys.ToList()
            : new List<string>();
        List<float> breastVals = (Scribe.mode == LoadSaveMode.Saving && breastFullness != null)
            ? breastFullness.Values.ToList()
            : new List<float>();
        Scribe_Collections.Look(ref breastKeys, "BreastFullnessKeys", LookMode.Value);
        Scribe_Collections.Look(ref breastVals, "BreastFullnessValues", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            breastFullness ??= new Dictionary<string, float>();
            breastFullness.Clear();
            if (breastKeys != null && breastVals != null && breastKeys.Count == breastVals.Count)
            {
                for (int i = 0; i < breastKeys.Count; i++)
                    if (!string.IsNullOrEmpty(breastKeys[i]))
                        breastFullness[breastKeys[i]] = breastVals[i];
            }
            // 胸部 Hediff 读档顺序不保证：有字典水位时再汇总；条目暂空则保留已 scribe 的 left/right
            SyncLeftRightFromBreastFullness();
        }
        Scribe_Deep.Look(ref milkSettings, "MilkSettings");
        Scribe_Collections.Look(ref allowedSucklers, "AllowedSucklers", LookMode.Reference);
        Scribe_Collections.Look(ref allowedHandMilkers, "AllowedHandMilkers", LookMode.Reference);
        Scribe_Collections.Look(ref allowedMachineMilkers, "AllowedMachineMilkers", LookMode.Reference);
        Scribe_Collections.Look(ref allowedConsumers, "AllowedConsumers", LookMode.Reference);
        Scribe_Values.Look(ref sucklersDefaultsApplied, "SucklersDefaultsApplied", false);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            // lastGatheredTick<0 表示从未挤过，留给可挤残量判定与心情；勿填成「刚挤过」
            EnsureAllowedLists();
        }
        SyncBaseFullness();
    }

    /// <summary>10.8-6：最近一次被挤奶的游戏 tick；供 ThoughtWorker_LongTimeNotMilked 使用。</summary>
    public int LastGatheredTick => lastGatheredTick;

    /// <summary>
    /// 同步基类 fullness：原版 ActiveAndFull 为「Active &amp;&amp; fullness≥1」且不可 override，
    /// 故将「可挤就绪」编码为 fullness≥1，未就绪时写入 &lt;1 的相对进度。池真实水位仍用 Fullness/left/right。
    /// </summary>
    private void SyncBaseFullness()
    {
        float cur = leftFullness + rightFullness;
        float maxF = Mathf.Max(0.01f, maxFullness);
        float minG = PoolModelConstants.MinGatherablePool;
        float primary = Mathf.Max(minG, Mathf.Min(1f, maxF * PoolModelConstants.MilkReadyNearlyFullRatio));
        // 与 IsMilkReadyToGather 同口径；勿用「maxF>1 && cur<1」否则大池微量奶也会标可挤
        bool ready = IsMilkReadyToGather();
        if (ready)
            fullness = Mathf.Max(1f, cur);
        else
            fullness = Mathf.Clamp(primary > 1E-6f ? cur / primary : 0f, 0f, 0.999f);
    }

    /// <summary>从 per-breast 字典汇总到 leftFullness / rightFullness（按 GetBreastPoolEntries 的 IsLeft）。</summary>
    private void SyncLeftRightFromBreastFullness()
        => SyncLeftRightFromBreastFullness(null);

    private void SyncLeftRightFromBreastFullness(IReadOnlyList<BreastPoolEntry> entries)
    {
        if (Pawn == null || breastFullness == null) return;
        entries ??= Pawn.GetBreastPoolEntries();
        // 读档早期 RJW 胸部部件可能尚未就绪：条目空但字典有水位时，勿把 left/right 清成 0
        if (entries == null || entries.Count == 0)
        {
            if (breastFullness.Count > 0)
                return;
            leftFullness = 0f;
            rightFullness = 0f;
            return;
        }
        float left = 0f, right = 0f;
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (breastFullness.TryGetValue(e.Key, out float v))
            {
                if (e.IsLeft) left += v; else right += v;
            }
        }
        leftFullness = left;
        rightFullness = right;
    }

    /// <summary>按侧 clamp 到各自撑大硬顶；多对乳房时勿用总比例 SetFullness，避免未超限对被连带扣水。</summary>
    private void ClampBreastFullnessToStretchCaps(IReadOnlyList<BreastPoolEntry> entries, float adaptMult)
    {
        if (breastFullness == null || entries == null || entries.Count == 0) return;
        bool any = false;
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (!breastFullness.TryGetValue(e.Key, out float cur)) continue;
            float stretch = e.Capacity * adaptMult * PoolModelConstants.StretchCapFactor;
            if (cur > stretch + 1E-4f)
            {
                breastFullness[e.Key] = stretch;
                any = true;
            }
        }
        if (!any) return;
        SyncLeftRightFromBreastFullness(entries);
        SyncBaseFullness();
    }

    /// <summary>泌乳结束时清空双池（由 HediffComp_EqualMilkingLactating 调用）。</summary>
    public void ClearPools()
    {
        leftFullness = 0f;
        rightFullness = 0f;
        breastFullness?.Clear();
        SyncBaseFullness();
    }

    /// <summary>确保名单非 null、去掉已销毁引用；吸奶名单只预填一次（子女+伴侣）。</summary>
    public void EnsureAllowedLists()
    {
        allowedSucklers ??= new List<Pawn>();
        allowedHandMilkers ??= new List<Pawn>();
        allowedMachineMilkers ??= new List<Pawn>();
        allowedConsumers ??= new List<Pawn>();
        allowedSucklers.RemoveAll(p => p == null || p.Destroyed);
        allowedHandMilkers.RemoveAll(p => p == null || p.Destroyed);
        allowedMachineMilkers.RemoveAll(p => p == null || p.Destroyed);
        allowedConsumers.RemoveAll(p => p == null || p.Destroyed);

        if (!sucklersDefaultsApplied && allowedSucklers.Count > 0)
            sucklersDefaultsApplied = true;
        if (!sucklersDefaultsApplied && allowedSucklers.Count == 0 && parent is Pawn p)
        {
            if (p.gender == Gender.Female)
            {
                var defaults = ExtensionHelper.GetDefaultSucklers(p);
                foreach (Pawn pawn in defaults)
                    if (pawn != null && !pawn.Destroyed && !allowedSucklers.Contains(pawn))
                        allowedSucklers.Add(pawn);
            }
            sucklersDefaultsApplied = true;
        }
    }
    /// <summary>仅做纯判断，不修改健康系统。无乳房（无乳池）时不执行泌乳逻辑，见 记忆库/要点.md。Hediff 的增删在 CompTick 的 EnsureLactatingHediffFromConditions 中执行。</summary>
    protected override bool Active
    {
        get
        {
            if (updateTick > Find.TickManager.TicksGame) { return cachedActive; }
            if (parent.Faction == null || parent is not Pawn pawn || !parent.SpawnedOrAnyParentSpawned || !pawn.IsColonyPawn())
            {
                updateTick = Find.TickManager.TicksGame + 500;
                cachedActive = false;
                return false;
            }
            var entries = pawn.GetBreastPoolEntries();
            cachedActive = pawn.IsLactating() && pawn.IsMilkable()
                && entries.Count > 0 && entries.Exists(e => e.Capacity > 1E-4f);
            updateTick = Find.TickManager.TicksGame + 500;
            return cachedActive;
        }
    }

    /// <summary>
    /// 可挤判定（new：基类属性非 virtual）。小乳近满即可；大乳满到约 1 池单位可挤；
    /// 大乳残量 ≥ MinGatherablePool 也可挤完。经基类引用时依赖 SyncBaseFullness 编码。见 记忆库/要点.md。
    /// </summary>
    public new bool ActiveAndFull => Active && IsMilkReadyToGather();

    /// <summary>当前池量是否达到工单可挤阈值（与 <see cref="ActiveAndFull"/> 同口径，供 UI/调试）。</summary>
    public bool IsMilkReadyToGather()
    {
        float maxF = Mathf.Max(0f, maxFullness);
        if (maxF < 1E-4f) return false;
        float cur = Fullness;
        float minG = PoolModelConstants.MinGatherablePool;
        if (cur < minG) return false;

        // 主阈值：min(1, maxFullness×近满比)——小乳按自身容量近满；大乳至少约 1 池单位
        float primary = Mathf.Min(1f, maxF * PoolModelConstants.MilkReadyNearlyFullRatio);
        if (cur + 1E-4f >= Mathf.Max(minG, primary))
            return true;

        // 残量：仅「挤过之后」未回到主阈值前可继续挤完；自然涨到 0.25 不派工。见 记忆库/要点.md
        return maxF > 1f + 1E-3f
            && cur < primary
            && lastGatheredTick >= 0
            && Find.TickManager.TicksGame >= lastGatheredTick;
    }

    public override void CompTick()
    {
        // 乳腺炎 MTB 按 2000 tick 调用；须在 60-tick 早退之外，否则与 60 同 tick 才成立 → 实际 6000（审查 2.1）
        if (parent.IsHashIntervalTick(2000))
        {
            TryTriggerMastitis();
            TryWeirdMilkPressureEvent();
            if (parent is Pawn leakPawn)
                MilkCum.RJW.RjwBondageHelper.TickLockedLeak(leakPawn);
        }

        if (!parent.IsHashIntervalTick(60)) { return; }
        // 每 60 tick：乳池条目只取一次，后续适应/硬顶/进水复用
        List<BreastPoolEntry> tickEntries = null;
        float tickAdaptMult = 1f;
        if (parent is Pawn p)
        {
            tickEntries = p.GetBreastPoolEntries();
            float baseMax = tickEntries != null && tickEntries.Count > 0
                ? Mathf.Max(0.01f, tickEntries.Sum(e => e.Capacity))
                : Mathf.Max(0.01f, p.GetLeftBreastCapacityFactor() + p.GetRightBreastCapacityFactor());
            if (EqualMilkingSettings.enableTissueAdaptation)
            {
                float effectiveMax = baseMax + capacityAdaptation;
                float P = effectiveMax > 0f ? Mathf.Clamp01(Fullness / effectiveMax) : 0f;
                float step = 60f / 60000f; // 每 60 tick = 0.001 游戏日
                float theta = Mathf.Max(0f, EqualMilkingSettings.adaptationTheta);
                float omega = Mathf.Max(0f, EqualMilkingSettings.adaptationOmega);
                TissueAdaptationExternalMods.GetThetaOmegaMultipliers(p, out float extT, out float extO);
                theta *= extT;
                omega *= extO;
                if (Find.TickManager.TicksGame < gatherAdaptBiasUntilTick)
                    theta *= gatherAdaptThetaMult;
                // 锁罩高压：加速组织适应（见 记忆库/逻辑.md §12.17）
                if (MilkCum.RJW.RjwBondageHelper.IsBreastChastityLocked(p) && P >= 0.85f)
                    theta *= 1.4f;
                capacityAdaptation += step * (theta * Mathf.Max(P - 0.85f, 0f) - omega * (1f - P));
                float capMax = baseMax * Mathf.Clamp(EqualMilkingSettings.adaptationCapMaxRatio, 0f, 1f);
                capacityAdaptation = Mathf.Clamp(capacityAdaptation, 0f, capMax);
            }
            maxFullness = baseMax + capacityAdaptation;
            tickAdaptMult = GetAdaptationCapacityMultiplier(baseMax);
            float stretchTotal = GetStretchTotalCapacity(tickEntries, tickAdaptMult);
            if (leftFullness + rightFullness > stretchTotal + 1E-4f)
                ClampBreastFullnessToStretchCaps(tickEntries, tickAdaptMult);
        }
        // 基因/物种/设置驱动的 Lactating 维护、药物泌乳增益、胀满 hediff 变化很慢，120 tick（2 秒）足够
        // 名单 EnsureAllowedLists：只在生成/读档/打开指定窗时跑，勿全图每 2 秒扫
        if (parent.IsHashIntervalTick(120))
        {
            EnsureLactatingHediffFromConditions();
            ApplyDrugInducedLactationEffects();
            UpdateHealthHediffs();
        }
        if (!Active) { return; }
        // LOD：非当前地图每 300 tick 跑一次池，步进按实际间隔缩放，避免欠产。见 记忆库/要点.md
        bool onCurrentMap = Pawn?.MapHeld == null || Pawn.MapHeld == Find.CurrentMap;
        if (onCurrentMap)
            UpdateMilkPools(60, tickEntries, tickAdaptMult);
        else if (parent.IsHashIntervalTick(300))
            UpdateMilkPools(300, tickEntries, tickAdaptMult);
    }

    /// <summary>根据基因/物种/设置维护 Lactating Hediff（增删与 Severity），仅在 CompTick 调用，避免 Active getter 产生副作用。</summary>
    private void EnsureLactatingHediffFromConditions()
    {
        if (parent is not Pawn pawn || !pawn.SpawnedOrAnyParentSpawned || !pawn.IsColonyPawn() || pawn.Faction == null)
            return;
        // 永久泌乳基因：确保有 Lactating 并维持高 severity
        if (pawn.genes?.HasActiveGene(EMDefOf.EM_Permanent_Lactation) == true)
        {
            Hediff lactating = pawn.health.GetOrAddHediff(HediffDefOf.Lactating, pawn.GetBreastOrChestPart());
            lactating.Severity = Mathf.Max(lactating.Severity, 0.9999f);
            return;
        }
        // 非人形且不可挤奶：移除 Lactating
        if (!pawn.RaceProps.Humanlike && !pawn.IsMilkable())
        {
            if (pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Lactating) is Hediff lactating)
                pawn.health.RemoveHediff(lactating);
            return;
        }
        // 设置：殖民地成年雌性动物始终泌乳
        if (EqualMilkingSettings.femaleAnimalAdultAlwaysLactating && pawn.IsAdultFemaleAnimalOfColony())
        {
            Hediff lactating = pawn.health.GetOrAddHediff(HediffDefOf.Lactating, pawn.GetBreastOrChestPart());
            lactating.Severity = Mathf.Max(lactating.Severity, 1f);
        }
    }

    /// <summary>药物诱发泌乳时仅添加泌乳增益 Hediff。每 120 tick 检查一次，状态变化时才增删（有缓存，减少重复查找）。</summary>
    private void ApplyDrugInducedLactationEffects()
    {
        if (Pawn == null || !Pawn.RaceProps.Humanlike) return;
        bool nowLactatingWithDrug = Pawn.IsLactating() && Pawn.HasDrugInducedLactation();
        if (cachedWasLactatingWithDrugInduced == nowLactatingWithDrug)
            return;
        cachedWasLactatingWithDrugInduced = nowLactatingWithDrug;

        if (EMDefOf.EM_LactatingGain != null)
        {
            if (nowLactatingWithDrug)
            {
                if (Pawn.health.hediffSet.GetFirstHediffOfDef(EMDefOf.EM_LactatingGain) == null)
                    Pawn.health.AddHediff(EMDefOf.EM_LactatingGain, Pawn.GetBreastOrChestPart());
            }
            else if (Pawn.health.hediffSet.GetFirstHediffOfDef(EMDefOf.EM_LactatingGain) is Hediff gain)
                Pawn.health.RemoveHediff(gain);
        }
    }

    /// <summary>水池模型：按对进水；每对仅当两侧都达基础容量后才允许撑大（见 记忆库/逻辑.md）。撑大后仍按压力曲线进水，超出撑大部分算溢出（持续微量溢出）；回缩仍执行（超出基础容量部分每 60 tick 乘 ShrinkPerStep 向基础容量收敛），回缩吸收由 GetReabsorbedNutritionPerDay 折算饱食度，与溢出不冲突。</summary>
    /// <param name="deltaTicks">本步对应游戏 tick 数（当前地图 60；LOD 非当前地图 300）。进水/衰减/回缩/炎症均按此缩放。</param>
    /// <param name="entries">可选；CompTick 已取过则传入，避免再扫。</param>
    /// <param name="adaptMult">与 entries 配套的适应倍率；entries 非空时有效。</param>
    private void UpdateMilkPools(int deltaTicks = 60, IReadOnlyList<BreastPoolEntry> entries = null, float adaptMult = -1f)
    {
        if (deltaTicks <= 0) deltaTicks = 60;
        var lactatingComp = Pawn?.LactatingHediffComp();
        if (lactatingComp == null || lactatingComp.RemainingDays <= 0f) { return; }
        float currentLactation = lactatingComp.CurrentLactationAmount;
        float hungerFactor = PawnUtility.BodyResourceGrowthSpeed(Pawn);
        if (currentLactation <= 0f || hungerFactor <= 0f) { return; }
        float drive = EqualMilkingSettings.GetEffectiveDrive(currentLactation);
        // Conditions 仅按侧乘算（GetConditionsForSide），勿再乘全局 GetMilkFlowMultiplierFromConditions，否则乳腺炎惩罚会平方且拖累健康侧
        LactationPhysiologyHelper.Tick(this, deltaTicks);
        float basePerDay = drive * hungerFactor
            * Pawn.GetMilkFlowMultiplierFromGenes()
            * MenstruationIntegration.GetFlowMultiplier(Pawn)
            * GonadzIntegration.GetEstrogenFlowMultiplier(Pawn)
            * EqualMilkingSettings.defaultFlowMultiplierForHumanlike
            * LactationPhysiologyHelper.GetFlowMultiplier(Pawn, this);
        entries ??= Pawn.GetBreastPoolEntries();
        if (adaptMult < 0f)
        {
            float baseMax = entries != null && entries.Count > 0 ? entries.Sum(e => e.Capacity) : 0f;
            adaptMult = GetAdaptationCapacityMultiplier(baseMax);
        }
        // Active 已保证有乳池才进入，此处不再判空
        breastFullness ??= new Dictionary<string, float>();
        float overflowTotal = 0f;
        float flowPerTickScale = basePerDay / 60000f * deltaTicks;
        SyncLeftRightFromBreastFullness(entries);
        // 喷乳反射 R：按侧生效；Δt 分钟 = deltaTicks/60；validKeys 复用本步 entries
        if (EqualMilkingSettings.enableLetdownReflex)
        {
            HashSet<string> validKeys = null;
            if (entries != null && entries.Count > 0)
            {
                validKeys = new HashSet<string>(entries.Count);
                for (int i = 0; i < entries.Count; i++)
                    validKeys.Add(entries[i].Key);
            }
            lactatingComp.DecayLetdownReflex(deltaTicks / 60f, validKeys);
        }
        if (EqualMilkingSettings.enableToleranceDynamic)
            lactatingComp.UpdateToleranceDynamic(currentLactation, deltaTicks / 60000f);
        // 按对分组、每对 TickGrowth。见 记忆库/逻辑.md。LOD 时合并步进。
        var byPair = entries.GroupBy(e => e.PairIndex).OrderBy(g => g.Key).ToList();
        foreach (var group in byPair)
        {
            var list = group.ToList();
            if (list.Count == 2)
            {
                var leftE = list.FirstOrDefault(e => e.IsLeft);
                var rightE = list.FirstOrDefault(e => !e.IsLeft);
                if (string.IsNullOrEmpty(leftE.Key) || string.IsNullOrEmpty(rightE.Key)) continue;
                float leftCap = leftE.Capacity * adaptMult;
                float rightCap = rightE.Capacity * adaptMult;
                float stretchLeft = leftCap * PoolModelConstants.StretchCapFactor;
                float stretchRight = rightCap * PoolModelConstants.StretchCapFactor;
                float curLeft = breastFullness.TryGetValue(leftE.Key, out float vl) ? vl : 0f;
                float curRight = breastFullness.TryGetValue(rightE.Key, out float vr) ? vr : 0f;
                float pressureLeft = EqualMilkingSettings.enablePressureFactor
                    ? EqualMilkingSettings.GetPressureFactor(curLeft / Mathf.Max(0.001f, stretchLeft))
                    : (curLeft >= stretchLeft ? 0f : 1f);
                float pressureRight = EqualMilkingSettings.enablePressureFactor
                    ? EqualMilkingSettings.GetPressureFactor(curRight / Mathf.Max(0.001f, stretchRight))
                    : (curRight >= stretchRight ? 0f : 1f);
                float conditionsLeft = Pawn.GetConditionsForSide(leftE.Key);
                float conditionsRight = Pawn.GetConditionsForSide(rightE.Key);
                float flowLeft = leftE.FlowMultiplier * flowPerTickScale * conditionsLeft * pressureLeft * (EqualMilkingSettings.enableLetdownReflex ? lactatingComp.GetLetdownReflexFlowMultiplier(leftE.Key) : 1f);
                float flowRight = rightE.FlowMultiplier * flowPerTickScale * conditionsRight * pressureRight * (EqualMilkingSettings.enableLetdownReflex ? lactatingComp.GetLetdownReflexFlowMultiplier(rightE.Key) : 1f);
                var pairPool = new LactationPoolState();
                pairPool.SetFrom(curLeft, curRight, 0);
                float overflow = pairPool.TickGrowth(flowLeft, flowRight, leftCap, rightCap, stretchLeft, stretchRight);
                breastFullness[leftE.Key] = pairPool.LeftFullness;
                breastFullness[rightE.Key] = pairPool.RightFullness;
                overflowTotal += overflow;
            }
            else
            {
                foreach (var e in list)
                {
                    float baseCap = e.Capacity * adaptMult;
                    float stretchCap = baseCap * PoolModelConstants.StretchCapFactor;
                    float current = breastFullness.TryGetValue(e.Key, out float v) ? v : 0f;
                    float pressure = EqualMilkingSettings.enablePressureFactor
                        ? EqualMilkingSettings.GetPressureFactor(current / Mathf.Max(0.001f, stretchCap))
                        : (current >= stretchCap ? 0f : 1f);
                    float conditionsE = Pawn.GetConditionsForSide(e.Key);
                    float flowPerTick = e.FlowMultiplier * flowPerTickScale * conditionsE * pressure * (EqualMilkingSettings.enableLetdownReflex ? lactatingComp.GetLetdownReflexFlowMultiplier(e.Key) : 1f);
                    var (newFullness, overflow) = LactationPoolState.SingleBreastTickGrowth(current, flowPerTick, baseCap, stretchCap);
                    breastFullness[e.Key] = newFullness;
                    overflowTotal += overflow;
                }
            }
        }
        // 回缩：每 60 tick 一步；LOD 合并为 retention^n
        float steps = deltaTicks / 60f;
        float retentionPerStep = GetShrinkRetentionPerStep(Pawn);
        float shrinkFactor = steps <= 1.01f ? retentionPerStep : Mathf.Pow(Mathf.Max(0.01f, retentionPerStep), steps);
        float reabsorbedThisStep = ComputeReabsorbPoolThisStep(entries, adaptMult, shrinkFactor);
        foreach (var e in entries)
        {
            if (!breastFullness.TryGetValue(e.Key, out float cur)) continue;
            float baseCap = e.Capacity * adaptMult;
            if (cur > baseCap)
                breastFullness[e.Key] = baseCap + (cur - baseCap) * shrinkFactor;
        }
        if (EqualMilkingSettings.reabsorbNutritionEnabled && reabsorbedThisStep > 0f)
        {
            cachedReabsorbNutritionPerDay = reabsorbedThisStep * (60000f / deltaTicks)
                * MilkNutrition.PerPoolUnit(Pawn)
                * Mathf.Clamp01(EqualMilkingSettings.reabsorbNutritionEfficiency);
            cachedReabsorbTick = Find.TickManager.TicksGame;
        }
        else
        {
            cachedReabsorbNutritionPerDay = 0f;
            cachedReabsorbTick = Find.TickManager.TicksGame;
        }
        SyncLeftRightFromBreastFullness(entries);
        var pool = new LactationPoolState();
        pool.SetFrom(leftFullness, rightFullness, ticksFullPool);
        // 舒适满 95%×maxFullness（含适应）；撑大硬顶另见 IsPoolFullForNutrition
        pool.UpdateFullPoolCounter(ComfortFullThreshold, deltaTicks);
        ticksFullPool = pool.TicksFullPool;
        SyncBaseFullness();
        // 炎症 I：Δt 用游戏小时（2500 tick）；门控用 Fullness/maxFullness（可至撑大约 1.2）
        if (EqualMilkingSettings.enableInflammationModel)
        {
            float maxF = Mathf.Max(0.001f, maxFullness);
            lactatingComp.UpdateInflammation(Fullness / maxF, deltaTicks / 2500f, ticksFullPool);
            lactatingComp.TryTriggerMastitisFromInflammation();
        }
        HandleOverflow(overflowTotal);
        TrySendFullPoolLetter();
    }

    /// <summary>3.3 满池事件：满池超过约 1 天且开启设置时，每 2 天最多发一封「需要挤奶」提醒信。见 记忆库/逻辑.md。</summary>
    private void TrySendFullPoolLetter()
    {
        if (!EqualMilkingSettings.enableFullPoolLetter || Pawn == null || !Pawn.Spawned || !Pawn.IsColonyPawn()
            || ticksFullPool < 60000) return;
        int now = Find.TickManager.TicksGame;
        if (lastFullPoolLetterTick >= 0 && now - lastFullPoolLetterTick < 120000) return;
        lastFullPoolLetterTick = now;
        string title = "EM.FullPoolLetterTitle".Translate();
        if (string.IsNullOrEmpty(title) || title == "EM.FullPoolLetterTitle") title = "EM.MilkPoolFull".Translate();
        string text = "EM.FullPoolLetterText".Translate(Pawn.LabelShort);
        if (string.IsNullOrEmpty(text)) text = Pawn.LabelShort + " " + "EM.MilkPoolFull".Translate();
        Find.LetterStack.ReceiveLetter(title, text, LetterDefOf.NegativeEvent, new TargetInfo(Pawn));
    }

    /// <summary>满池溢出：累计溢出量达到阈值时生成地面污物（不扣水位）；污物 Def 由设置指定。</summary>
    private void HandleOverflow(float overflowThisTick)
    {
        if (overflowThisTick <= 0f || Pawn == null || !Pawn.Spawned || Pawn.Map == null) { return; }
        overflowAccumulator += overflowThisTick;
        var filthDef = !string.IsNullOrEmpty(EqualMilkingSettings.overflowFilthDefName)
            ? DefDatabase<ThingDef>.GetNamedSilentFail(EqualMilkingSettings.overflowFilthDefName)
            : null;
        filthDef ??= DefDatabase<ThingDef>.GetNamedSilentFail("Filth_Vomit");
        if (filthDef != null)
        {
            int filthSpawned = 0;
            while (overflowAccumulator >= PoolModelConstants.OverflowFilthThreshold)
            {
                FilthMaker.TryMakeFilth(Pawn.Position, Pawn.Map, filthDef, 1);
                Cumpilation.Gathering.FilthProducerRegistry.Record(Pawn.Map, Pawn.Position, filthDef, Pawn);
                overflowAccumulator -= PoolModelConstants.OverflowFilthThreshold;
                filthSpawned++;
            }
            if (filthSpawned > 0 && Pawn.RaceProps.Humanlike && Pawn.needs?.mood?.thoughts?.memories != null
                && EMDefOf.EM_MilkOverflow != null)
                Pawn.needs.mood.thoughts.memories.TryGainMemory(EMDefOf.EM_MilkOverflow);
            if (filthSpawned > 0 && Pawn.Spawned && Pawn.Map != null)
            {
                string moteText = "EM.MilkOverflowMote".Translate();
                if (!string.IsNullOrEmpty(moteText) && moteText != "EM.MilkOverflowMote")
                    MoteMaker.ThrowText(Pawn.DrawPos, Pawn.Map, moteText, 2.5f);
            }
        }
        overflowAccumulator = Mathf.Min(overflowAccumulator, PoolModelConstants.OverflowFilthThreshold * 2f);
    }

    /// <summary>满池时添加「乳房胀满」hediff；低于 90% maxFullness 时移除（滞后避免抖动）。</summary>
    private void UpdateHealthHediffs()
    {
        if (EMDefOf.EM_BreastsEngorged == null || Pawn == null || !Pawn.RaceProps.Humanlike || !Pawn.IsLactating()) return;
        var engorged = Pawn.health.hediffSet.GetFirstHediffOfDef(EMDefOf.EM_BreastsEngorged);
        float fullThreshold = ComfortFullThreshold;
        float lowThreshold = 0.9f * maxFullness;
        if (Fullness >= fullThreshold && engorged == null)
            Pawn.health.AddHediff(EMDefOf.EM_BreastsEngorged, Pawn.GetBreastOrChestPart());
        else if (Fullness < lowThreshold && engorged != null)
            Pawn.health.RemoveHediff(engorged);
    }
    /// <summary>用当前乳池条目刷新 maxFullness（baseMax + 适应），供分娩灌池等不等 CompTick 的路径。</summary>
    public void EnsureMaxFullnessFromEntries()
    {
        if (Pawn == null) return;
        var entries = Pawn.GetBreastPoolEntries();
        float baseMax = entries != null && entries.Count > 0
            ? Mathf.Max(0.01f, entries.Sum(e => e.Capacity))
            : Mathf.Max(0.01f, Pawn.GetLeftBreastCapacityFactor() + Pawn.GetRightBreastCapacityFactor());
        maxFullness = baseMax + capacityAdaptation;
    }

    /// <summary>
    /// 设置总奶量（0～上限）。有水位时按比例缩放；空池时按各侧 Capacity 比例灌入（分娩哺育型预灌）。
    /// </summary>
    /// <param name="value">目标总水量。</param>
    /// <param name="cap">可选；不传时用 maxFullness 为上限；传时用于 clamp（如关压力因子时用撑大总容量）。</param>
    public void SetFullness(float value, float? cap = null)
    {
        float target = Mathf.Clamp(value, 0f, cap ?? maxFullness);
        float total = leftFullness + rightFullness;
        if (total <= 0f)
        {
            FillEmptyPoolsToTarget(target);
            return;
        }
        // target >= total 时也按比例缩放，保证 leftFullness + rightFullness == target，避免与 base.fullness 不同步
        float factor = target / total;
        if (breastFullness != null)
        {
            var keys = breastFullness.Keys.ToList();
            foreach (var k in keys)
                breastFullness[k] = Mathf.Max(0f, breastFullness[k] * factor);
        }
        leftFullness *= factor;
        rightFullness *= factor;
        SyncBaseFullness();
    }

    /// <summary>空池灌到目标总量：按 entries 容量占比写入各侧；无条目时左右各半。</summary>
    private void FillEmptyPoolsToTarget(float target)
    {
        if (target <= 0f)
        {
            ClearPools();
            return;
        }
        breastFullness ??= new Dictionary<string, float>();
        breastFullness.Clear();
        var entries = Pawn?.GetBreastPoolEntries();
        if (entries == null || entries.Count == 0)
        {
            leftFullness = target * 0.5f;
            rightFullness = target * 0.5f;
            SyncBaseFullness();
            return;
        }
        float sumCap = 0f;
        for (int i = 0; i < entries.Count; i++)
            sumCap += entries[i].Capacity;
        if (sumCap < 0.01f)
        {
            leftFullness = target * 0.5f;
            rightFullness = target * 0.5f;
            SyncBaseFullness();
            return;
        }
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            breastFullness[e.Key] = target * (e.Capacity / sumCap);
        }
        SyncLeftRightFromBreastFullness(entries);
        SyncBaseFullness();
    }

    /// <summary>
    /// 吸奶/挤奶时从池中扣量：按「哪对最满」优先（总满度高的对先扣），同对内先扣较满的一侧，相同时先左（与性别无关）。见 记忆库/逻辑.md、记忆库/要点.md。
    /// </summary>
    /// <param name="amount">要扣的池单位量（与 Charge/Fullness 同单位）</param>
    /// <param name="drainedKeys">若非 null，会填入本次被扣量的池侧 key（用于按侧加喷乳反射刺激）</param>
    /// <param name="drainedAmounts">若非 null，按侧累加本次扣量（便携泵按侧分瓶用）</param>
    /// <returns>实际扣掉的量</returns>
    /// <param name="ignoreBreastLock">锁罩渗漏/闷胀泄压时 true，绕过贞操罩拦截。</param>
    public float DrainForConsume(float amount, List<string> drainedKeys = null, bool ignoreBreastLock = false, Dictionary<string, float> drainedAmounts = null)
    {
        if (amount <= 0f || Pawn == null) return 0f;
        // 胸部密封（贞操罩或关着的带锁泵）禁止常规扣池；临时开锁后 IsBreastChastityLocked=false
        if (!ignoreBreastLock && MilkCum.RJW.RjwBondageHelper.IsBreastChastityLocked(Pawn)) return 0f;
        breastFullness ??= new Dictionary<string, float>();
        var entries = Pawn.GetBreastPoolEntries();
        if (entries.Count == 0)
        {
            SyncLeftRightFromBreastFullness();
            SyncBaseFullness();
            return 0f;
        }
        float remaining = amount;
        // 健康对优先于病对（乳腺炎 Part），同档再按总满度；同对内仍按满度选侧
        var byPair = entries.GroupBy(e => e.PairIndex)
            .OrderBy(g =>
            {
                string anyKey = g.First().Key;
                string poolKey = ExtensionHelper.GetPoolKeyFromSideKey(anyKey);
                BodyPartRecord part = Pawn.GetPartForPoolKey(poolKey);
                return Pawn.GetMilkFlowMultiplierFromConditions(part) < 0.999f ? 1 : 0;
            })
            .ThenByDescending(g => g.Sum(e => GetFullnessForKey(e.Key)))
            .ToList();
        foreach (var group in byPair)
        {
            if (remaining <= 0f) break;
            var list = group.ToList();
            if (list.Count == 2)
            {
                var leftE = list.FirstOrDefault(e => e.IsLeft);
                var rightE = list.FirstOrDefault(e => !e.IsLeft);
                if (string.IsNullOrEmpty(leftE.Key) || string.IsNullOrEmpty(rightE.Key)) continue;
                float leftF = GetFullnessForKey(leftE.Key);
                float rightF = GetFullnessForKey(rightE.Key);
                // 同对内只按满度；左右相等时先左（与性别/变性/无性别种族无关）
                bool preferLeft = true;
                bool drainLeftFirst = leftF > rightF || (Mathf.Approximately(leftF, rightF) && preferLeft);
                string firstKey = drainLeftFirst ? leftE.Key : rightE.Key;
                string secondKey = drainLeftFirst ? rightE.Key : leftE.Key;
                float firstF = drainLeftFirst ? leftF : rightF;
                float secondF = drainLeftFirst ? rightF : leftF;
                float take1 = Mathf.Min(remaining, firstF);
                if (take1 > 0f)
                {
                    breastFullness[firstKey] = Mathf.Max(0f, firstF - take1);
                    RecordDrain(firstKey, take1, drainedKeys, drainedAmounts);
                    remaining -= take1;
                }
                if (remaining > 0f && secondF > 0f)
                {
                    float take2 = Mathf.Min(remaining, secondF);
                    breastFullness[secondKey] = Mathf.Max(0f, secondF - take2);
                    RecordDrain(secondKey, take2, drainedKeys, drainedAmounts);
                    remaining -= take2;
                }
            }
            else
            {
                foreach (var e in list)
                {
                    if (remaining <= 0f || string.IsNullOrEmpty(e.Key)) continue;
                    float f = GetFullnessForKey(e.Key);
                    float take = Mathf.Min(remaining, f);
                    if (take > 0f)
                    {
                        breastFullness[e.Key] = Mathf.Max(0f, f - take);
                        RecordDrain(e.Key, take, drainedKeys, drainedAmounts);
                        remaining -= take;
                    }
                }
            }
        }
        SyncLeftRightFromBreastFullness();
        SyncBaseFullness();
        return amount - remaining;
    }

    static void RecordDrain(string key, float take, List<string> drainedKeys, Dictionary<string, float> drainedAmounts)
    {
        if (string.IsNullOrEmpty(key) || take <= 0f) return;
        drainedKeys?.Add(key);
        if (drainedAmounts == null) return;
        if (drainedAmounts.TryGetValue(key, out float prev))
            drainedAmounts[key] = prev + take;
        else
            drainedAmounts[key] = take;
    }
    /// <summary>
    /// 挤奶：按 DrainForConsume 扣池，再按实际扣量产出奶。<b>1 池单位 → 1 件</b>（与 MilkNutrition / 吸奶同口径）；
    /// milkAmount（fResourceAmount）仅为单次可排池上限。
    /// </summary>
    new public void Gathered(Pawn doer)
    {
        if (!Active)
        {
            Log.Error(string.Concat(doer, " gathered body resources while not Active: ", parent));
        }
        Pawn pawn = parent as Pawn;
        float amountToTake = Mathf.Min(fResourceAmount, Fullness);
        if (amountToTake <= 0f)
        {
            SyncBaseFullness();
            return;
        }
        float fullnessRatioBefore = Fullness / Mathf.Max(0.01f, maxFullness);
        var drainedKeys = new List<string>();
        var drainedAmounts = new Dictionary<string, float>();
        float drained = DrainForConsume(amountToTake, drainedKeys, ignoreBreastLock: false, drainedAmounts);
        // 挤空/明显排池后清掉溢出累计量，避免 Alert 挤干仍常驻
        if (Fullness < maxFullness * 0.5f)
            overflowAccumulator = 0f;
        else if (drained > 0f)
            overflowAccumulator = Mathf.Max(0f, overflowAccumulator - drained);
        Building_Milking milkingSpot = (doer.jobs?.curDriver as JobDriver_EquallyMilk)?.MilkBuilding;
        float letdownMult = (milkingSpot?.LetdownStimulusMult() ?? 1f)
            * LactationPhysiologyHelper.GetLetdownStimulusMultiplier(pawn, this)
            * LactationSocialHelper.GatherLetdownAmbienceMult(pawn);
        var lactHediff = pawn.LactatingHediffWithComps();
        lactHediff?.OnGatheredLetdownByKeys(drainedKeys, letdownMult);
        float drainRatio = amountToTake > 1E-4f ? drained / amountToTake : 0f;
        LactationPhysiologyHelper.NotifyGatherIntensity(this,
            milkingSpot?.intensityMode ?? MilkingIntensityMode.Normal, drainRatio);
        if (milkingSpot != null && EqualMilkingSettings.enableInflammationModel)
            lactHediff?.TryGetComp<HediffComp_EqualMilkingLactating>()?.AddInflammationPulse(milkingSpot.InflammationPulse());
        LactationSocialHelper.NotifyGatherAmbienceEffects(pawn, milkingSpot);
        LactationSocialHelper.TryMomTeaChatOnActivity(pawn);
        // 仅自挤走机格时算机挤 θ；他人近台带 TargetB 仍是贴身手挤
        bool usedMachineCell = milkingSpot != null && doer == pawn;
        NotifyGatherAdaptationBias(usedMachineCell, milkingSpot?.intensityMode ?? MilkingIntensityMode.Normal);
        float yieldFactor = doer.GetStatValue(StatDefOf.AnimalGatherYield);
        if (milkingSpot != null)
            yieldFactor += milkingSpot.YieldOffset();
        yieldFactor *= LactationSocialHelper.GatherYieldAmbienceMult(pawn, milkingSpot);
        // AnimalGatherYield 仍封顶在扣掉的池量。产出倍率按 Lactating 层数叠在这之上，可以多于 1 池 1 件。
        float effectiveYield = Mathf.Min(drained, drained * Mathf.Max(0f, yieldFactor));
        effectiveYield *= EqualMilkingSettings.GetLactatingStackYieldMultiplier(pawn);
        int num = GenMath.RoundRandom(effectiveYield);
        if (num <= 0 && parent.Map != null && effectiveYield < drained)
        {
            MoteMaker.ThrowText((doer.DrawPos + parent.DrawPos) / 2f, parent.Map, Lang.ProductWasted, 3.65f);
        }
        else if (num > 0)
        {
            pawn.LactatingHediffWithComps()?.OnGathered();
            // 挤奶「允许」看手/机名单（自挤始终允许）；吃制品/吸奶不授予工业挤奶权
            bool allowed = doer == pawn || ExtensionHelper.IsAllowedAnyMilker(pawn, doer);
            IdeoIntegration.NotifyMilked(pawn, doer, allowed, fullnessRatioBefore);
            SexperienceIntegration.LearnFromMilking(doer, QuirksIntegration.HasLactationQuirk(doer) ? 55f : 40f);
            // 按侧分摊件数，各侧独立盖章（与便携泵同口径）
            EmitGatheredBySide(doer, milkingSpot, drainedAmounts, drained, num);
        }
        SyncBaseFullness();
        // 10.8-5：挤奶心情细分 — 被允许的人挤奶给正面记忆，否则给强制挤奶负面记忆
        if (parent is Pawn milkedPawn && milkedPawn.RaceProps.Humanlike && milkedPawn.needs?.mood?.thoughts?.memories != null)
        {
            if (doer == milkedPawn || ExtensionHelper.IsAllowedAnyMilker(milkedPawn, doer))
            {
                if (EMDefOf.EM_AllowedMilking != null)
                    milkedPawn.needs.mood.thoughts.memories.TryGainMemory(EMDefOf.EM_AllowedMilking);
                if (milkedPawn.HasDrugInducedLactation() && EMDefOf.EM_Prolactin_Joy != null)
                    milkedPawn.needs.mood.thoughts.memories.TryGainMemory(EMDefOf.EM_Prolactin_Joy);
            }
            else if (EMDefOf.EM_ForcedMilking != null)
                milkedPawn.needs.mood.thoughts.memories.TryGainMemory(EMDefOf.EM_ForcedMilking);
        }
        // 10.8-6：记录最近一次挤奶时刻，供「长时间未挤奶」心情判定
        lastGatheredTick = Find.TickManager.TicksGame;
        // 规格：挤奶时略微缓解乳房不适/乳腺炎
        if (parent is Pawn pawnForMastitis && EMDefOf.EM_Mastitis != null)
        {
            var mastitis = pawnForMastitis.health?.hediffSet?.GetFirstHediffOfDef(EMDefOf.EM_Mastitis);
            if (mastitis != null && mastitis.Severity > 0.01f)
            {
                mastitis.Severity = Mathf.Max(0f, mastitis.Severity - 0.05f);
                if (mastitis.Severity <= 0f)
                    pawnForMastitis.health.RemoveHediff(mastitis);
            }
        }
        // RJW Menstruation：挤奶推进乳头进度（替代对方旧 MilkModule）
        if (pawn != null)
            MenstruationIntegration.NotifyGathered(pawn, doer == pawn ? 1f : 0.7f);
    }

    /// <summary>规格：乳腺炎/堵塞可由长时间满池、卫生、受伤等触发。每 2000 tick 判定一次；参数由 EqualMilkingSettings 可调；营养好则 MTB 延长（风险降低）。</summary>
    private void TryTriggerMastitis()
    {
        if (EMDefOf.EM_Mastitis == null || Pawn == null || !Pawn.IsLactating()) return;
        if (!EqualMilkingSettings.allowMastitis) return;
        if (!Pawn.RaceProps.Humanlike && !EqualMilkingSettings.allowAnimalMastitis) return;
        bool longFull = ticksFullPool >= 60000;
        float hygieneRisk = DubsBadHygieneIntegration.GetHygieneRiskFactorForMastitis(Pawn);
        // MTB 路径门槛：仅简单乳腺炎触发用 ≥0.4；四层炎症 I 用连续 hygieneRisk，无此门槛
        bool badHygiene = hygieneRisk >= 0.4f;
        bool torsoInjury = HasTorsoOrBreastInjury(Pawn);
        if (!longFull && !badHygiene && !torsoInjury) return;
        float mtbDays = EqualMilkingSettings.mastitisBaseMtbDays;
        if (mtbDays < 0.1f) mtbDays = 0.1f;
        if (longFull) mtbDays /= Mathf.Max(0.1f, EqualMilkingSettings.overFullnessRiskMultiplier);
        if (badHygiene) mtbDays /= Mathf.Max(0.1f, (0.5f + hygieneRisk) * EqualMilkingSettings.hygieneRiskMultiplier);
        if (torsoInjury) mtbDays /= 1.3f;
        // 营养/饥饿缓解：饱腹时 MTB 延长（风险降低），饥饿时缩短
        float nutritionFactor = 0.5f + 0.5f * Mathf.Clamp(PawnUtility.BodyResourceGrowthSpeed(Pawn), 0f, 1f);
        mtbDays *= Mathf.Max(0.3f, nutritionFactor);
        float raceMultiplier = Pawn.RaceProps.Humanlike ? EqualMilkingSettings.mastitisMtbDaysMultiplierHumanlike : EqualMilkingSettings.mastitisMtbDaysMultiplierAnimal;
        mtbDays *= Mathf.Max(0.01f, raceMultiplier);
        mtbDays *= Mathf.Max(0.01f, Pawn.GetMastitisMtbGeneMultiplier());
        mtbDays /= Mathf.Max(0.1f, MilkCum.RJW.RjwBondageHelper.LockedBraRiskMult(Pawn));
        if (!Rand.MTBEventOccurs(mtbDays, 60000f, 2000f)) return;
        BodyPartRecord targetPart = PickMastitisPart();
        var existing = Pawn.health.hediffSet.hediffs.FirstOrDefault(h =>
            h.def == EMDefOf.EM_Mastitis && (targetPart == null || h.Part == targetPart));
        if (existing != null)
        {
            if (existing.Severity < 0.99f)
                existing.Severity = Mathf.Min(1f, existing.Severity + 0.15f);
        }
        else
            Pawn.health.AddHediff(EMDefOf.EM_Mastitis, targetPart ?? Pawn.GetBreastOrChestPart());
    }

    /// <summary>按侧分摊 Gathered 件数并各自盖章（与便携泵同口径）。见 记忆库/逻辑.md §12.10。</summary>
    void EmitGatheredBySide(Pawn doer, Building_Milking milkingSpot, Dictionary<string, float> drainedAmounts, float drainedTotal, int totalCount)
    {
        if (totalCount <= 0 || ResourceDef == null) return;
        if (drainedAmounts == null || drainedAmounts.Count == 0 || drainedTotal <= 1e-6f)
        {
            EmitGatheredStack(doer, milkingSpot, totalCount, milkQuality: -1f);
            return;
        }

        var keys = new List<string>(drainedAmounts.Count);
        foreach (var kv in drainedAmounts)
        {
            if (!string.IsNullOrEmpty(kv.Key) && kv.Value > 1e-6f)
                keys.Add(kv.Key);
        }
        if (keys.Count == 0)
        {
            EmitGatheredStack(doer, milkingSpot, totalCount, milkQuality: -1f);
            return;
        }
        if (keys.Count == 1)
        {
            float q = MilkQualityHelper.QualityForGather(Pawn, keys);
            EmitGatheredStack(doer, milkingSpot, totalCount, q);
            return;
        }

        // 最大余额法：件数总和仍 = totalCount，按扣量比例分到各侧
        var floor = new int[keys.Count];
        var rem = new float[keys.Count];
        int allocated = 0;
        for (int i = 0; i < keys.Count; i++)
        {
            float exact = totalCount * (drainedAmounts[keys[i]] / drainedTotal);
            floor[i] = Mathf.FloorToInt(exact);
            rem[i] = exact - floor[i];
            allocated += floor[i];
        }
        int left = totalCount - allocated;
        while (left > 0)
        {
            int best = 0;
            for (int i = 1; i < keys.Count; i++)
            {
                if (rem[i] > rem[best] + 1e-8f)
                    best = i;
            }
            floor[best]++;
            rem[best] = -1f;
            left--;
        }

        var oneKey = new List<string>(1);
        for (int i = 0; i < keys.Count; i++)
        {
            if (floor[i] <= 0) continue;
            oneKey.Clear();
            oneKey.Add(keys[i]);
            float q = MilkQualityHelper.QualityForGather(Pawn, oneKey);
            EmitGatheredStack(doer, milkingSpot, floor[i], q);
        }
    }

    void EmitGatheredStack(Pawn doer, Building_Milking milkingSpot, int count, float milkQuality)
    {
        int num = count;
        while (num > 0)
        {
            int stack = Mathf.Clamp(num, 1, ResourceDef.stackLimit);
            num -= stack;
            Thing thing = ThingMaker.MakeThing(ResourceDef);
            if (thing.TryGetComp<CompShowProducer>() is CompShowProducer show)
            {
                if (Pawn.RaceProps.Humanlike)
                {
                    show.producer = Pawn;
                    show.producerKind = Pawn.kindDef;
                }
                if (milkQuality >= 0f)
                    show.milkQuality = milkQuality;
                LactationPhysiologyHelper.ApplyColostrumStamp(show, this);
                var fo = CompShowProducer.FlavorFromDef(ResourceDef);
                if (fo != MilkFlavorOrigin.None)
                    show.ApplyFlavorStamp(fo);
            }
            thing.stackCount = stack;
            if (milkingSpot != null)
                milkingSpot.PlaceMilkThing(thing);
            else
                GenPlace.TryPlaceThing(thing, doer.Position, doer.Map, ThingPlaceMode.Near);
        }
    }

    /// <summary>挤奶后短时偏置组织适应 θ：手挤促、机挤抑（强力更抑）。</summary>
    void NotifyGatherAdaptationBias(bool usedMachine, MilkingIntensityMode mode)
    {
        if (!EqualMilkingSettings.enableTissueAdaptation) return;
        if (usedMachine)
        {
            gatherAdaptThetaMult = mode switch
            {
                MilkingIntensityMode.Force => TissueAdaptationGatherBias.ForceMachineThetaMult,
                MilkingIntensityMode.Gentle => TissueAdaptationGatherBias.GentleMachineThetaMult,
                _ => TissueAdaptationGatherBias.MachineThetaMult
            };
        }
        else
            gatherAdaptThetaMult = TissueAdaptationGatherBias.HandThetaMult;
        gatherAdaptBiasUntilTick = Find.TickManager.TicksGame + 6000;
    }

    /// <summary>乳腺炎挂在当前最满乳对的 Part，使 Conditions 只罚该对。</summary>
    public BodyPartRecord PickMastitisPart()
    {
        var entries = Pawn.GetBreastPoolEntries();
        if (entries == null || entries.Count == 0)
            return Pawn.GetBreastOrChestPart();
        string bestKey = null;
        float bestFull = -1f;
        for (int i = 0; i < entries.Count; i++)
        {
            float f = GetFullnessForKey(entries[i].Key);
            if (f > bestFull)
            {
                bestFull = f;
                bestKey = entries[i].Key;
            }
        }
        BodyPartRecord part = Pawn.GetPartForPoolKey(ExtensionHelper.GetPoolKeyFromSideKey(bestKey));
        return part ?? Pawn.GetBreastOrChestPart();
    }

    /// <summary>Anomaly 可选：长期胀满且未治乳腺炎时，低概率挂诡秘压力 hediff 并发信。</summary>
    private void TryWeirdMilkPressureEvent()
    {
        if (!ModsConfig.AnomalyActive || Pawn == null || !Pawn.IsLactating()) return;
        if (EMDefOf.EM_WeirdMilkPressure == null) return;
        if (Pawn.health?.hediffSet?.HasHediff(EMDefOf.EM_WeirdMilkPressure) == true) return;
        bool longEngorged = ticksFullPool >= 120000; // ~2 日连续满
        bool untreatedMastitis = EMDefOf.EM_Mastitis != null
            && Pawn.health.hediffSet.HasHediff(EMDefOf.EM_Mastitis);
        if (!longEngorged && !untreatedMastitis) return;
        if (!longEngorged || !untreatedMastitis) return; // 两者同时才掷
        // 约每 15 游戏日一次机会
        if (!Rand.MTBEventOccurs(15f, 60000f, 2000f)) return;
        Pawn.health.AddHediff(EMDefOf.EM_WeirdMilkPressure, Pawn.GetBreastOrChestPart());
        if (Pawn.Faction == Faction.OfPlayer && Pawn.MapHeld != null)
        {
            Find.LetterStack.ReceiveLetter(
                "EM.WeirdMilkPressureLetterLabel".Translate(),
                "EM.WeirdMilkPressureLetterText".Translate(Pawn.Named("PAWN")),
                LetterDefOf.ThreatSmall,
                Pawn);
        }
    }

    /// <summary>躯干/胸/乳部位是否存在真实伤口（不含永久伤、乳腺炎、RJW 部件 hediff）。</summary>
    public static bool HasTorsoOrBreastInjury(Pawn pawn)
    {
        if (pawn?.health?.hediffSet?.hediffs == null) return false;
        foreach (var h in pawn.health.hediffSet.hediffs)
        {
            if (h is not Hediff_Injury) continue;
            if (h.IsPermanent()) continue;
            if (EMDefOf.EM_Mastitis != null && h.def == EMDefOf.EM_Mastitis) continue;
            if (h.def is HediffDef_SexPart) continue;
            if (h.Part?.def?.defName == null) continue;
            string dn = h.Part.def.defName;
            if (dn.StartsWith("Torso") || dn.StartsWith("Breast") || dn.StartsWith("Chest"))
                return true;
        }
        return false;
    }
    /// <summary>是否允许被该泌乳者自动喂食。仅看 canBeFed 开关；不再使用「谁可以喂我」列表。</summary>
    public bool AllowedToBeAutoFedBy(Pawn pawn)
    {
        return this.MilkSettings?.canBeFed == true;
    }
}
