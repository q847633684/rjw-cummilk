using System.Collections.Generic;
using System.Linq;
using MilkCum.Core;
using MilkCum.Core.Settings;
using MilkCum.Fluids.Lactation.Hediffs;
using MilkCum.Fluids.Lactation.Helpers;
using MilkCum.Fluids.Lactation.Jobs;
using MilkCum.Core.Constants;
using MilkCum.Fluids.Shared.Data;
using MilkCum.RJW;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Fluids.Lactation.Comps;

/// <summary>平等挤奶 Comp：池存储与同步见 PoolStorage；进水/溢出/回缩见 Inflow；扣量见 Drain；流速与产奶见 Milking。见 记忆库/docs/泌乳系统逻辑图。</summary>
public partial class CompEquallyMilkable : CompMilkable
{
    protected Pawn Pawn => parent as Pawn;
    /// <summary>产出周期已移除，挤奶间隔固定为 1 天（水池模型不依赖此值）</summary>
    protected override int GatherResourcesIntervalDays => 1;
    // 统一数据源：vanilla 的 ResourceAmount 也改为使用乳池单位（Fullness），避免 milkAmount 与实际产出/扣量产生歧义。
    protected override int ResourceAmount => (int)Fullness;
    protected override ThingDef ResourceDef => Pawn.MilkDef();
    // 对应的浮点资源量同样以乳池单位表示。
    protected virtual float fResourceAmount => Fullness;
    /// <summary>吸奶 session 累计量（池单位，1 池 = 1 瓶）。吸奶统一到 Drain 后由 ChildcareHelper 累加，结束时用于 amountFed/心情/outcomeDoers。</summary>
    public float breastfedAmount = 0f;
    public float maxFullness = 1f;
    /// <summary>缓存基础容量（GetLeft+GetRight），每 600 tick 刷新，减少每 60 tick 重复计算。</summary>
    private float cachedBaseMaxFullness = 1f;
    private int lastBaseCapacityTick = -1;
    private const int BaseCapacityCacheInterval = 600;

    /// <summary>储奶字典：键为 <c>稳定基键_L/_R</c>（或动物等 Fallback 路径），非枚举名字符串；Fullness = Sum(Values)。</summary>
    private Dictionary<string, float> breastFullness = new Dictionary<string, float>();

    /// <summary>当前总奶量（0~maxFullness），= breastFullness.Values.Sum()；对外只读。</summary>
    public new float Fullness
    {
        get
        {
            if (breastFullness == null || breastFullness.Count == 0) return 0f;
            float sum = 0f;
            foreach (var v in breastFullness.Values) sum += v;
            return sum;
        }
    }

