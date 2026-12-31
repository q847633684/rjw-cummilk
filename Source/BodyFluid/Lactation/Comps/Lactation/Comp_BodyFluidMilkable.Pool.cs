using System.Collections.Generic;
using System.Linq;
using BodyFluid.Core;
using RimWorld;
using rjw;
using UnityEngine;
using Verse;
using BodyFluid.Compat;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

public partial class Comp_BodyFluidMilkable : CompMilkable
{

    static float SumEntryCapacity(IReadOnlyList<BreastPoolEntry> entries, float emptyFallback)
    {
        if (entries == null || entries.Count == 0) return emptyFallback;
        float sum = 0f;
        for (int i = 0; i < entries.Count; i++)
            sum += entries[i].Capacity;
        return sum;
    }

    /// <summary>组织适应容量硬顶（绝对量）；与池间隔更新共用钳制口径。</summary>
    public static float GetAdaptationCapacityCap(float baseMax)
    {
        float ratio = Mathf.Clamp(BodyFluidSettings.adaptationCapMaxRatio, 0f, 1f);
        return Mathf.Max(0f, baseMax) * ratio;
    }

    /// <summary>一次性提高适应容量（钳制到设置上限；同步按比例分摊至各活跃侧）。</summary>
    public void AddCapacityAdaptation(float amount)
    {
        if (amount <= 0f) return;
        var entries = OpBreastPoolEntries();
        float baseMax = Mathf.Max(0.01f, Pawn != null ? SumEntryCapacity(entries, 0f) : maxFullness);
        float capMax = GetAdaptationCapacityCap(baseMax);
        capacityAdaptationBySide ??= new Dictionary<string, float>();
        if (entries != null && entries.Count > 0)
        {
            float sum = 0f;
            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                if (string.IsNullOrEmpty(e.Key)) continue;
                float share = amount * (e.Capacity / baseMax);
                float cur = capacityAdaptationBySide.TryGetValue(e.Key, out float av) ? av : 0f;
                float next = Mathf.Clamp(cur + share, 0f, GetAdaptationCapacityCap(e.Capacity));
                capacityAdaptationBySide[e.Key] = next;
                sum += next;
            }
            capacityAdaptation = Mathf.Clamp(sum, 0f, capMax);
        }
        else
        {
            capacityAdaptation = Mathf.Clamp(capacityAdaptation + amount, 0f, capMax);
        }
        maxFullness = baseMax + capacityAdaptation;
        RefreshLactationFoodMaxBonus();
    }

    /// <summary>双池玩法 2：单侧独立增加组织适应容量（偏心喂养 / 追奶 Power Pumping）。</summary>
    public void AddSideCapacityAdaptation(string sideKey, float amount)
    {
        if (string.IsNullOrEmpty(sideKey) || amount <= 0f) return;
        var entries = OpBreastPoolEntries();
        if (entries == null || entries.Count == 0) return;
        float baseMax = Mathf.Max(0.01f, SumEntryCapacity(entries, 0f));
        capacityAdaptationBySide ??= new Dictionary<string, float>();
        float sum = 0f;
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (string.IsNullOrEmpty(e.Key)) continue;
            float cur = capacityAdaptationBySide.TryGetValue(e.Key, out float av) ? av : 0f;
            if (e.Key == sideKey)
                cur = Mathf.Clamp(cur + amount, 0f, GetAdaptationCapacityCap(e.Capacity));
            capacityAdaptationBySide[e.Key] = cur;
            sum += cur;
        }
        capacityAdaptation = Mathf.Clamp(sum, 0f, GetAdaptationCapacityCap(baseMax));
        maxFullness = baseMax + capacityAdaptation;
        RefreshLactationFoodMaxBonus();
    }

    /// <summary>读取指定侧当前组织适应倍率（若无独立记录则回退全胸均值）。</summary>
    public float GetSideAdaptationMultiplier(string sideKey, float sideBaseCap, float fallbackAdaptMult)
    {
        if (string.IsNullOrEmpty(sideKey) || sideBaseCap < 0.01f || capacityAdaptationBySide == null
            || !capacityAdaptationBySide.TryGetValue(sideKey, out float adapt))
            return fallbackAdaptMult;
        float m = Mathf.Max(1f, (sideBaseCap + Mathf.Max(0f, adapt)) / sideBaseCap);
        return m * LactationPhysiologyMath.ParityCapacityMult(lactationParity) * LatexAssimilationSystem.GetBreastCapacityMultiplier(Pawn);
    }

    /// <summary>组织适应后各侧容量乘数；条目 Capacity 为基因后基础，本乘数把适应摊进进水/撑大。</summary>
    public float GetAdaptationCapacityMultiplier()
    {
        var entries = OpBreastPoolEntries();
        float baseMax = SumEntryCapacity(entries, 0f);
        return GetAdaptationCapacityMultiplier(baseMax);
    }

    /// <summary>已有 baseMax（各侧 Capacity 之和）时避免再扫一遍乳池条目。</summary>
    public float GetAdaptationCapacityMultiplier(float baseMax)
    {
        if (baseMax < 0.01f) return 1f;
        float m = Mathf.Max(1f, (baseMax + Mathf.Max(0f, capacityAdaptation)) / baseMax);
        return m * LactationPhysiologyMath.ParityCapacityMult(lactationParity) * LatexAssimilationSystem.GetBreastCapacityMultiplier(Pawn);
    }

    /// <summary>撑大硬顶总容量（含组织适应摊入后的各侧 × 该对 StretchCapFactor）。</summary>
    public float GetStretchTotalCapacity()
    {
        var entries = OpBreastPoolEntries();
        if (entries == null || entries.Count == 0)
            return Mathf.Max(0.01f, maxFullness * PoolModelConstants.StretchCapFactor);
        float baseMax = SumEntryCapacity(entries, 0f);
        return GetStretchTotalCapacity(entries, GetAdaptationCapacityMultiplier(baseMax));
    }

    /// <summary>已有 entries / adaptMult 时避免再扫乳池。</summary>
    public float GetStretchTotalCapacity(IReadOnlyList<BreastPoolEntry> entries, float adaptMult)
    {
        if (entries == null || entries.Count == 0)
            return Mathf.Max(0.01f, maxFullness * PoolModelConstants.StretchCapFactor);
        float sum = 0f;
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            sum += e.Capacity * GetSideAdaptationMultiplier(e.Key, e.Capacity, adaptMult) * e.StretchCapFactor;
        }
        return sum;
    }

    /// <summary>舒适满阈值（胀满 hediff / ticksFullPool）：0.95 × maxFullness（含适应，不含撑大）。</summary>
    public float ComfortFullThreshold => 0.95f * maxFullness;

    /// <summary>扣粮/悬停「池满停产」：已达撑大硬顶，且关压力（开压力时硬顶后仍有微量溢出产奶，继续扣粮）。全部有效侧都是自动停流且各自到硬顶时，即使开着压力也视为停产。</summary>
    public bool IsPoolFullForNutrition()
    {
        if (AreAutoStopSidesAtHardCap()) return true;
        if (Fullness < GetStretchTotalCapacity() - 1E-4f) return false;
        return !BodyFluidSettings.enablePressureFactor;
    }

    /// <summary>自动停流侧到达硬顶后流速为 0；其余侧仍按压力曲线或关压力时的硬顶停流。</summary>
    internal static float SidePressureFactor(bool autoStopWithoutOverflow, float fullness, float stretchCap)
    {
        if (autoStopWithoutOverflow && fullness >= stretchCap - 1e-4f)
            return 0f;
        if (BodyFluidSettings.enablePressureFactor)
            return BodyFluidSettings.GetPressureFactor(fullness / Mathf.Max(0.001f, stretchCap));
        return fullness >= stretchCap ? 0f : 1f;
    }

    bool AreAutoStopSidesAtHardCap()
    {
        if (Pawn == null) return false;
        var entries = OpBreastPoolEntries();
        if (entries == null || entries.Count == 0) return false;
        float adapt = GetAdaptationCapacityMultiplier(SumEntryCapacity(entries, 0f));
        bool any = false;
        for (int i = 0; i < entries.Count; i++)
        {
            BreastPoolEntry e = entries[i];
            if (e.Capacity <= 1e-4f) continue;
            if (!e.AutoStopWithoutOverflow) return false;
            float stretch = e.Capacity * GetSideAdaptationMultiplier(e.Key, e.Capacity, adapt) * e.StretchCapFactor;
            if (GetFullnessForKey(e.Key) < stretch - 1e-4f) return false;
            any = true;
        }
        return any;
    }

    /// <summary>按 key 取该乳当前水位，用于健康页悬停等；无该 key 时返回 0。</summary>
    public float GetFullnessForKey(string key)
    {
        if (string.IsNullOrEmpty(key) || breastFullness == null) return 0f;
        return breastFullness.TryGetValue(key, out float v) ? v : 0f;
    }

    /// <summary>最近一次 UpdateMilkPools 按实际产奶量结算的额外营养/天（净扣，已乘 basis）。</summary>
    float lastAppliedNutritionPerDay;
    /// <summary>最近一次 UpdateMilkPools 按实际产奶量结算的额外能量/天（已乘 basis）。</summary>
    float lastAppliedEnergyPerDay;
    /// <summary>最近一次 UpdateMilkPools 回缩返还营养/天（已乘效率与 basis）。</summary>
    float lastReabsorbedNutritionPerDay;
    int lastNutritionSettleTick = -1;
    public float LastAppliedNutritionPerDay => lastAppliedNutritionPerDay;
    public float LastAppliedEnergyPerDay => lastAppliedEnergyPerDay;
    public float LastReabsorbedNutritionPerDay => lastReabsorbedNutritionPerDay;
    public int LastNutritionSettleTick => lastNutritionSettleTick;

    /// <summary>是否食物奶（CachedNutrition≤ε → nonFood）。</summary>
    public bool IsNonFoodMilk()
    {
        return (Pawn?.MilkDef()?.ingestible?.CachedNutrition ?? 0f) <= DualMilkStoreMath.Epsilon;
    }

    /// <summary>吸奶/哺乳可用：唯一主库（乳池）容量未空。</summary>
    public bool HasSuckleSource()
    {
        if (Pawn == null) return false;
        if (Pawn.HasRealBreastLeafParts() && !Pawn.HasAnyIntactNipple())
            return false;
        var entries = OpBreastPoolEntries();
        float cap = 0f;
        for (int i = 0; i < entries.Count; i++)
        {
            if (Pawn.HasRealBreastLeafParts() && Pawn.IsNippleSideMissing(entries[i].IsLeft))
                continue;
            cap += Mathf.Max(0f, entries[i].Capacity);
        }
        return cap > 1e-4f;
    }

    public float TotalNutrition()
    {
        float per = MilkNutrition.PerPoolUnit(Pawn);
        return DualMilkStoreMath.ComputePoolNutrition(Fullness, per, IsNonFoodMilk());
    }

    public float TotalPoolEquivalent()
    {
        return Mathf.Max(0f, Fullness);
    }

    /// <summary>池达撑大硬顶停产口径（单轨扣粮与悬停共用）。</summary>
    public bool IsDualStoreFullForNutrition() => IsPoolFullForNutrition();

    /// <summary>月经/漏奶 0..1：乳池当前满度 / 基础容量。</summary>
    public float GetCombinedFill01()
    {
        return Mathf.Clamp01(Fullness / Mathf.Max(0.01f, maxFullness));
    }

    /// <summary>回缩保留系数（每 60 tick 一步）：健康度作用于步长，低健康回缩更快。</summary>
    private static float GetShrinkRetentionPerStep(Pawn pawn)
    {
        float healthPercent = 1f;
        if (pawn?.health?.summaryHealth != null)
            healthPercent = Mathf.Clamp(pawn.health.summaryHealth.SummaryHealthPercent, 0.2f, 1f);
        float shrinkStep = Mathf.Clamp(PoolModelConstants.ShrinkPerStep / healthPercent, 0f, 0.2f);
        return 1f - shrinkStep;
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
            float baseCap = e.Capacity * GetSideAdaptationMultiplier(e.Key, e.Capacity, adaptMult);
            if (cur <= baseCap) continue;
            float next = baseCap + (cur - baseCap) * shrinkFactor;
            reabsorbed += cur - next;
        }
        return reabsorbed;
    }

    /// <summary>
    /// 饥饿应急生理回吸收：仅 UrgentlyHungry/Starving 或 CurLevel≤trigger 时，从池抽刚好托到 target 所需量。
    /// trigger/target 对小体型按 MaxLevel×0.15/0.20 取小；返还走 SettleNutrition（含效率折损）。
    /// </summary>
    /// <returns>本步实际从池扣掉的池单位（累加进 reabsorbedThisStep）。</returns>
    float TryDrainEmergencyHungerReabsorb()
    {
        if (!BodyFluidSettings.reabsorbNutritionEnabled || Pawn?.needs?.food == null) return 0f;
        Need_Food food = Pawn.needs.food;
        float maxLevel = Mathf.Max(0.01f, food.MaxLevel);
        // 小体型：绝对锚点按胃容量比例缩小，避免婴儿体型用成人体力阈值
        float trigger = Mathf.Min(PoolModelConstants.EmergencyHungerTriggerLevel, maxLevel * 0.15f);
        float target = Mathf.Min(PoolModelConstants.EmergencyHungerTargetLevel, maxLevel * 0.20f);
        if (target <= trigger + 1E-4f)
            target = Mathf.Min(maxLevel, trigger + 0.05f);
        if (food.CurCategory < HungerCategory.UrgentlyHungry && food.CurLevel > trigger)
            return 0f;
        if (food.CurLevel >= target - 1E-4f) return 0f;

        float perUnit = MilkNutrition.PerPoolUnit(Pawn);
        float efficiency = GetEffectiveReabsorbEfficiency();
        float basis = FoodEnergyHelper.LactationExtraNutritionBasisFactor();
        if (perUnit <= 1E-6f || efficiency <= 1E-6f || basis <= 1E-6f) return 0f;

        // 净营养缺口 / (每池营养×效率×basis) = 需抽池量；效率折损防永动
        float nutritionWanted = target - food.CurLevel;
        float poolNeeded = nutritionWanted / (perUnit * efficiency * basis);
        float toDrain = Mathf.Min(poolNeeded, Fullness);
        if (toDrain <= 1E-6f) return 0f;

        // 生理自吸收：绕过胸部锁，仅从真实乳池抽取。
        return DrainForConsume(toDrain, ignoreBreastLock: true, countAsEmptying: false);
    }

    /// <summary>回缩吸收：优先读池步进实测日速率（已乘 basis）；无缓存时按当前水位估算。</summary>
    public float GetReabsorbedNutritionPerDay()
    {
        if (!BodyFluidSettings.reabsorbNutritionEnabled || Pawn == null || breastFullness == null) return 0f;
        if (lastNutritionSettleTick >= 0)
            return lastReabsorbedNutritionPerDay;
        var entries = OpBreastPoolEntries();
        if (entries.Count == 0) return 0f;
        float baseMax = SumEntryCapacity(entries, 0f);
        float adaptMult = GetAdaptationCapacityMultiplier(baseMax);
        float retention = GetShrinkRetentionPerStep(Pawn);
        float reabsorbedPoolPerStep = ComputeReabsorbPoolThisStep(entries, adaptMult, retention);
        if (reabsorbedPoolPerStep <= 0f) return 0f;
        return reabsorbedPoolPerStep * (60000f / 60f) * MilkNutrition.PerPoolUnit(Pawn)
            * GetEffectiveReabsorbEfficiency()
            * FoodEnergyHelper.LactationExtraNutritionBasisFactor();
    }

    /// <summary>回吸收效率：胸型聚合覆盖（如 Archotech 1.0）优先，否则读设置。</summary>
    public float GetEffectiveReabsorbEfficiency()
    {
        var entries = OpBreastPoolEntries();
        float setting = BodyFluidSettings.reabsorbNutritionEfficiency;
        float ov = BodyFluid.RJW.RJWBreastTypeProfile.AggregateReabsorbEfficiencyOverride(entries, setting);
        if (ov >= 0f) return Mathf.Clamp01(ov);
        return Mathf.Clamp01(setting);
    }

    float ApplySingleOverflowTraits(float overflow, BreastPoolEntry e)
    {
        if (overflow <= 0f) return 0f;
        if (e.AutoStopWithoutOverflow) return 0f;
        return overflow * Mathf.Max(0f, e.OverflowSensitivity);
    }

    public const float BreastContainmentBufferCapFrac = 0.5f;

    /// <summary>罩内/关泵缓冲上限（池单位）。</summary>
    public float BreastContainmentBufferCap()
        => Mathf.Max(0.5f, maxFullness * BreastContainmentBufferCapFrac);

    /// <summary>关泵或仅密封、无开泵装瓶路径时写入罩内缓冲；超出容量不外泄。</summary>
    internal void StoreBreastContainmentOverflow(float amount)
    {
        if (amount <= 0f || Pawn == null) return;
        float cap = BreastContainmentBufferCap();
        float room = Mathf.Max(0f, cap - breastContainmentBuffer);
        breastContainmentBuffer = Mathf.Min(cap, breastContainmentBuffer + Mathf.Min(amount, room));
    }

    /// <summary>开泵后将罩内缓冲灌回泵侧分瓶缓冲。</summary>
    internal void FlushBreastContainmentIntoPump(Comp_PortableBreastPump pump)
    {
        if (pump == null || breastContainmentBuffer <= 1e-4f || Pawn == null) return;
        float take = breastContainmentBuffer;
        breastContainmentBuffer = 0f;
        pump.IngestContainedHarnessMilk(Pawn, take);
    }

    /// <summary>营养/口渴按实际溢出量结算；自动停流侧丢掉的溢出不计。灵敏度只放大污物。</summary>
    static float SingleOverflowForNutrition(float overflow, BreastPoolEntry e)
    {
        if (overflow <= 0f || e.AutoStopWithoutOverflow) return 0f;
        return overflow;
    }

    /// <summary>
    /// 同步基类 fullness：原版 ActiveAndFull 为「Active &amp;&amp; fullness≥1」且不可 override，
    /// 故将「可挤就绪」编码为 fullness≥1，未就绪时写入 &lt;1 的相对进度。
    /// 就绪条件用合计池当量；编码仍用池水位 cur（禁止把 TotalNutrition 原样写入）。
    /// </summary>
    internal void SyncBaseFullness()
    {
        if (_inSyncBaseFullness) return;
        _inSyncBaseFullness = true;
        try
        {
            SyncBaseFullnessCore();
        }
        finally
        {
            _inSyncBaseFullness = false;
        }
    }

    void SyncBaseFullnessCore()
    {
        if (UseVanillaAnimalTrack) return;
        // 先双向对账：同步外部模组对基类 fullness 与原版 Charge 的抽/灌变动回主乳池
        ReconcileExternalBaseDelta();
        Pawn?.LactatingHediffComp()?.ReconcileExternalChargeDelta();

        float eq = TotalPoolEquivalent();
        float maxF = Mathf.Max(0.01f, maxFullness);
        float minG = PoolModelConstants.MinGatherablePool;
        float primary = maxF >= 1f
            ? 1f
            : Mathf.Max(minG, maxF * PoolModelConstants.MilkReadyNearlyFullRatio);
        bool ready = IsMilkReadyToGather();
        float scale;
        if (ready)
        {
            // 严格钳制在 [0, 1]：满足原版 ActiveAndFull (fullness >= 1)，
            // 且避免外部模组 Clamp01(fullness + delta) 将 >1 的大杯值压回 1 触发虚假抽干。
            fullness = 1f;
            scale = Mathf.Max(eq, 1e-4f);
        }
        else
        {
            fullness = Mathf.Clamp(primary > 1E-6f ? eq / primary : 0f, 0f, 0.999f);
            scale = primary > 1E-6f ? primary : 0f;
        }
        _lastWrittenBaseFullness = fullness;
        _lastWrittenBaseScale = scale;
        // 刷新原版 Charge 镜像（已在上文完成对账，此处只写入新镜像值）
        Pawn?.LactatingHediffComp()?.SyncChargeFromPool(triggerGathered: false);
    }

    // 对账状态（不存档：读档后首次同步前 _lastWrittenBaseFullness 为 NaN，跳过对账）
    private float _lastWrittenBaseFullness = float.NaN;
    private float _lastWrittenBaseScale = 0f;
    bool _inSyncBaseFullness;

    /// <summary>
    /// 基类 fullness 相对上次本模组写入值的双向差值对账：
    /// 减少 → 视为外部抽取，走 DrainDualStore；
    /// 增加 → 视为外部注入（如电击/第三方催乳），按剩容入池、不二次扣营养。
    /// 与具体外部模组无关，覆盖所有直接读写 CompMilkable.fullness 的调用方。
    /// </summary>
    private void ReconcileExternalBaseDelta()
    {
        if (float.IsNaN(_lastWrittenBaseFullness) || _lastWrittenBaseScale <= 0f) return;
        float delta = fullness - _lastWrittenBaseFullness;
        if (Mathf.Abs(delta) <= 1E-4f) return;
        float poolEq = Mathf.Abs(delta) * _lastWrittenBaseScale;
        if (poolEq <= DualMilkStoreMath.Epsilon) return;
        _lastWrittenBaseFullness = fullness;
        if (delta < 0f)
        {
            // 外部按基类 fullness 抽：按合计当量走比例扣（胸锁外设已抽到，绕过）
            DrainDualStore(poolEq, wantIsNutrition: false, ignoreBreastLock: true, countAsEmptying: true);
        }
        else
        {
            // 外部按基类 fullness 灌：按各侧剩余撑大容量入池，不二次扣营养
            AddExternalMilkToPools(poolEq);
        }
    }

    /// <summary>外部模组增加 fullness/Charge 时按剩余容积分配入池（带防暴增上限，绝不二次扣营养）。</summary>
    internal void AddExternalMilkToPools(float poolEqWanted)
    {
        if (UseVanillaAnimalTrack || Pawn == null || poolEqWanted <= DualMilkStoreMath.Epsilon) return;
        if (Pawn.IsLactating() != true) return;
        var entries = OpBreastPoolEntries();
        if (entries == null || entries.Count == 0) return;

        // 防暴增上限：避免调试工具一次性写满造成异常超灌
        float singleStepCap = Mathf.Max(0.5f, maxFullness * 0.5f);
        float addWanted = Mathf.Min(poolEqWanted, singleStepCap);

        breastFullness ??= new Dictionary<string, float>();
        float baseMax = SumEntryCapacity(entries, 0f);
        float adaptMult = GetAdaptationCapacityMultiplier(baseMax);

        float totalHeadroom = 0f;
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (string.IsNullOrEmpty(e.Key)) continue;
            float cur = GetFullnessForKey(e.Key);
            float stretch = e.Capacity * GetSideAdaptationMultiplier(e.Key, e.Capacity, adaptMult) * e.StretchCapFactor;
            totalHeadroom += Mathf.Max(0f, stretch - cur);
        }
        if (totalHeadroom <= DualMilkStoreMath.Epsilon) return;

        float toDistribute = Mathf.Min(addWanted, totalHeadroom);
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (string.IsNullOrEmpty(e.Key)) continue;
            float cur = GetFullnessForKey(e.Key);
            float stretch = e.Capacity * GetSideAdaptationMultiplier(e.Key, e.Capacity, adaptMult) * e.StretchCapFactor;
            float headroom = Mathf.Max(0f, stretch - cur);
            if (headroom <= DualMilkStoreMath.Epsilon) continue;
            breastFullness[e.Key] = cur + toDistribute * (headroom / totalHeadroom);
        }
        SyncLeftRightFromBreastFullness(entries);
    }

    /// <summary>从 per-breast 字典汇总到 leftFullness / rightFullness（按 GetBreastPoolEntries 的 IsLeft）。</summary>
    private void SyncLeftRightFromBreastFullness()
        => SyncLeftRightFromBreastFullness(null);

    private void SyncLeftRightFromBreastFullness(IReadOnlyList<BreastPoolEntry> entries)
    {
        if (Pawn == null || breastFullness == null) return;
        entries ??= OpBreastPoolEntries();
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
            float stretch = e.Capacity * GetSideAdaptationMultiplier(e.Key, e.Capacity, adaptMult) * e.StretchCapFactor;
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

    /// <summary>泌乳结束时清空双池（由 HediffComp_BodyFluidLactating 调用）。</summary>
    public void ClearPools()
    {
        leftFullness = 0f;
        rightFullness = 0f;
        breastFullness?.Clear();
        ticksFullPoolBySide?.Clear();
        ticksFullPool = 0;
        lastTickOverflowLeakBySide?.Clear();
        cachedLactationFoodMaxBonus = 0f;
        gatherCarryover = 0f;
        ClearMastitisSides();
        ResetSideWeaning();
        _lastWrittenBaseFullness = float.NaN;
        Pawn?.LactatingHediffComp()?.ResetChargeReconcileState();
        SyncBaseFullness();
        BreastSideSync.ClearAll(Pawn);
        BodyFluid.RJW.RJWBreastVisualSync.ClearOwnedForces(this, dirty: true);
        // BUG-06：断奶/停奶清池时同步移除全部侧胀痛 Hediff，避免永久残留。
        RemoveAllBreastsEngorged(Pawn);
        // 胃扩容撤回后钳食量，避免 CurLevel 短暂超过新 MaxLevel
        if (Pawn?.needs?.food is Need_Food food && food.CurLevel > food.MaxLevel)
            food.CurLevel = food.MaxLevel;
    }

    /// <summary>水池模型：左右独立进水/独立撑大/独立溢漏（乳池唯一主库，单轨扣粮）。</summary>
    /// <param name="deltaTicks">本步对应游戏 tick 数（当前地图 60；LOD 非当前地图 300）。进水/衰减/回缩/炎症均按此缩放。</param>
    /// <param name="entries">可选；池间隔更新已取过则传入，避免再扫。</param>
    /// <param name="adaptMult">与 entries 配套的适应倍率；entries 非空时有效。</param>
    private void UpdateMilkPools(int deltaTicks = 60, IReadOnlyList<BreastPoolEntry> entries = null, float adaptMult = -1f)
    {
        if (deltaTicks <= 0) deltaTicks = 60;
        var lactatingComp = Pawn?.LactatingHediffComp();
        if (lactatingComp == null) { ClearNutritionSettleCache(); return; }
        lactatingComp.EnsureReserveInitialized();
        if (!lactatingComp.IsPermanentLactation && lactatingComp.RemainingDays <= 0f) { ClearNutritionSettleCache(); return; }
        float severity = lactatingComp.Parent?.Severity ?? lactatingComp.CurrentLactationAmount;
        if (severity <= 0f && !lactatingComp.IsPermanentLactation) { ClearNutritionSettleCache(); return; }
        float hungerFactor = Pawn != null ? PawnUtility.BodyResourceGrowthSpeed(Pawn) : 1f;
        float drive = BodyFluid.Data.LactationHormoneMath.Drive(severity);
        // Conditions 仅按侧乘算（GetConditionsForSide），勿再乘全局 GetMilkFlowMultiplierFromConditions，否则乳腺炎惩罚会平方且拖累健康侧
        // OPT-02：透传本步已取的乳池条目，60-tick 链不再重复分配。
        LactationPhysiologyHelper.Tick(this, deltaTicks, entries);
        float basePerDay = drive * Mathf.Max(0f, hungerFactor)
            * Pawn.GetMilkFlowMultiplierFromGenes()
            * MenstruationCompat.GetFlowMultiplier(Pawn)
            * BodyFluidSettings.defaultFlowMultiplierForHumanlike
            * LactationPhysiologyHelper.GetEffectiveEnvironmentFlowMultiplier(Pawn, this);
        entries ??= OpBreastPoolEntries();
        if (adaptMult < 0f)
        {
            float baseMax = SumEntryCapacity(entries, 0f);
            adaptMult = GetAdaptationCapacityMultiplier(baseMax);
        }
        // Active 已保证有乳池才进入，此处不再判空
        breastFullness ??= new Dictionary<string, float>();
        float overflowTotal = 0f;
        float nutritionOverflowTotal = 0f;
        lastTickOverflowLeakLeft = 0f;
        lastTickOverflowLeakRight = 0f;
        lastTickOverflowLeakBySide ??= new Dictionary<string, float>();
        lastTickOverflowLeakBySide.Clear();
        float flowPerTickScale = basePerDay / 60000f * deltaTicks;
        SyncLeftRightFromBreastFullness(entries);
        float beforePoolTotal = leftFullness + rightFullness;
        // 喷乳反射 R：按侧生效；Δt 分钟 = deltaTicks/60；validKeys 复用本步 entries
        if (BodyFluidSettings.enableLetdownReflex)
            lactatingComp.DecayLetdownReflex(deltaTicks / 60f, entries);
        if (BodyFluidSettings.enableToleranceDynamic)
            lactatingComp.UpdateToleranceDynamic(severity, deltaTicks / 60000f);
        // 按对推进。GetBreastPoolEntries 已按 PairIndex 递增，且同一对左右相邻。见 记忆库/逻辑.md。LOD 时合并步进。
        if (entries != null)
        {
            int i = 0;
            while (i < entries.Count)
            {
                int pair = entries[i].PairIndex;
                int start = i;
                i++;
                while (i < entries.Count && entries[i].PairIndex == pair)
                    i++;
                int count = i - start;
                if (count == 2)
                {
                    BreastPoolEntry leftE = default;
                    BreastPoolEntry rightE = default;
                    bool hasLeft = false;
                    bool hasRight = false;
                    for (int k = start; k < i; k++)
                    {
                        if (entries[k].IsLeft)
                        {
                            leftE = entries[k];
                            hasLeft = true;
                        }
                        else
                        {
                            rightE = entries[k];
                            hasRight = true;
                        }
                    }
                    if (!hasLeft || !hasRight || string.IsNullOrEmpty(leftE.Key) || string.IsNullOrEmpty(rightE.Key))
                        continue;
                    float leftCap = leftE.Capacity * GetSideAdaptationMultiplier(leftE.Key, leftE.Capacity, adaptMult);
                    float rightCap = rightE.Capacity * GetSideAdaptationMultiplier(rightE.Key, rightE.Capacity, adaptMult);
                    float stretchLeft = leftCap * leftE.StretchCapFactor;
                    float stretchRight = rightCap * rightE.StretchCapFactor;
                    float curLeft = breastFullness.TryGetValue(leftE.Key, out float vl) ? vl : 0f;
                    float curRight = breastFullness.TryGetValue(rightE.Key, out float vr) ? vr : 0f;
                    float pressureLeft = SidePressureFactor(leftE.AutoStopWithoutOverflow, curLeft, stretchLeft);
                    float pressureRight = SidePressureFactor(rightE.AutoStopWithoutOverflow, curRight, stretchRight);
                    float conditionsLeft = Pawn.GetConditionsForSide(leftE.Key);
                    float conditionsRight = Pawn.GetConditionsForSide(rightE.Key);
                    float flowLeft = leftE.FlowMultiplier * flowPerTickScale * conditionsLeft * pressureLeft * GetSideWeaningFlowRatio(leftE.Key) * (BodyFluidSettings.enableLetdownReflex ? lactatingComp.GetLetdownReflexFlowMultiplier(leftE.Key) : 1f);
                    float flowRight = rightE.FlowMultiplier * flowPerTickScale * conditionsRight * pressureRight * GetSideWeaningFlowRatio(rightE.Key) * (BodyFluidSettings.enableLetdownReflex ? lactatingComp.GetLetdownReflexFlowMultiplier(rightE.Key) : 1f);
                    float overflow = LactationPoolState.TickGrowth(ref curLeft, ref curRight, flowLeft, flowRight, leftCap, rightCap, stretchLeft, stretchRight,
                        out float leakL, out float leakR);
                    lastTickOverflowLeakLeft += leakL;
                    lastTickOverflowLeakRight += leakR;
                    if (leakL > 0f) lastTickOverflowLeakBySide[leftE.Key] = (lastTickOverflowLeakBySide.TryGetValue(leftE.Key, out float pl) ? pl : 0f) + leakL;
                    if (leakR > 0f) lastTickOverflowLeakBySide[rightE.Key] = (lastTickOverflowLeakBySide.TryGetValue(rightE.Key, out float pr) ? pr : 0f) + leakR;
                    breastFullness[leftE.Key] = curLeft;
                    breastFullness[rightE.Key] = curRight;
                    overflowTotal += ApplySingleOverflowTraits(leakL, leftE) + ApplySingleOverflowTraits(leakR, rightE);
                    nutritionOverflowTotal += SingleOverflowForNutrition(leakL, leftE) + SingleOverflowForNutrition(leakR, rightE);
                }
                else
                {
                    for (int k = start; k < i; k++)
                    {
                        BreastPoolEntry e = entries[k];
                        float baseCap = e.Capacity * GetSideAdaptationMultiplier(e.Key, e.Capacity, adaptMult);
                        float stretchCap = baseCap * e.StretchCapFactor;
                        float current = breastFullness.TryGetValue(e.Key, out float v) ? v : 0f;
                        float pressure = SidePressureFactor(e.AutoStopWithoutOverflow, current, stretchCap);
                        float conditionsE = Pawn.GetConditionsForSide(e.Key);
                        float flowPerTick = e.FlowMultiplier * flowPerTickScale * conditionsE * pressure * GetSideWeaningFlowRatio(e.Key) * (BodyFluidSettings.enableLetdownReflex ? lactatingComp.GetLetdownReflexFlowMultiplier(e.Key) : 1f);
                        var (newFullness, overflow) = LactationPoolState.SingleBreastTickGrowth(current, flowPerTick, baseCap, stretchCap);
                        if (overflow > 0f)
                        {
                            if (e.IsLeft) lastTickOverflowLeakLeft += overflow;
                            else lastTickOverflowLeakRight += overflow;
                            if (!string.IsNullOrEmpty(e.Key))
                                lastTickOverflowLeakBySide[e.Key] = (lastTickOverflowLeakBySide.TryGetValue(e.Key, out float ps) ? ps : 0f) + overflow;
                        }
                        breastFullness[e.Key] = newFullness;
                        overflowTotal += ApplySingleOverflowTraits(overflow, e);
                        nutritionOverflowTotal += SingleOverflowForNutrition(overflow, e);
                    }
                }
            }
        }
        // 毛产量在回缩前取：同 tick「先进水再回缩」时，回缩量不能从产奶成本里抹掉。
        SyncLeftRightFromBreastFullness(entries);
        float actualProduced = Mathf.Max(0f, (leftFullness + rightFullness) - beforePoolTotal) + nutritionOverflowTotal;
        // 回缩：每 60 tick 一步；LOD 合并为 retention^n
        float steps = deltaTicks / 60f;
        float retentionPerStep = GetShrinkRetentionPerStep(Pawn);
        float shrinkFactor = steps <= 1.01f ? retentionPerStep : Mathf.Pow(Mathf.Max(0.01f, retentionPerStep), steps);
        float reabsorbedThisStep = ComputeReabsorbPoolThisStep(entries, adaptMult, shrinkFactor);
        if (entries != null)
        {
            for (int i = 0; i < entries.Count; i++)
            {
                BreastPoolEntry e = entries[i];
                if (!breastFullness.TryGetValue(e.Key, out float cur)) continue;
                float baseCap = e.Capacity * GetSideAdaptationMultiplier(e.Key, e.Capacity, adaptMult);
                if (cur > baseCap)
                    breastFullness[e.Key] = baseCap + (cur - baseCap) * shrinkFactor;
            }
        }
        SyncLeftRightFromBreastFullness(entries);
        // 极度饥饿应急：从池抽奶托底到 0.20，累加进同一 reabsorbedThisStep（与撑大回缩同轴）
        reabsorbedThisStep += TryDrainEmergencyHungerReabsorb();
        SettleNutritionFromProduction(actualProduced, reabsorbedThisStep, deltaTicks);
        if (actualProduced > 0f)
            DubsBadHygieneCompat.ConsumeThirstForMilkProduction(Pawn, actualProduced);
        if (BodyFluidSettings.reabsorbNutritionEnabled && reabsorbedThisStep > 0f)
        {
            DubsBadHygieneCompat.RestoreThirstForReabsorb(Pawn,
                reabsorbedThisStep * GetEffectiveReabsorbEfficiency());
        }
        if (overflowTotal > 0f)
            DubsBadHygieneCompat.ApplyFluidHygienePenalty(Pawn, 0.02f);
        // 舒适满 95%×baseCap（含适应）按侧累计；全人 ticksFullPool 取各侧最大值。
        if (entries != null && entries.Count > 0)
        {
            ticksFullPoolBySide ??= new Dictionary<string, int>();
            int maxSideTicks = 0;
            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                if (string.IsNullOrEmpty(e.Key)) continue;
                float baseCap = e.Capacity * GetSideAdaptationMultiplier(e.Key, e.Capacity, adaptMult);
                if (baseCap <= 1e-4f) continue;
                float ratio = GetFullnessForKey(e.Key) / baseCap;
                int prev = ticksFullPoolBySide.TryGetValue(e.Key, out int pt) ? pt : 0;
                int next = ratio >= 0.95f ? prev + deltaTicks : (ratio >= 0.90f ? prev : 0);
                ticksFullPoolBySide[e.Key] = next;
                if (next > maxSideTicks) maxSideTicks = next;
            }
            ticksFullPool = maxSideTicks;
        }
        else
        {
            AggregateSideAdaptedBaseCaps(entries, adaptMult, out float aggLeftCap, out float aggRightCap);
            ticksFullPool = BreastPoolSideMetrics.NextTicksFullPoolPeakSide(leftFullness, rightFullness, aggLeftCap, aggRightCap, ticksFullPool, deltaTicks);
        }
        SyncBaseFullness();
        FinishPoolTick(entries, overflowTotal, adaptMult, lactatingComp, deltaTicks);
    }

    void AggregateSideAdaptedBaseCaps(IReadOnlyList<BreastPoolEntry> entries, float adaptMult, out float leftCap, out float rightCap)
    {
        leftCap = 0f;
        rightCap = 0f;
        if (entries == null || adaptMult <= 0f) return;
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            float c = e.Capacity * GetSideAdaptationMultiplier(e.Key, e.Capacity, adaptMult);
            if (e.IsLeft) leftCap += c;
            else rightCap += c;
        }
    }

    void FinishPoolTick(IReadOnlyList<BreastPoolEntry> entries, float overflowTotal, float adaptMult, HediffComp_BodyFluidLactating lactatingComp, int deltaTicks)
    {
        if (BodyFluidSettings.enableInflammationModel)
        {
            AggregateSideAdaptedBaseCaps(entries, adaptMult, out float capL, out float capR);
            float pressureP = BreastPoolSideMetrics.PeakSideComfortRatio(leftFullness, rightFullness, capL, capR);
            lactatingComp.UpdateInflammation(pressureP, deltaTicks / 2500f, ticksFullPool);
            lactatingComp.TryTriggerMastitisFromInflammation();
        }
        HandleOverflow(overflowTotal);
        TryDepositAlongRingLeaks(Pawn, entries, adaptMult);
        TrySendFullPoolLetter();
        BodyFluid.RJW.RJWBreastVisualSync.Sync(this, entries);
        BreastSideSync.Sync(this, entries);
    }

    void TryDepositAlongRingLeaks(Pawn pawn, IReadOnlyList<BreastPoolEntry> entries, float adaptMult)
    {
        const float FullThreshold = 0.88f;
        if (pawn == null || entries == null || entries.Count == 0) return;
        if (!pawn.Spawned || pawn.Map == null) return;
        if (adaptMult <= 0f) adaptMult = GetAdaptationCapacityMultiplier();

        var worn = pawn.apparel?.WornApparel;
        if (worn == null || worn.Count == 0) return;

        for (int i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            if (entry.Capacity <= 1e-4f || string.IsNullOrEmpty(entry.Key)) continue;

            float stretch = entry.Capacity * GetSideAdaptationMultiplier(entry.Key, entry.Capacity, adaptMult) * entry.StretchCapFactor;
            if (stretch <= 1e-4f) continue;
            float fill = GetFullnessForKey(entry.Key);
            if (fill < stretch * FullThreshold) continue;

            float bonus = 0f;
            for (int w = 0; w < worn.Count; w++)
            {
                var ring = worn[w]?.TryGetComp<Comp_ApparelNippleRing>();
                if (ring == null) continue;
                if (entry.IsLeft && !ring.CoversLeft) continue;
                if (!entry.IsLeft && !ring.CoversRight) continue;
                bonus = Mathf.Max(bonus, ring.FullSideLeakBonus);
            }

            if (bonus <= 0f) continue;
            float drip = PoolModelConstants.OverflowFilthThreshold * bonus;
            if (drip <= 1e-6f) continue;
            DepositOverflowFilth(drip, applyWetShirt: false);
        }
    }

    void ClearNutritionSettleCache()
    {
        lastAppliedNutritionPerDay = 0f;
        lastAppliedEnergyPerDay = 0f;
        lastReabsorbedNutritionPerDay = 0f;
        lastNutritionSettleTick = -1;
    }

    /// <summary>按本步毛产量/回缩量单轨结算饱食度与机械能量。</summary>
    void SettleNutritionFromProduction(float actualProduced, float reabsorbedThisStep, int deltaTicks)
    {
        lastAppliedNutritionPerDay = 0f;
        lastAppliedEnergyPerDay = 0f;
        lastReabsorbedNutritionPerDay = 0f;
        lastNutritionSettleTick = Find.TickManager?.TicksGame ?? -1;
        if (Pawn == null || deltaTicks <= 0) return;

        float basis = FoodEnergyHelper.LactationExtraNutritionBasisFactor();
        float perUnit = MilkNutrition.PerPoolUnit(Pawn);
        float dayScale = 60000f / deltaTicks;
        float efficiency = GetEffectiveReabsorbEfficiency();

        if (actualProduced > 0f && basis > 0f && perUnit > 0f)
        {
            float foodCost = actualProduced * perUnit * basis;
            float energyCost = foodCost * BodyFluidSettings.nutritionToEnergyFactor;
            ApplyNeedDebit(foodCost, energyCost, dayScale);
            // 4.4 绯红血乳：产奶同步消耗少量血原（1 池单位约耗 0.15 血原，不致血原耗尽停机）
            if (ModsConfig.BiotechActive && RaceMilkDefaultsBootstrap.HasHemolactationGene(Pawn))
            {
                Gene_Hemogen hemogen = Pawn.genes?.GetFirstGeneOfType<Gene_Hemogen>();
                if (hemogen != null && hemogen.Value > 0.05f)
                {
                    float hemogenCost = Mathf.Min(hemogen.Value - 0.05f, actualProduced * 0.15f);
                    if (hemogenCost > 1e-5f)
                        GeneUtility.OffsetHemogen(Pawn, -hemogenCost, applyStatFactor: false);
                }
            }
        }

        if (!BodyFluidSettings.reabsorbNutritionEnabled || reabsorbedThisStep <= 0f || basis <= 0f || perUnit <= 0f)
            return;
        float foodRestore = reabsorbedThisStep * perUnit * efficiency * basis;
        ApplyNeedCredit(foodRestore, foodRestore * BodyFluidSettings.nutritionToEnergyFactor, dayScale);
    }

    void ApplyNeedDebit(float foodCost, float energyCost, float dayScale)
    {
        if (Pawn.needs?.food != null)
        {
            if (foodCost > DualMilkStoreMath.Epsilon)
                Pawn.needs.food.CurLevel = Mathf.Max(0f, Pawn.needs.food.CurLevel - foodCost);
            lastAppliedNutritionPerDay = foodCost * dayScale;
        }
        else if (Pawn.needs?.energy != null)
        {
            Pawn.needs.energy.CurLevel = Mathf.Max(0f, Pawn.needs.energy.CurLevel - energyCost);
            lastAppliedEnergyPerDay = energyCost * dayScale;
        }
    }

    void ApplyNeedCredit(float foodRestore, float energyRestore, float dayScale)
    {
        if (Pawn.needs?.food != null)
        {
            Pawn.needs.food.CurLevel = Mathf.Min(Pawn.needs.food.MaxLevel, Pawn.needs.food.CurLevel + foodRestore);
            lastReabsorbedNutritionPerDay = foodRestore * dayScale;
        }
        else if (Pawn.needs?.energy != null)
        {
            Pawn.needs.energy.CurLevel = Mathf.Min(Pawn.needs.energy.MaxLevel, Pawn.needs.energy.CurLevel + energyRestore);
            lastReabsorbedNutritionPerDay = energyRestore * dayScale;
        }
    }

    /// <summary>3.3 满池事件：满池超过约 1 天且开启设置时，每 2 天最多发一封「需要挤奶」提醒信。见 记忆库/逻辑.md。</summary>
    private void TrySendFullPoolLetter()
    {
        if (!BodyFluidSettings.enableFullPoolLetter || Pawn == null || !Pawn.Spawned || !Pawn.IsColonyPawn()
            || ticksFullPool < 60000) return;
        int now = Find.TickManager.TicksGame;
        if (lastFullPoolLetterTick >= 0 && now - lastFullPoolLetterTick < 120000) return;
        lastFullPoolLetterTick = now;
        string title = "BodyFluid.FullPoolLetterTitle".Translate();
        if (string.IsNullOrEmpty(title) || title == "BodyFluid.FullPoolLetterTitle") title = "BodyFluid.MilkPoolFull".Translate();
        string text = "BodyFluid.FullPoolLetterText".Translate(Pawn.LabelShort);
        if (string.IsNullOrEmpty(text)) text = Pawn.LabelShort + " " + "BodyFluid.MilkPoolFull".Translate();
        Find.LetterStack.ReceiveLetter(title, text, LetterDefOf.NegativeEvent, new TargetInfo(Pawn));
    }

    /// <summary>满池溢出：累计溢出量达到阈值时生成地面污物（不扣水位）；污物 Def 由设置指定。</summary>
    private void HandleOverflow(float overflowThisTick)
    {
        if (overflowThisTick <= 0f || Pawn == null || !Pawn.Spawned || Pawn.Map == null) { return; }
        DepositOverflowFilth(overflowThisTick, applyWetShirt: true);
    }

    /// <summary>溢奶落地污物（乳垫/吸收内裤）；<paramref name="applyWetShirt"/> 为 false 时不叠湿衣。</summary>
    internal void DepositOverflowFilth(float overflowThisTick, bool applyWetShirt, IntVec3? filthAt = null)
        => DepositOverflowFilthAt(overflowThisTick, applyWetShirt, filthAt ?? Pawn.Position);

    internal void DepositOverflowFilthAt(float overflowThisTick, bool applyWetShirt, IntVec3 filthCell)
    {
        if (overflowThisTick <= 0f || Pawn == null || !Pawn.Spawned || Pawn.Map == null) { return; }
        overflowThisTick *= EcoSocialHelper.GetApparelOverflowAmountMult(Pawn);
        if (MilkBreastContainmentHelper.BlocksExternalMilkSpill(Pawn))
        {
            StoreBreastContainmentOverflow(overflowThisTick);
            return;
        }
        overflowThisTick = ApparelFluidHelper.AbsorbMilkOverflow(Pawn, overflowThisTick, lastTickOverflowLeakLeft, lastTickOverflowLeakRight);
        if (applyWetShirt && overflowThisTick > 0f)
            RealisticOverflowWetHelper.OnOverflow(this, overflowThisTick);
        if (overflowThisTick <= 0f) return;
        overflowAccumulator += overflowThisTick;
        var filthDef = !string.IsNullOrEmpty(BodyFluidSettings.overflowFilthDefName)
            ? DefDatabase<ThingDef>.GetNamedSilentFail(BodyFluidSettings.overflowFilthDefName)
            : null;
        filthDef ??= DefDatabase<ThingDef>.GetNamedSilentFail("Filth_Vomit");
        if (filthDef != null)
        {
            int filthSpawned = 0;
            while (overflowAccumulator >= PoolModelConstants.OverflowFilthThreshold)
            {
                FilthMaker.TryMakeFilth(filthCell, Pawn.Map, filthDef, 1);
                Cumpilation.Gathering.FilthProducerRegistry.Record(Pawn.Map, filthCell, filthDef, Pawn);
                overflowAccumulator -= PoolModelConstants.OverflowFilthThreshold;
                filthSpawned++;
            }
            if (filthSpawned > 0 && Pawn.RaceProps.Humanlike && Pawn.needs?.mood?.thoughts?.memories != null
                && BodyFluidDefOf.BodyFluid_MilkOverflow != null)
                Pawn.needs.mood.thoughts.memories.TryGainMemory(BodyFluidDefOf.BodyFluid_MilkOverflow);
            if (filthSpawned > 0)
                BodyFluid.Lactation.EcoSocialHelper.NotifyOverflowFilth(Pawn, filthSpawned);
            if (filthSpawned > 0 && Pawn.Spawned && Pawn.Map != null)
            {
                string moteText = "BodyFluid.MilkOverflowMote".Translate();
                if (!string.IsNullOrEmpty(moteText) && moteText != "BodyFluid.MilkOverflowMote")
                    MoteMaker.ThrowText(Pawn.DrawPos, Pawn.Map, moteText, 2.5f);
            }
        }
        overflowAccumulator = Mathf.Min(overflowAccumulator, PoolModelConstants.OverflowFilthThreshold * 2f);
    }

    static void RemoveAllBreastsEngorged(Pawn pawn)
    {
        if (BodyFluidDefOf.BodyFluid_BreastsEngorged == null || pawn?.health?.hediffSet?.hediffs == null) return;
        var list = pawn.health.hediffSet.hediffs;
        for (int i = list.Count - 1; i >= 0; i--)
        {
            if (list[i].def == BodyFluidDefOf.BodyFluid_BreastsEngorged)
                pawn.health.RemoveHediff(list[i]);
        }
    }

    /// <summary>按侧在真实左右乳叶节点上挂载/移除「乳房胀满」hediff；高于 95% 添加，低于 90% 移除。</summary>
    private void UpdateHealthHediffs()
    {
        if (BodyFluidDefOf.BodyFluid_BreastsEngorged == null || Pawn == null || !Pawn.RaceProps.Humanlike) return;
        // BUG-06：断奶/停奶（非泌乳）后胀痛 Hediff 立即全部移除。
        if (!Pawn.IsLactating())
        {
            RemoveAllBreastsEngorged(Pawn);
            return;
        }
        // OPT-02：复用条目缓冲（120 tick 热路径）。
        auxPoolScratch ??= new List<BreastPoolEntry>(4);
        var entries = auxPoolScratch;
        Pawn.GetBreastPoolEntries(entries);
        if (entries.Count == 0 || !BodyFluid.RJW.RJWBreastTypeProfile.AggregateAllowEngorgedHediff(entries))
        {
            RemoveAllBreastsEngorged(Pawn);
            return;
        }
        bool containment = MilkBreastContainmentHelper.BlocksExternalMilkSpill(Pawn);
        bool nanoSupport = !containment && BreastPoolExtensions.HasNanoBreastSupport(Pawn);
        float fullRatioLine = containment ? 0.88f : (nanoSupport ? 1.08f : 0.95f);
        float lowRatioLine = nanoSupport ? 1.02f : 0.9f;
        float baseMax = SumEntryCapacity(entries, 0f);
        float adaptMult = GetAdaptationCapacityMultiplier(baseMax);

        var keepKeys = new HashSet<string>();
        var hediffs = Pawn.health.hediffSet.hediffs;
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (string.IsNullOrEmpty(e.Key)) continue;
            float cap = e.Capacity * GetSideAdaptationMultiplier(e.Key, e.Capacity, adaptMult);
            if (cap < 1e-4f) continue;
            float ratio = GetFullnessForKey(e.Key) / cap;
            keepKeys.Add(e.Key);

            Hediff_BodyFluidBreastsEngorged existing = null;
            for (int h = 0; h < hediffs.Count; h++)
            {
                if (hediffs[h].def != BodyFluidDefOf.BodyFluid_BreastsEngorged) continue;
                if (hediffs[h] is Hediff_BodyFluidBreastsEngorged sideH
                    && (sideH.engorgedSideKey == e.Key || string.IsNullOrEmpty(sideH.engorgedSideKey)))
                {
                    existing = sideH;
                    break;
                }
            }

            BodyPartRecord sidePart = Pawn.GetPartForSideKey(e.Key) ?? Pawn.GetBreastOrChestPart();
            if (ratio + 1e-4f >= fullRatioLine)
            {
                if (existing == null)
                    existing = Pawn.health.AddHediff(BodyFluidDefOf.BodyFluid_BreastsEngorged, sidePart) as Hediff_BodyFluidBreastsEngorged;
                if (existing != null)
                {
                    existing.SetEngorgedSide(e.Key, e.PairIndex, e.IsLeft);
                    if (sidePart != null && existing.Part != sidePart)
                        existing.Part = sidePart;
                }
            }
            else if (ratio >= lowRatioLine - 1e-4f && existing != null)
            {
                existing.SetEngorgedSide(e.Key, e.PairIndex, e.IsLeft);
                if (sidePart != null && existing.Part != sidePart)
                    existing.Part = sidePart;
            }
            else if (existing != null)
            {
                Pawn.health.RemoveHediff(existing);
            }
        }

        for (int i = hediffs.Count - 1; i >= 0; i--)
        {
            if (hediffs[i].def != BodyFluidDefOf.BodyFluid_BreastsEngorged) continue;
            if (hediffs[i] is not Hediff_BodyFluidBreastsEngorged sideH
                || string.IsNullOrEmpty(sideH.engorgedSideKey)
                || !keepKeys.Contains(sideH.engorgedSideKey))
            {
                Pawn.health.RemoveHediff(hediffs[i]);
            }
        }
    }
    /// <summary>用当前乳池条目刷新 maxFullness（baseMax + 适应），供分娩灌池等不等 CompTick 的路径。</summary>
    public void EnsureMaxFullnessFromEntries()
    {
        if (Pawn == null) return;
        var entries = OpBreastPoolEntries();
        float baseMax = entries != null && entries.Count > 0
            ? Mathf.Max(0.01f, SumEntryCapacity(entries, 0f))
            : Mathf.Max(0.01f, Pawn.GetLeftBreastCapacityFactor() + Pawn.GetRightBreastCapacityFactor());
        maxFullness = baseMax + capacityAdaptation;
        RefreshLactationFoodMaxBonus();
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
            // OPT-05：遍历 Keys 直接改值（无结构变更，枚举合法），免 ToList 分配。
            foreach (var k in breastFullness.Keys)
                breastFullness[k] = Mathf.Max(0f, breastFullness[k] * factor);
        }
        leftFullness *= factor;
        rightFullness *= factor;
        SyncBaseFullness();
        BreastSideSync.Sync(this);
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
        var entries = OpBreastPoolEntries();
        if (entries == null || entries.Count == 0)
        {
            leftFullness = target * 0.5f;
            rightFullness = target * 0.5f;
            SyncBaseFullness();
            BreastSideSync.Sync(this);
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
            BreastSideSync.Sync(this);
            return;
        }
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            breastFullness[e.Key] = target * (e.Capacity / sumCap);
        }
        SyncLeftRightFromBreastFullness(entries);
        SyncBaseFullness();
        BreastSideSync.Sync(this, entries);
    }
}
