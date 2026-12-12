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
using MilkCum.Compat;

namespace MilkCum.Milk.Comps;

public partial class CompEquallyMilkable : CompMilkable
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
    /// <summary>任意途径排奶时刻（工单/泵/亲喂），专供「长时间未挤奶」心情。</summary>
    private int lastGatheredTick = -1;
    /// <summary>仅工单挤奶时刻，专供大池残量可挤时间窗。</summary>
    private int lastWorkGatherTick = -1;
    /// <summary>规格：连续满池（Fullness≥95% maxFullness）的 tick 数，用于乳腺炎/堵塞触发。</summary>
    private int ticksFullPool;
    /// <summary>3.3 满池事件：上次发送「需要挤奶」信件的 tick，避免刷屏。</summary>
    private int lastFullPoolLetterTick = -1;
    /// <summary>四层模型（阶段3.2）：组织适应导致的容量增量 ≥0，maxFullness = 基础容量 + 本值。</summary>
    private float capacityAdaptation;
    /// <summary>药物泌乳状态缓存（负担/增益组合 stamp 见 LactationMaintain）。</summary>
    private bool cachedWasLactatingWithDrugInduced = false;
    /// <summary>bit0=药物泌乳，bit1=要挂增益；与 ApplyDrugInducedLactationEffects 同步。</summary>
    int cachedDrugLactationEffectStamp = -1;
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
    /// <summary>温和退奶流速系数 1→0.05。按侧存储后，这里保存各侧平均值。</summary>
    public float weaningFactor = 1f;
    public float undrainedDayAccum;
    public float gentleReliefDayAccum;
    public float hardEngorgeDayAccum;
    Dictionary<string, float> weaningFactorBySide;
    Dictionary<string, float> undrainedDayAccumBySide;
    Dictionary<string, float> gentleReliefDayAccumBySide;
    Dictionary<string, float> hardEngorgeDayAccumBySide;
    Dictionary<string, float> lastGatherGentleBySide;
    internal Dictionary<string, float> sessionDrainAmounts;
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
        Scribe_Values.Look(ref lastWorkGatherTick, "PoolLastWorkGatherTick", -1);
        Scribe_Values.Look(ref ticksFullPool, "PoolTicksFull", 0);
        Scribe_Values.Look(ref lastFullPoolLetterTick, "PoolLastFullPoolLetterTick", -1);
        Scribe_Values.Look(ref capacityAdaptation, "EM.CapacityAdaptation", 0f);
        Scribe_Values.Look(ref lactationBirthTick, "EM.LactationBirthTick", -1);
        Scribe_Values.Look(ref weaningFactor, "EM.WeaningFactor", 1f);
        Scribe_Values.Look(ref undrainedDayAccum, "EM.UndrainedDayAccum", 0f);
        Scribe_Values.Look(ref gentleReliefDayAccum, "EM.GentleReliefDayAccum", 0f);
        Scribe_Values.Look(ref hardEngorgeDayAccum, "EM.HardEngorgeDayAccum", 0f);
        ExposeSideFloatMap(ref weaningFactorBySide, "EM.WeaningFactorSideKeys", "EM.WeaningFactorSideValues");
        ExposeSideFloatMap(ref undrainedDayAccumBySide, "EM.UndrainedDayAccumSideKeys", "EM.UndrainedDayAccumSideValues");
        ExposeSideFloatMap(ref gentleReliefDayAccumBySide, "EM.GentleReliefDayAccumSideKeys", "EM.GentleReliefDayAccumSideValues");
        ExposeSideFloatMap(ref hardEngorgeDayAccumBySide, "EM.HardEngorgeDayAccumSideKeys", "EM.HardEngorgeDayAccumSideValues");
        ExposeSideFloatMap(ref lastGatherGentleBySide, "EM.LastGatherGentleSideKeys", "EM.LastGatherGentleSideValues");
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
            // lastGatheredTick<0 表示从未排奶；心情用 Lactating.ageTicks 回退。勿填成「刚挤过」
            EnsureAllowedLists();
        }
        SyncBaseFullness();
    }

    static void ExposeSideFloatMap(ref Dictionary<string, float> map, string keysLabel, string valuesLabel)
    {
        List<string> keys = (Scribe.mode == LoadSaveMode.Saving && map != null) ? map.Keys.ToList() : new List<string>();
        List<float> vals = (Scribe.mode == LoadSaveMode.Saving && map != null) ? map.Values.ToList() : new List<float>();
        Scribe_Collections.Look(ref keys, keysLabel, LookMode.Value);
        Scribe_Collections.Look(ref vals, valuesLabel, LookMode.Value);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        map ??= new Dictionary<string, float>();
        map.Clear();
        if (keys == null || vals == null || keys.Count != vals.Count) return;
        for (int i = 0; i < keys.Count; i++)
            if (!string.IsNullOrEmpty(keys[i]))
                map[keys[i]] = vals[i];
    }

    public float GetSideWeaningFactor(string key)
    {
        if (string.IsNullOrEmpty(key) || weaningFactorBySide == null || !weaningFactorBySide.TryGetValue(key, out float v))
            return 1f;
        return Mathf.Clamp(v, 0.05f, 1f);
    }

    public float GetSideWeaningFlowRatio(string key)
    {
        float avg = Mathf.Clamp(weaningFactor, 0.05f, 1f);
        return GetSideWeaningFactor(key) / Mathf.Max(0.05f, avg);
    }

    internal float GetSideMapValue(Dictionary<string, float> map, string key, float fallback)
    {
        if (string.IsNullOrEmpty(key) || map == null || !map.TryGetValue(key, out float v))
            return fallback;
        return v;
    }

    internal void SetSideWeaningFactor(string key, float value)
    {
        if (string.IsNullOrEmpty(key)) return;
        weaningFactorBySide ??= new Dictionary<string, float>();
        weaningFactorBySide[key] = Mathf.Clamp(value, 0.05f, 1f);
    }

    internal float GetSideUndrained(string key) => GetSideMapValue(undrainedDayAccumBySide, key, 0f);
    internal float GetSideGentleRelief(string key) => GetSideMapValue(gentleReliefDayAccumBySide, key, 0f);
    internal float GetSideHardEngorge(string key) => GetSideMapValue(hardEngorgeDayAccumBySide, key, 0f);

    internal void SetSideUndrained(string key, float value)
    {
        if (string.IsNullOrEmpty(key)) return;
        undrainedDayAccumBySide ??= new Dictionary<string, float>();
        undrainedDayAccumBySide[key] = Mathf.Max(0f, value);
    }

    internal void SetSideGentleRelief(string key, float value)
    {
        if (string.IsNullOrEmpty(key)) return;
        gentleReliefDayAccumBySide ??= new Dictionary<string, float>();
        gentleReliefDayAccumBySide[key] = Mathf.Max(0f, value);
    }

    internal void SetSideHardEngorge(string key, float value)
    {
        if (string.IsNullOrEmpty(key)) return;
        hardEngorgeDayAccumBySide ??= new Dictionary<string, float>();
        hardEngorgeDayAccumBySide[key] = Mathf.Max(0f, value);
    }

    internal bool GetSideLastGatherGentle(string key) => GetSideMapValue(lastGatherGentleBySide, key, 0f) > 0.5f;

    internal void SetSideLastGatherGentle(string key, bool gentle)
    {
        if (string.IsNullOrEmpty(key)) return;
        lastGatherGentleBySide ??= new Dictionary<string, float>();
        lastGatherGentleBySide[key] = gentle ? 1f : 0f;
    }

    internal void RecordSessionDrain(string key, float take)
    {
        if (string.IsNullOrEmpty(key) || take <= 0f) return;
        sessionDrainAmounts ??= new Dictionary<string, float>();
        if (sessionDrainAmounts.TryGetValue(key, out float prev))
            sessionDrainAmounts[key] = prev + take;
        else
            sessionDrainAmounts[key] = take;
    }

    public void ResetSideWeaning()
    {
        weaningFactor = 1f;
        undrainedDayAccum = 0f;
        gentleReliefDayAccum = 0f;
        hardEngorgeDayAccum = 0f;
        weaningFactorBySide?.Clear();
        undrainedDayAccumBySide?.Clear();
        gentleReliefDayAccumBySide?.Clear();
        hardEngorgeDayAccumBySide?.Clear();
        lastGatherGentleBySide?.Clear();
        sessionDrainAmounts?.Clear();
    }

    internal void RefreshAverageWeaning(IReadOnlyList<BreastPoolEntry> entries)
    {
        if (entries == null || entries.Count == 0)
        {
            weaningFactor = 1f;
            return;
        }
        float sum = 0f;
        float undrained = 0f;
        float gentle = 0f;
        float hard = 0f;
        for (int i = 0; i < entries.Count; i++)
        {
            string key = entries[i].Key;
            sum += GetSideWeaningFactor(key);
            undrained += GetSideUndrained(key);
            gentle += GetSideGentleRelief(key);
            hard += GetSideHardEngorge(key);
        }
        weaningFactor = sum / entries.Count;
        undrainedDayAccum = undrained / entries.Count;
        gentleReliefDayAccum = gentle / entries.Count;
        hardEngorgeDayAccum = hard / entries.Count;
    }

    /// <summary>最近任意排奶 tick；供 ThoughtWorker_LongTimeNotMilked。</summary>
    public int LastGatheredTick => lastGatheredTick;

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

        if (parent.IsHashIntervalTick(250) && parent is Pawn dbhPawn)
            DubsBadHygieneCompat.OnPawnRareTick(dbhPawn, this);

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
                capacityAdaptation = Mathf.Clamp(capacityAdaptation, 0f, GetAdaptationCapacityCap(baseMax));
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

}