    /// <summary>虚拟左槽（<see cref="FluidSiteKind.BreastLeft"/>）水位。</summary>
    public float LeftFullness => GetSideFullnessSum(isLeftSide: true);
    /// <summary>虚拟右槽（<see cref="FluidSiteKind.BreastRight"/>）水位。</summary>
    public float RightFullness => GetSideFullnessSum(isLeftSide: false);
    private MilkSettings milkSettings = null;
    public MilkSettings MilkSettings
    {
        get
        {
            if (milkSettings == null && parent is Pawn pw) milkSettings = pw.GetDefaultMilkSetting();
            return milkSettings;
        }
    }
    /// <summary>谁可以对我进行「吸奶/哺乳」（直接吸奶）。空=动态默认。</summary>
    internal List<Pawn> allowedBreastfeeders = new();
    /// <summary>谁可以对我「手挤」。空=动态默认。Scribe 键仍为 AllowedMilkers。</summary>
    internal List<Pawn> allowedMilkers = new();
    /// <summary>谁可以对我「机器挤」（台/管道等）。空=动态默认。</summary>
    internal List<Pawn> allowedMachineMilkers = new();
    /// <summary>谁可以使用我产出的奶制品。空=动态默认。</summary>
    internal List<Pawn> allowedConsumers = new();
    /// <summary>谁可以使用我产出的精液制品。空=动态默认。</summary>
    internal List<Pawn> allowedCumConsumers = new();
    private int updateTick = 0;
    private bool cachedActive = false;
    /// <summary>满池溢出：累计溢出量，达到阈值时生成地面污物（不扣水位）</summary>
    private float overflowAccumulator = 0f;
    /// <summary>10.8-6：最近一次被挤奶的游戏 tick，用于「长时间未挤奶」心情判定</summary>
    private int lastGatheredTick = -1;
    /// <summary>各物理池 key 连续「达基础容量满阈」的累计 tick，用于瘀积/MTB/信件；与 breastFullness 同周期更新。</summary>
    private Dictionary<string, int> ticksFullPoolByKey = new Dictionary<string, int>();
    /// <summary>3.3 满池事件：上次发送「需要挤奶」信件的 tick，避免刷屏</summary>
    private int lastFullPoolLetterTick = -1;
    /// <summary>3.3 满池信件：上次发送时的游戏日，用于「每 Pawn 每日最多一封」限制</summary>
    private int lastFullPoolLetterDay = -1;
    /// <summary>双相组织适应：快速可逆分量（短期涨落）。</summary>
    private float capacityAdaptationFast;
    /// <summary>双相组织适应：慢速重塑分量（长期结构变化）。</summary>
    private float capacityRemodelSlow;
    /// <summary>事件驱动进水子步长突发剩余 tick；&gt;0 时使用高频子步推进。</summary>
    private int inflowEventBurstTicksRemaining;
    /// <summary>2.3：药物泌乳状态缓存；仅状态变化时增删 EM_LactatingGain，检查间隔 60 tick</summary>
    private bool cachedWasLactatingWithDrugInduced = false;
    /// <summary>满池溢出累计量（仅 Debug 显示用）</summary>
    internal float OverflowAccumulator => overflowAccumulator;
    /// <summary>上一轮 UpdateMilkPools 是否执行过向基础容量的回缩；界面仅在有回缩时显示回缩吸收。</summary>
    private bool hadShrinkLastStep = false;
    /// <summary>上一轮回缩时折算的「每日回缩吸收营养」，供 GetReabsorbedNutritionPerDay 直接返回，避免 UI/Needs 读取时再次遍历 entries。</summary>
    private float cachedReabsorbedNutritionPerDay = 0f;
    /// <summary>用于 PoolTickLog：记录每乳池侧本步前的满度，避免每次 UpdateMilkPools 分配新字典。</summary>
    private readonly Dictionary<string, float> fullnessBeforePerKeyCache = new Dictionary<string, float>();
    /// <summary>用于 PoolTickLog：记录每乳池侧本步回缩量，避免每次 UpdateMilkPools 分配新字典。</summary>
    private readonly Dictionary<string, float> reabsorbedPerKeyCache = new Dictionary<string, float>();
    /// <summary>单一泌乳轴进水：复用累加字典，避免每 60tick 分配。</summary>
    private Dictionary<string, float> inflowSharedFlowAccByKey;
    private Dictionary<string, float> inflowSharedPAccByKey;
    private Dictionary<string, float> inflowSharedLAccByKey;
    private Dictionary<string, float> inflowSharedCAccByKey;
    /// <summary>单一泌乳轴进水：复用 substep 行缓冲，避免 substeps×每步分配数组。</summary>
    private FluidPoolEntry[] inflowSharedRowEArr;
    private float[] inflowSharedRowCurArr;
    private float[] inflowSharedRowScArr;
    private string[] inflowSharedRowKeyArr;
    private MilkPoolInflowSimulator.SideChannelFactors[] inflowSharedRowChanArr;
    private float[] inflowSharedRowWArr;
    /// <summary>UpdateMilkPools 复用的导管网络，避免每 60tick new + LINQ 排序。</summary>
    private FluidPoolNetwork cachedInflowNetwork;
    /// <summary>统计：累计产奶量（池单位），用于成就/UI</summary>
    private float totalDrainedLifetime;
    /// <summary>统计：被挤奶/吸奶次数（每次 SpawnBottles 或等效产出计 1）</summary>
    private int gatherCountLifetime;
    /// <summary>统计：满池溢出触发污物次数</summary>
    private int overflowEventCount;

