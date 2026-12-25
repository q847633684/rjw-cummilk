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

public partial class CompMilkCumMilkable : CompMilkable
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
        float ratio = Mathf.Clamp(MilkCumSettings.adaptationCapMaxRatio, 0f, 1f);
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
            sum += entries[i].Capacity * adaptMult * entries[i].StretchCapFactor;
        return sum;
    }

    /// <summary>舒适满阈值（胀满 hediff / ticksFullPool）：0.95 × maxFullness（含适应，不含撑大）。</summary>
    public float ComfortFullThreshold => 0.95f * maxFullness;

    /// <summary>扣粮/悬停「池满停产」：已达撑大硬顶，且关压力（开压力时硬顶后仍有微量溢出产奶，继续扣粮）。全部有效侧都是自动停流且各自到硬顶时，即使开着压力也视为停产。</summary>
    public bool IsPoolFullForNutrition()
    {
        if (AreAutoStopSidesAtHardCap()) return true;
        if (Fullness < GetStretchTotalCapacity() - 1E-4f) return false;
        return !MilkCumSettings.enablePressureFactor;
    }

    /// <summary>自动停流侧到达硬顶后流速为 0；其余侧仍按压力曲线或关压力时的硬顶停流。</summary>
    internal static float SidePressureFactor(bool autoStopWithoutOverflow, float fullness, float stretchCap)
    {
        if (autoStopWithoutOverflow && fullness >= stretchCap - 1e-4f)
            return 0f;
        if (MilkCumSettings.enablePressureFactor)
            return MilkCumSettings.GetPressureFactor(fullness / Mathf.Max(0.001f, stretchCap));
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
            float stretch = e.Capacity * adapt * e.StretchCapFactor;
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
    /// <summary>Charge 净扣粮日速率（不入档）。</summary>
    float lastAppliedChargeNutritionPerDay;
    /// <summary>常驻 AddedNutrition 跨 tick 冲抵钱包（不入档）。</summary>
    float pendingAddedNutritionCredit;
    const float PendingAddedNutritionCreditCap = 0.05f;

    public float LastAppliedNutritionPerDay => lastAppliedNutritionPerDay;
    public float LastAppliedEnergyPerDay => lastAppliedEnergyPerDay;
    public float LastReabsorbedNutritionPerDay => lastReabsorbedNutritionPerDay;
    public int LastNutritionSettleTick => lastNutritionSettleTick;
    public float LastAppliedChargeNutritionPerDay => lastAppliedChargeNutritionPerDay;
    public float PendingAddedNutritionCredit => pendingAddedNutritionCredit;

    /// <summary>是否食物奶（CachedNutrition≤ε → nonFood）。</summary>
    public bool IsNonFoodMilk()
    {
        return (Pawn?.MilkDef()?.ingestible?.CachedNutrition ?? 0f) <= DualMilkStoreMath.Epsilon;
    }

    public float GetChargeNutrition()
    {
        return Mathf.Max(0f, Pawn?.LactatingHediffComp()?.Charge ?? 0f);
    }

    /// <summary>吸奶/哺乳可用：有 Charge，或乳池容量未空。两者都空时不能作为目标。</summary>
    public bool HasSuckleSource()
    {
        if (GetChargeNutrition() > DualMilkStoreMath.Epsilon) return true;
        if (Pawn == null) return false;
        var entries = OpBreastPoolEntries();
        float cap = 0f;
        for (int i = 0; i < entries.Count; i++)
            cap += Mathf.Max(0f, entries[i].Capacity);
        return cap > 1e-4f;
    }

    public float TotalNutrition()
    {
        float per = MilkNutrition.PerPoolUnit(Pawn);
        return DualMilkStoreMath.TotalNutrition(GetChargeNutrition(), Fullness, per, IsNonFoodMilk());
    }

    public float TotalPoolEquivalent()
    {
        float per = MilkNutrition.PerPoolUnit(Pawn);
        return DualMilkStoreMath.TotalPoolEquivalent(GetChargeNutrition(), Fullness, per, IsNonFoodMilk());
    }

    /// <summary>Charge 满且池达撑大硬顶停产口径 → 双库皆满（常驻归零）。</summary>
    public bool IsDualStoreFullForNutrition()
    {
        var lact = Pawn?.LactatingHediffComp();
        if (lact == null) return IsPoolFullForNutrition();
        float full = lact.Props?.fullChargeAmount ?? 1f;
        return lact.Charge >= full - 1e-4f && IsPoolFullForNutrition();
    }

    /// <summary>月经/漏奶 0..1：合计当量 / (maxFullness + Charge 池当量容量)。</summary>
    public float GetCombinedFill01()
    {
        float maxF = Mathf.Max(0.01f, maxFullness);
        float per = MilkNutrition.PerPoolUnit(Pawn);
        bool nonFood = IsNonFoodMilk();
        float chargeCap = Pawn?.LactatingHediffComp()?.Props?.fullChargeAmount ?? 1f;
        float chargePoolEq = nonFood || per <= DualMilkStoreMath.Epsilon ? chargeCap : chargeCap / per;
        float denom = maxF + Mathf.Max(0f, chargePoolEq);
        return Mathf.Clamp01(TotalPoolEquivalent() / Mathf.Max(0.01f, denom));
    }

    public void AccumulateAddedNutritionCredit(int delta)
    {
        if (delta <= 0) return;
        if (Pawn?.needs?.food == null)
        {
            pendingAddedNutritionCredit = 0f;
            return;
        }
        var lact = Pawn?.LactatingHediffComp();
        if (lact == null)
        {
            pendingAddedNutritionCredit = 0f;
            return;
        }
        float perDay = LactatingAddedNutrition.GetEffectivePerDay(lact);
        // 常驻营养已预扣时保留额度，等产奶结算冲抵；停产当帧不能清掉，否则会重复扣粮。
        if (perDay <= DualMilkStoreMath.Epsilon)
            return;
        pendingAddedNutritionCredit = Mathf.Min(
            PendingAddedNutritionCreditCap,
            pendingAddedNutritionCredit + perDay * delta / 60000f);
    }

    public void ClearChargeNutritionRateCache()
    {
        lastAppliedChargeNutritionPerDay = 0f;
    }

    /// <summary>Charge 应扣粮：先冲 pending，净额扣 CurLevel；缓存净日速率。</summary>
    public void PayChargeFoodCost(float foodCost, int delta)
    {
        lastAppliedChargeNutritionPerDay = 0f;
        if (foodCost <= DualMilkStoreMath.Epsilon || Pawn?.needs?.food == null) return;
        float net = ConsumePendingCredit(foodCost);
        if (net > DualMilkStoreMath.Epsilon)
            Pawn.needs.food.CurLevel = Mathf.Max(0f, Pawn.needs.food.CurLevel - net);
        if (delta > 0)
            lastAppliedChargeNutritionPerDay = net * (60000f / delta);
    }

    float ConsumePendingCredit(float cost)
    {
        if (cost <= DualMilkStoreMath.Epsilon) return 0f;
        float credit = Mathf.Min(pendingAddedNutritionCredit, cost);
        pendingAddedNutritionCredit -= credit;
        return cost - credit;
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
            float baseCap = e.Capacity * adaptMult;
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
        if (!MilkCumSettings.reabsorbNutritionEnabled || Pawn?.needs?.food == null) return 0f;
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

        // 生理自吸收：绕过胸部锁；先抽真实乳池，不足再从上游深层储备 Charge 补齐（零饿死漏洞）
        float drainedPool = DrainForConsume(toDrain, ignoreBreastLock: true, countAsEmptying: false);
        float remainingPool = toDrain - drainedPool;
        if (remainingPool > DualMilkStoreMath.Epsilon)
        {
            var lact = Pawn?.LactatingHediffComp();
            if (lact != null && lact.Charge > DualMilkStoreMath.Epsilon)
            {
                bool nonFood = IsNonFoodMilk();
                float nutWant = nonFood ? remainingPool : remainingPool * perUnit;
                float chargeUsed = lact.DrainChargeNutrition(nutWant);
                drainedPool += nonFood ? chargeUsed : chargeUsed / perUnit;
            }
        }
        return drainedPool;
    }

    /// <summary>回缩吸收：优先读池步进实测日速率（已乘 basis）；无缓存时按当前水位估算。</summary>
    public float GetReabsorbedNutritionPerDay()
    {
        if (!MilkCumSettings.reabsorbNutritionEnabled || Pawn == null || breastFullness == null) return 0f;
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
        float setting = MilkCumSettings.reabsorbNutritionEfficiency;
        float ov = MilkCum.RJW.RJWBreastTypeProfile.AggregateReabsorbEfficiencyOverride(entries, setting);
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
    private void SyncBaseFullness()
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
        // 先对账：外部模组若降低了基类值，按 scale 换成池当量后走 DrainDualStore
        ReconcileExternalBaseDrain();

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
            // 就绪编码用合计当量（可 >1）；scale 避免 Charge 独撑就绪时为 0
            fullness = Mathf.Max(1f, eq);
            scale = eq < 1f ? Mathf.Max(eq, 1e-4f) : 1f;
        }
        else
        {
            fullness = Mathf.Clamp(primary > 1E-6f ? eq / primary : 0f, 0f, 0.999f);
            scale = primary > 1E-6f ? primary : 0f;
        }
        _lastWrittenBaseFullness = fullness;
        _lastWrittenBaseScale = scale;
    }

    // 对账状态（不存档：读档后首次同步前 _lastWrittenBaseFullness 为 NaN，跳过对账）
    private float _lastWrittenBaseFullness = float.NaN;
    private float _lastWrittenBaseScale = 0f;
    bool _inSyncBaseFullness;

    /// <summary>
    /// 基类 fullness 相对上次本模组写入值被降低 → 视为外部抽取，按 scale 换算成池量从双池扣除。
    /// 与具体外部模组无关，覆盖所有直接写 CompMilkable.fullness 的调用方。只处理减少，不处理外部增加。
    /// </summary>
    private void ReconcileExternalBaseDrain()
    {
        if (float.IsNaN(_lastWrittenBaseFullness) || _lastWrittenBaseScale <= 0f) return;
        float drop = _lastWrittenBaseFullness - fullness;
        if (drop <= 1E-4f) return;
        float poolEqWanted = drop * _lastWrittenBaseScale;
        if (poolEqWanted <= DualMilkStoreMath.Epsilon) return;
        // 外部按基类 fullness 抽：按合计当量走双库比例扣（胸锁外设已抽到，绕过）
        DrainDualStore(poolEqWanted, wantIsNutrition: false, ignoreBreastLock: true, countAsEmptying: true);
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
            float stretch = e.Capacity * adaptMult * e.StretchCapFactor;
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

    /// <summary>泌乳结束时清空双池（由 HediffComp_MilkCumLactating 调用）。</summary>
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
        pendingAddedNutritionCredit = 0f;
        ClearMastitisSides();
        ResetSideWeaning();
        SyncBaseFullness();
        BreastSideSync.ClearAll(Pawn);
        MilkCum.RJW.RJWBreastVisualSync.ClearOwnedForces(this, dirty: true);
        // BUG-06：断奶/停奶清池时同步移除全部侧胀痛 Hediff，避免永久残留。
        RemoveAllBreastsEngorged(Pawn);
        // 胃扩容撤回后钳食量，避免 CurLevel 短暂超过新 MaxLevel
        if (Pawn?.needs?.food is Need_Food food && food.CurLevel > food.MaxLevel)
            food.CurLevel = food.MaxLevel;
    }

    /// <summary>
    /// 路线 A：将上游深层储备 Charge（已付费）按需缓释至未满（&lt;80% 基础容量）的下游左右乳池。
    /// 跳过已覆写自定义非默认奶种的侧以防混奶；返回本次转入池单位总量（调用方必须从 actualProduced 中减去，严禁双倍扣粮）。
    /// </summary>
    float TransferChargeToBreastPools(IReadOnlyList<BreastPoolEntry> entries, float adaptMult, int deltaTicks, HediffComp_MilkCumLactating lactatingComp)
    {
        if (entries == null || entries.Count == 0 || lactatingComp == null || lactatingComp.Charge <= DualMilkStoreMath.Epsilon)
            return 0f;
        float perUnit = MilkNutrition.PerPoolUnit(Pawn);
        bool nonFood = IsNonFoodMilk();
        ThingDef defaultMilk = Pawn?.MilkDef();
        float hours = deltaTicks / 2500f;
        float transferredTotal = 0f;
        for (int i = 0; i < entries.Count; i++)
        {
            if (lactatingComp.Charge <= DualMilkStoreMath.Epsilon) break;
            BreastPoolEntry e = entries[i];
            if (string.IsNullOrEmpty(e.Key) || e.Capacity <= 1e-4f) continue;
            // 保护单侧特殊奶种纯净：覆写为非默认奶种的侧不自动混入深层储备
            ThingDef sideDef = ResolveMilkDefForSide(e.Key);
            if (sideDef != null && defaultMilk != null && sideDef != defaultMilk)
                continue;
            float sideAdapt = GetSideAdaptationMultiplier(e.Key, e.Capacity, adaptMult);
            float baseCap = e.Capacity * sideAdapt;
            float fillThreshold = baseCap * 0.80f;
            float cur = breastFullness.TryGetValue(e.Key, out float fv) ? fv : 0f;
            float room = fillThreshold - cur;
            if (room <= DualMilkStoreMath.Epsilon) continue;
            float letdown = MilkCumSettings.enableLetdownReflex ? lactatingComp.GetLetdownReflexFlowMultiplier(e.Key) : 1f;
            float surgeMult = letdown > 1.1f ? Mathf.Min(3f, 1f + (letdown - 1f) * 2f) : 1f;
            float maxRelease = 0.06f * hours * surgeMult;
            DualMilkStoreMath.ComputeChargeRelease(
                lactatingComp.Charge, room, perUnit, nonFood, maxRelease,
                out float chargeUsed, out float poolAdded);
            if (poolAdded <= DualMilkStoreMath.Epsilon) continue;
            lactatingComp.DrainChargeNutrition(chargeUsed);
            breastFullness[e.Key] = cur + poolAdded;
            transferredTotal += poolAdded;
        }
        return transferredTotal;
    }

    /// <summary>水池模型（路线 A）：上游深层储备 Charge 按需缓释 → 左右独立进水/独立撑大/独立溢漏（零跨侧倒水、零双倍扣粮）。</summary>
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
        float drive = MilkCum.Milk.Data.LactationHormoneMath.Drive(severity);
        // Conditions 仅按侧乘算（GetConditionsForSide），勿再乘全局 GetMilkFlowMultiplierFromConditions，否则乳腺炎惩罚会平方且拖累健康侧
        // OPT-02：透传本步已取的乳池条目，60-tick 链不再重复分配。
        LactationPhysiologyHelper.Tick(this, deltaTicks, entries);
        float basePerDay = drive * Mathf.Max(0f, hungerFactor)
            * Pawn.GetMilkFlowMultiplierFromGenes()
            * MenstruationCompat.GetFlowMultiplier(Pawn)
            * GonadzCompat.GetEstrogenFlowMultiplier(Pawn)
            * MilkCumSettings.defaultFlowMultiplierForHumanlike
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
        // 路线 A：先从上游已付费 Charge 缓释补水至下游未满乳池，记录转入量以防 SettleNutritionFromProduction 双倍扣粮
        float transferredFromCharge = TransferChargeToBreastPools(entries, adaptMult, deltaTicks, lactatingComp);
        // 喷乳反射 R：按侧生效；Δt 分钟 = deltaTicks/60；validKeys 复用本步 entries
        if (MilkCumSettings.enableLetdownReflex)
            lactatingComp.DecayLetdownReflex(deltaTicks / 60f, entries);
        if (MilkCumSettings.enableToleranceDynamic)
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
                    float flowLeft = leftE.FlowMultiplier * flowPerTickScale * conditionsLeft * pressureLeft * GetSideWeaningFlowRatio(leftE.Key) * (MilkCumSettings.enableLetdownReflex ? lactatingComp.GetLetdownReflexFlowMultiplier(leftE.Key) : 1f);
                    float flowRight = rightE.FlowMultiplier * flowPerTickScale * conditionsRight * pressureRight * GetSideWeaningFlowRatio(rightE.Key) * (MilkCumSettings.enableLetdownReflex ? lactatingComp.GetLetdownReflexFlowMultiplier(rightE.Key) : 1f);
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
                        float baseCap = e.Capacity * adaptMult;
                        float stretchCap = baseCap * e.StretchCapFactor;
                        float current = breastFullness.TryGetValue(e.Key, out float v) ? v : 0f;
                        float pressure = SidePressureFactor(e.AutoStopWithoutOverflow, current, stretchCap);
                        float conditionsE = Pawn.GetConditionsForSide(e.Key);
                        float flowPerTick = e.FlowMultiplier * flowPerTickScale * conditionsE * pressure * GetSideWeaningFlowRatio(e.Key) * (MilkCumSettings.enableLetdownReflex ? lactatingComp.GetLetdownReflexFlowMultiplier(e.Key) : 1f);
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
        // 毛产量在回缩前取：同 tick「先进水再回缩」时，回缩量不能从产奶成本里抹掉；减去已付费 Charge 缓释量（零双倍扣粮）。
        SyncLeftRightFromBreastFullness(entries);
        float actualProduced = Mathf.Max(0f, (leftFullness + rightFullness) - beforePoolTotal - transferredFromCharge) + nutritionOverflowTotal;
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
                float baseCap = e.Capacity * adaptMult;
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
        if (MilkCumSettings.reabsorbNutritionEnabled && reabsorbedThisStep > 0f)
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
                float baseCap = e.Capacity * adaptMult;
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
            BreastPoolSideMetrics.AggregateBaseCaps(entries, adaptMult, out float aggLeftCap, out float aggRightCap);
            ticksFullPool = BreastPoolSideMetrics.NextTicksFullPoolPeakSide(leftFullness, rightFullness, aggLeftCap, aggRightCap, ticksFullPool, deltaTicks);
        }
        SyncBaseFullness();
        FinishPoolTick(entries, overflowTotal, adaptMult, lactatingComp, deltaTicks);
    }

    void FinishPoolTick(IReadOnlyList<BreastPoolEntry> entries, float overflowTotal, float adaptMult, HediffComp_MilkCumLactating lactatingComp, int deltaTicks)
    {
        if (MilkCumSettings.enableInflammationModel)
        {
            BreastPoolSideMetrics.AggregateBaseCaps(entries, adaptMult, out float capL, out float capR);
            float pressureP = BreastPoolSideMetrics.PeakSideComfortRatio(leftFullness, rightFullness, capL, capR);
            lactatingComp.UpdateInflammation(pressureP, deltaTicks / 2500f, ticksFullPool);
            lactatingComp.TryTriggerMastitisFromInflammation();
        }
        HandleOverflow(overflowTotal);
        TryDepositAlongRingLeaks(Pawn, entries, adaptMult);
        TrySendFullPoolLetter();
        MilkCum.RJW.RJWBreastVisualSync.Sync(this, entries);
        BreastSideSync.Sync(this, entries);
    }

    void TryDepositAlongRingLeaks(Pawn pawn, IReadOnlyList<BreastPoolEntry> entries, float adaptMult)
    {
        const float FullThreshold = 0.88f;
        if (pawn == null || entries == null || entries.Count == 0) return;
        if (!pawn.IsAdult() || !pawn.Spawned || pawn.Map == null) return;
        if (adaptMult <= 0f) adaptMult = GetAdaptationCapacityMultiplier();

        var worn = pawn.apparel?.WornApparel;
        if (worn == null || worn.Count == 0) return;

        for (int i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            if (entry.Capacity <= 1e-4f || string.IsNullOrEmpty(entry.Key)) continue;

            float stretch = entry.Capacity * adaptMult * entry.StretchCapFactor;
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

    /// <summary>按本步毛产量/回缩量结算饱食度与机械能量；food 路径经 pendingCredit 冲抵后只扣净额。</summary>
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
            // Mech 胸：仅高产（Severity≥0.75 或日产量偏高）加维护代价
            if (HasMechBreastTrait() && IsMechHighYield())
                foodCost *= 1.15f;
            float energyCost = foodCost * MilkCumSettings.nutritionToEnergyFactor;
            ApplyNeedDebit(foodCost, energyCost, dayScale, usePendingCredit: true);
        }

        if (!MilkCumSettings.reabsorbNutritionEnabled || reabsorbedThisStep <= 0f || basis <= 0f || perUnit <= 0f)
            return;
        float foodRestore = reabsorbedThisStep * perUnit * efficiency * basis;
        ApplyNeedCredit(foodRestore, foodRestore * MilkCumSettings.nutritionToEnergyFactor, dayScale);
    }

    void ApplyNeedDebit(float foodCost, float energyCost, float dayScale, bool usePendingCredit)
    {
        if (Pawn.needs?.food != null)
        {
            float net = usePendingCredit ? ConsumePendingCredit(foodCost) : foodCost;
            if (net > DualMilkStoreMath.Epsilon)
                Pawn.needs.food.CurLevel = Mathf.Max(0f, Pawn.needs.food.CurLevel - net);
            lastAppliedNutritionPerDay = net * dayScale;
        }
        else if (Pawn.needs?.energy != null)
        {
            Pawn.needs.energy.CurLevel = Mathf.Max(0f, Pawn.needs.energy.CurLevel - energyCost);
            lastAppliedEnergyPerDay = energyCost * dayScale;
        }
    }

    bool HasMechBreastTrait()
    {
        var entries = OpBreastPoolEntries();
        if (entries == null || entries.Count == 0) return false;
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i].ImmuneToMastitis && entries[i].AutoStopWithoutOverflow
                && entries[i].MinQualityFloor >= 0.69f && entries[i].MaxQualityCap <= 0.91f)
                return true;
        }
        return false;
    }

    /// <summary>机械胸高产维护：Severity≥0.75 或满度持续高压。</summary>
    bool IsMechHighYield()
    {
        float sev = Pawn?.health?.hediffSet?.GetFirstHediffOfDef(HediffDefOf.Lactating)?.Severity ?? 0f;
        if (sev >= 0.75f) return true;
        return maxFullness > 1e-4f && Fullness >= maxFullness * 0.85f;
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
        if (!MilkCumSettings.enableFullPoolLetter || Pawn == null || !Pawn.Spawned || !Pawn.IsColonyPawn()
            || ticksFullPool < 60000) return;
        int now = Find.TickManager.TicksGame;
        if (lastFullPoolLetterTick >= 0 && now - lastFullPoolLetterTick < 120000) return;
        lastFullPoolLetterTick = now;
        string title = "MilkCum.FullPoolLetterTitle".Translate();
        if (string.IsNullOrEmpty(title) || title == "MilkCum.FullPoolLetterTitle") title = "MilkCum.MilkPoolFull".Translate();
        string text = "MilkCum.FullPoolLetterText".Translate(Pawn.LabelShort);
        if (string.IsNullOrEmpty(text)) text = Pawn.LabelShort + " " + "MilkCum.MilkPoolFull".Translate();
        Find.LetterStack.ReceiveLetter(title, text, LetterDefOf.NegativeEvent, new TargetInfo(Pawn));
    }

    /// <summary>满池溢出：累计溢出量达到阈值时生成地面污物（不扣水位）；污物 Def 由设置指定。</summary>
    private void HandleOverflow(float overflowThisTick)
    {
        if (overflowThisTick <= 0f || Pawn == null || !Pawn.Spawned || Pawn.Map == null) { return; }
        DepositOverflowFilth(overflowThisTick, applyWetShirt: true);
    }

    /// <summary>溢奶落地污物（乳垫/吸收内裤/液压捕获）；<paramref name="applyWetShirt"/> 为 false 时不叠湿衣。</summary>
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
        // Hydraulic + 便携泵/床边站：截留一部分溢奶为低质奶（&lt;污物回收约八成，默认 0.5）
        float captureFrac = HydraulicOverflowCaptureFraction();
        if (captureFrac > 0f)
        {
            float captured = overflowThisTick * captureFrac;
            overflowThisTick -= captured;
            // BUG-05：每 tick 捕获量远小于一瓶，直接 emit 会因不足整瓶被丢弃；累积到整瓶再产出。
            overflowCapturedBuffer = Mathf.Min(overflowCapturedBuffer + captured, 25f);
            TryEmitLowQualityOverflowMilk();
        }
        if (overflowThisTick <= 0f) return;
        overflowAccumulator += overflowThisTick;
        var filthDef = !string.IsNullOrEmpty(MilkCumSettings.overflowFilthDefName)
            ? DefDatabase<ThingDef>.GetNamedSilentFail(MilkCumSettings.overflowFilthDefName)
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
                && MilkCumDefOf.MilkCum_MilkOverflow != null)
                Pawn.needs.mood.thoughts.memories.TryGainMemory(MilkCumDefOf.MilkCum_MilkOverflow);
            if (filthSpawned > 0)
                MilkCum.Milk.Helpers.EcoSocialHelper.NotifyOverflowFilth(Pawn, filthSpawned);
            if (filthSpawned > 0 && Pawn.Spawned && Pawn.Map != null)
            {
                string moteText = "MilkCum.MilkOverflowMote".Translate();
                if (!string.IsNullOrEmpty(moteText) && moteText != "MilkCum.MilkOverflowMote")
                    MoteMaker.ThrowText(Pawn.DrawPos, Pawn.Map, moteText, 2.5f);
            }
        }
        overflowAccumulator = Mathf.Min(overflowAccumulator, PoolModelConstants.OverflowFilthThreshold * 2f);
    }

    /// <summary>穿便携泵或接床边站时，Hydraulic 溢漏截留比例（须低于污物回收约 0.8）。</summary>
    float HydraulicOverflowCaptureFraction()
    {
        // OPT-02：复用条目缓冲，避免每 60 tick 新建 List。
        auxPoolScratch ??= new List<BreastPoolEntry>(4);
        Pawn?.GetBreastPoolEntries(auxPoolScratch);
        if (auxPoolScratch.Count == 0) return 0f;
        bool hydraulic = false;
        for (int i = 0; i < auxPoolScratch.Count; i++)
        {
            if (auxPoolScratch[i].OverflowSensitivity >= 1.55f)
            {
                hydraulic = true;
                break;
            }
        }
        if (!hydraulic) return 0f;
        bool pump = Comp_PortableBreastPump.GetWornBreastPump(Pawn) != null;
        bool bedside = PortablePumpBedDrainHelper.HasActiveBedsideStation(Pawn);
        if (!pump && !bedside) return 0f;
        return 0.5f;
    }

    /// <summary>BUG-05：从捕获缓冲累积量产出低质溢奶瓶；不足整瓶的余量留在缓冲，避免每 tick 静默蒸发。</summary>
    void TryEmitLowQualityOverflowMilk()
    {
        if (MilkBreastContainmentHelper.IsWornBreastPumpOff(Pawn)) return;
        if (Pawn?.Map == null || overflowCapturedBuffer < 1f) return;
        ThingDef milkDef = Pawn.MilkDef();
        if (milkDef == null) return;
        int count = Mathf.FloorToInt(overflowCapturedBuffer);
        if (count <= 0) return;
        overflowCapturedBuffer -= count;
        Thing thing = ThingMaker.MakeThing(milkDef);
        thing.stackCount = count;
        if (thing.TryGetComp<CompShowProducer>() is CompShowProducer show)
        {
            if (Pawn.RaceProps.Humanlike)
            {
                show.producer = Pawn;
                show.producerKind = Pawn.kindDef;
            }
            show.milkQuality = 0.35f;
        }
        if (!PortablePumpBedDrainHelper.TryRouteFromBed(Pawn, thing))
            GenPlace.TryPlaceThing(thing, Pawn.Position, Pawn.Map, ThingPlaceMode.Near);
    }

    static void RemoveAllBreastsEngorged(Pawn pawn)
    {
        if (MilkCumDefOf.MilkCum_BreastsEngorged == null || pawn?.health?.hediffSet?.hediffs == null) return;
        var list = pawn.health.hediffSet.hediffs;
        for (int i = list.Count - 1; i >= 0; i--)
        {
            if (list[i].def == MilkCumDefOf.MilkCum_BreastsEngorged)
                pawn.health.RemoveHediff(list[i]);
        }
    }

    /// <summary>按侧在真实左右乳叶节点上挂载/移除「乳房胀满」hediff；高于 95% 添加，低于 90% 移除。</summary>
    private void UpdateHealthHediffs()
    {
        if (MilkCumDefOf.MilkCum_BreastsEngorged == null || Pawn == null || !Pawn.RaceProps.Humanlike) return;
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
        if (entries.Count == 0 || !MilkCum.RJW.RJWBreastTypeProfile.AggregateAllowEngorgedHediff(entries))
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
            float cap = e.Capacity * adaptMult;
            if (cap < 1e-4f) continue;
            float ratio = GetFullnessForKey(e.Key) / cap;
            keepKeys.Add(e.Key);

            Hediff_MilkCumBreastsEngorged existing = null;
            for (int h = 0; h < hediffs.Count; h++)
            {
                if (hediffs[h].def != MilkCumDefOf.MilkCum_BreastsEngorged) continue;
                if (hediffs[h] is Hediff_MilkCumBreastsEngorged sideH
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
                    existing = Pawn.health.AddHediff(MilkCumDefOf.MilkCum_BreastsEngorged, sidePart) as Hediff_MilkCumBreastsEngorged;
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
            if (hediffs[i].def != MilkCumDefOf.MilkCum_BreastsEngorged) continue;
            if (hediffs[i] is not Hediff_MilkCumBreastsEngorged sideH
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