    /// <summary>池逻辑在 UpdateMilkPools 中写入：本步实际进水流速（池单位/天），供 UI 直接读取，与回缩/溢出等逻辑一致。不存档。</summary>
    internal float CachedFlowPerDayForDisplay;
    /// <summary>写入 CachedFlowPerDayForDisplay 时的游戏 tick，用于判断缓存是否有效（60 tick 内有效）。</summary>
    internal int CachedFlowTick = -1;
    /// <summary>池逻辑在 UpdateMilkPools 中按 key 写入的每乳池侧流速（池单位/天），供 GetFlowPerDayForBreastSides 等直接读取，不存档。</summary>
    internal Dictionary<string, float> CachedFlowPerDayByKey;
    /// <summary>池逻辑中按实际进水流速加权的压力/喷乳反射/状态因子，供 GetFlowPerDayBreakdown 悬停显示，不存档。</summary>
    internal float CachedPressureForDisplay, CachedLetdownForDisplay, CachedConditionsForDisplay;
    /// <summary>每 60 tick 在 CompTick 中刷新，供 IsCachedFlowValid 使用，避免每次调用 Find.TickManager.TicksGame。</summary>
    private int cachedTicksGameForFlow = -1;
    /// <summary>兼容桥接：记录最近一次由 <see cref="SyncBaseFullness"/> 写入基类 <c>fullness</c> 的值（0..1 归一化，调试用）。</summary>
    private float lastSyncedBaseFullness = -1f;
    /// <summary>外部改写 <c>fullness</c> 的检测阈值，避免浮点抖动。</summary>
    private const float ExternalFullnessWriteEpsilon = 0.0005f;

    /// <summary>原版 <see cref="CompMilkable"/> / 月经奶条期望的满度分母：与 <see cref="CompTick"/> 中 stretchTotal 一致（有条目时为各侧撑大之和，否则为 <c>maxFullness</c>）。</summary>
    internal float GetCompMilkableDisplayFullnessDenominator()
    {
        var entries = GetCachedEntries();
        float d = entries.Count > 0 ? SumStretchCapsForEntries(entries) : maxFullness;
        return Mathf.Max(PoolModelConstants.FloatDustEpsilon, d);
    }

    /// <summary>缓存是否在 60 tick 内有效。</summary>
    internal bool IsCachedFlowValid() => CachedFlowTick >= 0 && cachedTicksGameForFlow >= 0 && (cachedTicksGameForFlow - CachedFlowTick) <= 60;

    /// <summary>池基础总容量（按 entries 累加），供 RJW 撑大/回缩同步用；无条目时退回 maxFullness - CapacityAdaptation。</summary>
    internal float GetPoolBaseTotal()
    {
        var entries = GetCachedEntries();
        if (entries.Count == 0)
            return !ModIntegrationGates.RjwModActive ? 0f : Mathf.Max(0.01f, maxFullness - CapacityAdaptation);
        float sum = 0f;
        for (int i = 0; i < entries.Count; i++) sum += entries[i].Capacity;
        return Mathf.Max(0.01f, sum);
    }

    /// <summary>Σ(基容×撑大系数)，与进水/顶格一致；<paramref name="entries"/> 为空时为 0。</summary>
    internal static float SumStretchCapsForEntries(List<FluidPoolEntry> entries)
    {
        float s = 0f;
        if (entries != null)
            for (int i = 0; i < entries.Count; i++) s += PoolModelConstants.CapacityStretchCap(entries[i].Capacity);
        return s;
    }
    /// <summary>池撑大总容量（= 基础×StretchCapFactor），供 RJW 撑大/回缩同步用。</summary>
    internal float GetPoolStretchTotal() => PoolModelConstants.CapacityStretchCap(GetPoolBaseTotal());
    /// <summary>池基础总容量（含组织适应摊入各乳池侧后的 entries 之和），与 maxFullness 一致；供 UI/外部读取。</summary>
    public float GetPoolBaseCapacityTotal() => GetPoolBaseTotal();
    /// <summary>物理撑大总容量（池内可蓄满上限）；UI 满度分母、乳腺炎比例等应优先用本值而非仅 maxFullness。</summary>
    public float GetPoolStretchCapacityTotal() => GetPoolStretchTotal();
    /// <summary>组织适应总增量（快适应+慢重塑）；由 GetBreastPoolEntries 按比例摊入各 FluidPoolEntry.Capacity。</summary>
    internal float CapacityAdaptation => capacityAdaptationFast + capacityRemodelSlow;
    /// <summary>取指定 key 的缓存流速（池单位/天），无缓存或 key 不存在则返回 0。</summary>
    internal float GetCachedFlowPerDayForKey(string key) => CachedFlowPerDayByKey != null && CachedFlowPerDayByKey.TryGetValue(key, out float v) ? v : 0f;
    /// <summary>获取缓存的总流速（池单位/天），缓存无效时返回 0。</summary>
    internal float GetTotalFlowPerDayCached() => IsCachedFlowValid() ? CachedFlowPerDayForDisplay : 0f;
    /// <summary>获取缓存的指定 key 流速（池单位/天），若缓存失效则返回 0。</summary>
    internal float GetFlowPerDayForKeyCached(string key) => IsCachedFlowValid() ? GetCachedFlowPerDayForKey(key) : 0f;

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref breastfedAmount, "BreastfedAmount", 0f);
        Scribe_Values.Look(ref overflowAccumulator, "PoolOverflowAccumulator", 0f);
        Scribe_Values.Look(ref lastGatheredTick, "PoolLastGatheredTick", -1);
        List<string> ticksFullKeys = null;
        List<int> ticksFullVals = null;
        if (Scribe.mode == LoadSaveMode.Saving && ticksFullPoolByKey != null && ticksFullPoolByKey.Count > 0)
        {
            ticksFullKeys = ticksFullPoolByKey.Keys.ToList();
            ticksFullVals = ticksFullPoolByKey.Values.ToList();
        }
        Scribe_Collections.Look(ref ticksFullKeys, "EM.MilkPoolTicksFullKeys", LookMode.Value);
        Scribe_Collections.Look(ref ticksFullVals, "EM.MilkPoolTicksFullVals", LookMode.Value);
        Scribe_Values.Look(ref lastFullPoolLetterTick, "PoolLastFullPoolLetterTick", -1);
        Scribe_Values.Look(ref lastFullPoolLetterDay, "EM.LastFullPoolLetterDay", -1);
        Scribe_Values.Look(ref capacityAdaptationFast, "EM.CapacityAdaptationFast", 0f);
        Scribe_Values.Look(ref capacityRemodelSlow, "EM.CapacityRemodelSlow", 0f);
        Scribe_Values.Look(ref totalDrainedLifetime, "EM.TotalDrainedLifetime", 0f);
        Scribe_Values.Look(ref gatherCountLifetime, "EM.GatherCountLifetime", 0);
        Scribe_Values.Look(ref overflowEventCount, "EM.OverflowEventCount", 0);
        Scribe_Collections.Look(ref breastFullness, "EM.MilkBreastFullnessByKey", LookMode.Value, LookMode.Value);
        if (Scribe.mode != LoadSaveMode.Saving)
            breastFullness ??= new Dictionary<string, float>();
        Scribe_Deep.Look(ref milkSettings, "MilkSettings");
        Scribe_Collections.Look(ref allowedBreastfeeders, "AllowedBreastfeeders", LookMode.Reference);
        Scribe_Collections.Look(ref allowedMilkers, "AllowedMilkers", LookMode.Reference);
        Scribe_Collections.Look(ref allowedMachineMilkers, "AllowedMachineMilkers", LookMode.Reference);
        Scribe_Collections.Look(ref allowedConsumers, "AllowedConsumers", LookMode.Reference);
        Scribe_Collections.Look(ref allowedCumConsumers, "AllowedCumConsumers", LookMode.Reference);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            ticksFullPoolByKey ??= new Dictionary<string, int>();
            ticksFullPoolByKey.Clear();
            if (ticksFullKeys != null && ticksFullVals != null && ticksFullKeys.Count == ticksFullVals.Count)
            {
                for (int i = 0; i < ticksFullKeys.Count; i++)
                    if (!string.IsNullOrEmpty(ticksFullKeys[i]))
                        ticksFullPoolByKey[ticksFullKeys[i]] = Mathf.Max(0, ticksFullVals[i]);
            }
            EnsureAllowedLists();
            if (milkSettings == null && parent is Pawn pawn)
                milkSettings = pawn.GetDefaultMilkSetting();
            if (lastGatheredTick < 0)
                lastGatheredTick = Find.TickManager.TicksGame;
        }
        SyncBaseFullness();
    }

    /// <summary>10.8-6：最近一次被挤奶的游戏 tick；供 ThoughtWorker_LongTimeNotMilked 使用</summary>
    public int LastGatheredTick => lastGatheredTick;

    /// <summary>确保列表非 null、移除无效引用。空名单=动态默认，不再预填。</summary>
    public void EnsureAllowedLists()
    {
        SanitizeAllowedRef(ref allowedBreastfeeders);
        SanitizeAllowedRef(ref allowedMilkers);
        SanitizeAllowedRef(ref allowedMachineMilkers);
        SanitizeAllowedRef(ref allowedConsumers);
        SanitizeAllowedRef(ref allowedCumConsumers);
    }

    private static void SanitizeAllowedRef(ref List<Pawn> list)
    {
        list ??= new List<Pawn>();
        list.RemoveAll(p => p == null || p.Destroyed);
    }

    /// <summary>仅做纯判断，不修改健康系统。无乳房（无乳池）时不执行泌乳逻辑。Hediff 的增删在 CompTick 的 EnsureLactatingHediffFromConditions 中执行。getter 无副作用，仅返回最近一次 RefreshActive 的结果。</summary>
    protected override bool Active => cachedActive;

    /// <summary>显式刷新并返回当前是否处于可泌乳活动状态；CompTick 每 60 tick 调用，避免 getter 产生隐式状态变更。</summary>
    internal bool IsActiveNow()
    {
        if (parent.Faction == null || parent is not Pawn pawn || !parent.SpawnedOrAnyParentSpawned || !pawn.IsColonyPawn()
            || !ModIntegrationGates.RjwModActive)
        {
            cachedActive = false;
            return false;
        }
        // 先做廉价判断，避免非泌乳者每秒 GetCachedEntries。
        if (!pawn.IsLactating() || !pawn.IsMilkable())
        {
            cachedActive = false;
            return false;
        }
        int n = pawn == Pawn ? GetCachedEntries().Count : pawn.GetResolvedBreastPoolEntries().Count;
        cachedActive = n > 0;
        return cachedActive;
    }

    public override void CompTick()
    {
        if (!parent.IsHashIntervalTick(60)) return;
        int now = Find.TickManager.TicksGame;
        cachedTicksGameForFlow = now;
        updateTick = now + 120;
        bool rjw = ModIntegrationGates.RjwModActive;

        // 120tick：慢变健康维护（含可能「从不泌乳→泌乳」）；须在 Active 早退之前。
        if (parent.IsHashIntervalTick(120))
        {
            EnsureEntriesCacheDirtyIfBreastCountChanged();
            if (rjw && Pawn != null)
            {
                MilkRelatedHealthHelper.EnsureLactatingHediffFromConditions(Pawn);
                ApplyDrugInducedLactationEffects();
            }
        }

        IsActiveNow();

        // 非活动：跳过容量/组织适应/进水；胀满/瘀积仅在有奶量时偶尔更新。
        if (!cachedActive)
        {
            if (parent.IsHashIntervalTick(120) && rjw && Pawn != null && Fullness > 0.001f)
            {
                MilkRelatedHealthHelper.UpdateBreastsEngorged(Pawn, this);
                MilkRelatedHealthHelper.UpdateLactationalMilkStasis(Pawn, this);
            }
            if (!rjw && parent is Pawn)
            {
                cachedBaseMaxFullness = 0f;
                maxFullness = 0f;
                lastBaseCapacityTick = now;
                if (Fullness > 0f) SetFullness(0f, 0f);
            }
            return;
        }

        if (parent is Pawn p && rjw)
        {
            bool tissue = MilkCumSettings.enableTissueAdaptation;
            if (cachedEntries == null || (now - lastBaseCapacityTick) > BaseCapacityCacheInterval)
            {
                float dualBase = RjwBreastPoolEconomy.GetTotalDualPoolBaseCapacityBeforeAdaptation(p);
                cachedBaseMaxFullness = dualBase >= 0.01f
                    ? dualBase
                    : Mathf.Max(0.01f, p.GetLeftBreastCapacityFactor() + p.GetRightBreastCapacityFactor());
                lastBaseCapacityTick = now;
            }
            float baseMax = cachedBaseMaxFullness;
            if (tissue)
            {
                float effectiveMax = baseMax + CapacityAdaptation;
                float P = effectiveMax > 0f ? Mathf.Clamp01(Fullness / effectiveMax) : 0f;
                float daysPassed = 60f / GenDate.TicksPerDay;
                float theta = Mathf.Max(0f, MilkCumSettings.adaptationTheta);
                float omega = Mathf.Max(0f, MilkCumSettings.adaptationOmega);
                capacityAdaptationFast += daysPassed * (theta * Mathf.Max(P - 0.80f, 0f) - omega * (1f - P));
                capacityRemodelSlow += daysPassed * (
                    Mathf.Max(0f, MilkCumSettings.adaptationSlowTheta) * Mathf.Max(P - 0.90f, 0f)
                    - Mathf.Max(0f, MilkCumSettings.adaptationSlowOmega) * Mathf.Max(0f, 0.95f - P));
                float capMax = baseMax * Mathf.Clamp(MilkCumSettings.adaptationCapMaxRatio, 0f, 1f);
                capacityAdaptationFast = Mathf.Clamp(capacityAdaptationFast, 0f, capMax);
                capacityRemodelSlow = Mathf.Clamp(capacityRemodelSlow, 0f, capMax);
            }
            maxFullness = baseMax + CapacityAdaptation;
            if (tissue) SetEntriesCacheDirty();
            var entriesForCap = GetCachedEntries();
            float stretchTotal = entriesForCap.Count > 0 ? SumStretchCapsForEntries(entriesForCap) : maxFullness;
            if (Fullness > stretchTotal) SetFullness(stretchTotal, stretchTotal);
            TryBridgeExternalWrites(stretchTotal);
        }

        if (parent.IsHashIntervalTick(120) && rjw && Pawn != null)
        {
            MilkRelatedHealthHelper.UpdateBreastsEngorged(Pawn, this);
            MilkRelatedHealthHelper.UpdateLactationalMilkStasis(Pawn, this);
        }

        var map = Pawn?.MapHeld;
        bool onCurrentMap = map != null && map == Find.CurrentMap;
        int interval = onCurrentMap ? 60 : (map == null ? PoolModelConstants.LODIntervalNotOnMapTicks : 300);
        if (onCurrentMap || parent.IsHashIntervalTick(interval))
        {
            UpdateMilkPools();
            if (inflowEventBurstTicksRemaining > 0)
                inflowEventBurstTicksRemaining = Mathf.Max(0, inflowEventBurstTicksRemaining - 60);
            if (Pawn != null && Pawn.IsInLactatingState())
            {
                if (Pawn.LactatingHediffComp() is { } lactatingComp
                    && lactatingComp.TryConsumeNextPermanentGainMilestone())
                    RJWLactatingBreastSizeGameComponent.ApplyPermanentBreastGain(Pawn);
                RJWLactatingBreastSizeGameComponent.SyncRJWBreastSeverityFromPool(Pawn);
                RjwExtendedCouplings.ApplyHighPoolThoughtIfNeeded(Pawn, this);
            }
        }
        if (parent.IsHashIntervalTick(2000) && rjw)
        {
            MilkRelatedHealthHelper.TryTriggerMastitisFromMtb(Pawn, this);
            MilkRelatedHealthHelper.TryTriggerBreastAbscessFromMtb(Pawn, this);
        }
    }

    /// <summary>由 GameComponent 每 2500 tick 集中调用，移除已销毁/空的 allowed 列表引用。</summary>
    internal void CleanupAllowedLists()
    {
        allowedBreastfeeders?.RemoveAll(p => p == null || p.Destroyed);
        allowedMilkers?.RemoveAll(p => p == null || p.Destroyed);
        allowedMachineMilkers?.RemoveAll(p => p == null || p.Destroyed);
        allowedConsumers?.RemoveAll(p => p == null || p.Destroyed);
        allowedCumConsumers?.RemoveAll(p => p == null || p.Destroyed);
    }

    /// <summary>药物诱发泌乳时仅添加 EM_LactatingGain。每 120 tick 检查一次，状态变化时才增删（有缓存，减少重复查找）</summary>
    private void ApplyDrugInducedLactationEffects()
    {
        if (Pawn == null || !Pawn.RaceProps.Humanlike || MilkCumDefOf.EM_LactatingGain == null) return;
        bool nowDrug = Pawn.IsLactating() && Pawn.HasDrugInducedLactation();
        if (cachedWasLactatingWithDrugInduced == nowDrug) return;
        cachedWasLactatingWithDrugInduced = nowDrug;
        var gain = Pawn.health.hediffSet.GetFirstHediffOfDef(MilkCumDefOf.EM_LactatingGain);
        if (nowDrug)
        {
            if (gain == null) Pawn.health.AddHediff(MilkCumDefOf.EM_LactatingGain, Pawn.GetBreastOrChestPart());
        }
        else if (gain != null) Pawn.health.RemoveHediff(gain);
    }

    /// <summary>是否有躯干/乳房损伤；委托给 MilkRelatedHealthHelper，供炎症模型等使用</summary>
    public static bool HasTorsoOrBreastInjury(Pawn pawn) => MilkRelatedHealthHelper.HasTorsoOrBreastInjury(pawn);
    /// <summary>是否允许被该泌乳者自动喂食。仅看 canBeFed 开关；不再使用「谁可以喂我」列表（参数保留供调用方语义，未参与判定）。</summary>
    public bool AllowedToBeAutoFedBy(Pawn _) => MilkSettings?.canBeFed == true;

    /// <summary>挤奶/吸奶扣池后按侧降低炎症 I。</summary>
    public void NotifyInflammationDrain(Dictionary<string, float> drainedByKey)
    {
        if (drainedByKey == null || drainedByKey.Count == 0) return;
        Pawn?.LactatingHediffComp()?.ApplyDrainInflammationRelief(drainedByKey, this);
    }

    /// <summary>触发事件驱动进水子步长突发窗口（吸奶/挤奶/高潮等短时刺激后）。</summary>
    internal void TriggerInflowEventBurst()
    {
        int dur = Mathf.Max(0, MilkCumSettings.inflowEventBurstDurationTicks);
        if (dur <= 0) return;
        inflowEventBurstTicksRemaining = Mathf.Max(inflowEventBurstTicksRemaining, dur);
    }

    /// <summary>当前是否处于事件驱动进水子步长突发窗口。</summary>
    internal bool IsInflowEventBurstActive() => inflowEventBurstTicksRemaining > 0;

    /// <summary>
    /// 基类 <c>fullness</c> 与泌乳 <c>Charge</c> 的外部改写桥接回乳池（设置项）；在池顶格校正之后调用。
    /// 回写经 <see cref="ApplyExternalTotalTarget"/> → <see cref="SetFullness"/>，按 key/侧比例保留虚拟左右，而非均分打乱分布。
    /// </summary>
    private void TryBridgeExternalWrites(float stretchTotal)
    {
        float pool = Fullness;
        float denom = Mathf.Max(PoolModelConstants.FloatDustEpsilon, stretchTotal);
        float normalizedFromPool = Mathf.Clamp01(pool / denom);
        // 基类 fullness 现为 0..1；与池归一化一致则不桥接。>1 仍按「旧式绝对量」解释以兼容外部 mod。
        if (MilkCumSettings.bridgeExternalCompMilkableFullness && Mathf.Abs(fullness - normalizedFromPool) > ExternalFullnessWriteEpsilon)
        {
            float targetAbs = fullness > 1.0001f
                ? Mathf.Clamp(fullness, 0f, stretchTotal)
                : Mathf.Clamp(fullness * denom, 0f, stretchTotal);
            ApplyExternalTotalTarget(targetAbs, stretchTotal, "CompMilkable.fullness bridge");
        }
        if (MilkCumSettings.bridgeExternalLactatingCharge && Pawn?.LactatingHediffComp() is { } lact
            && Mathf.Abs(lact.Charge - pool) > ExternalFullnessWriteEpsilon)
            ApplyExternalTotalTarget(Mathf.Clamp(lact.Charge, 0f, stretchTotal), stretchTotal, "HediffComp_Lactating.Charge bridge");
    }
}
