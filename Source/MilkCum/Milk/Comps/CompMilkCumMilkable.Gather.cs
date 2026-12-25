using System;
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
    static readonly List<BreastPoolEntry> GatherYieldPoolScratch = new(8);

    /// <summary>合计池当量是否达到工单可挤阈值（与 <see cref="ActiveAndFull"/> 同口径）。</summary>
    public bool IsMilkReadyToGather()
    {
        float maxF = Mathf.Max(0f, maxFullness);
        if (maxF < 1E-4f) return false;
        float cur = TotalPoolEquivalent();
        float minG = PoolModelConstants.MinGatherablePool;
        if (cur < minG) return false;

        // 大乳：整瓶门槛（合计当量≥1）
        if (maxF >= 1f)
            return cur + 1E-4f >= 1f;

        float primary = Mathf.Max(minG, maxF * PoolModelConstants.MilkReadyNearlyFullRatio);
        return cur + 1E-4f >= primary;
    }

    /// <summary>
    /// 双库统一取奶。wantIsNutrition=true 时 want 为营养（吸奶）；false 时为池当量（挤奶/泵）。
    /// 返回与 want 同单位的实得量。
    /// </summary>
    public float DrainDualStore(
        float want,
        List<string> drainedKeys = null,
        bool ignoreBreastLock = false,
        Dictionary<string, float> drainedAmounts = null,
        bool countAsEmptying = true,
        bool wantIsNutrition = false,
        bool recordSessionDrain = false,
        DrainSideOptions sideOptions = default)
    {
        if (want <= DualMilkStoreMath.Epsilon || Pawn == null) return 0f;
        if (!ignoreBreastLock && MilkCum.RJW.RjwBondageHelper.IsBreastChastityLocked(Pawn))
            return 0f;
        if (!ignoreBreastLock)
            BreastPoolExtensions.DiscoverBreasts(Pawn);

        var lact = Pawn.LactatingHediffComp();
        float charge = lact?.Charge ?? 0f;
        float pool = Fullness;
        float perUnit = MilkNutrition.PerPoolUnit(Pawn);
        bool nonFood = IsNonFoodMilk();
        float availablePoolEq = DualMilkStoreMath.TotalPoolEquivalent(charge, pool, perUnit, nonFood);
        float fullnessBefore = availablePoolEq;

        float wantPoolEq = (wantIsNutrition && !nonFood && perUnit > DualMilkStoreMath.Epsilon)
            ? want / perUnit
            : want;
        // 路线 A 停药粘滞封顶：限制单次最多可抽走当前库存比例，避免大 want 失效或婴儿小口喂被误扣
        if (InPostDrugWithdrawalWindow)
            wantPoolEq = DualMilkStoreMath.CapDrainByWithdrawalStock(wantPoolEq, availablePoolEq, LactationPhysiologyMath.WithdrawalDrainEfficiency);
        if (wantPoolEq <= DualMilkStoreMath.Epsilon) return 0f;

        bool recordSession = countAsEmptying || recordSessionDrain;

        // 路线 A 第一步：外部永远先从真实左右乳池抽（保持奶种归属与 SingleSideOnly 纯净）
        var localKeys = drainedKeys ?? new List<string>(2);
        float poolDrained = DrainForConsume(
            wantPoolEq, localKeys, ignoreBreastLock: true, drainedAmounts,
            countAsEmptying: false, recordSessionDrain: recordSession, sideOptions: sideOptions);

        // 路线 A 第二步：乳池不足时，仅向本次抽取的目标侧按需激增释放上游深层储备 Charge（零串侧）
        float chargePoolEq = 0f;
        float stillNeededPool = wantPoolEq - poolDrained;
        if (stillNeededPool > DualMilkStoreMath.Epsilon && lact != null && lact.Charge > DualMilkStoreMath.Epsilon)
        {
            float nutNeed = (nonFood || perUnit <= DualMilkStoreMath.Epsilon) ? stillNeededPool : stillNeededPool * perUnit;
            float chargeUsed = lact.DrainChargeNutrition(nutNeed);
            chargePoolEq = (nonFood || perUnit <= DualMilkStoreMath.Epsilon) ? chargeUsed : chargeUsed / perUnit;
            if (chargePoolEq > DualMilkStoreMath.Epsilon)
            {
                if (sideOptions.SingleSideOnly
                    && TryPickMilkingPrimarySide(sideOptions, out string onlyKey, out _, out _)
                    && !string.IsNullOrEmpty(onlyKey))
                {
                    RecordDrain(onlyKey, chargePoolEq, drainedKeys, drainedAmounts);
                    if (recordSession) RecordSessionDrain(onlyKey, chargePoolEq);
                }
                else
                {
                    AttributeChargeDrainToTargetKeys(chargePoolEq, localKeys, drainedKeys, drainedAmounts, recordSession);
                }
            }
        }

        float effectivePool = chargePoolEq + poolDrained;
        if (countAsEmptying && effectivePool > DualMilkStoreMath.Epsilon)
            lact?.NotifyCountedDrain(effectivePool, fullnessBefore, maxFullness);

        if (wantIsNutrition)
        {
            if (nonFood || perUnit <= DualMilkStoreMath.Epsilon)
                return Mathf.Min(want, effectivePool);
            return Mathf.Min(want, effectivePool * perUnit);
        }
        return Mathf.Min(want, effectivePool);
    }

    void AttributeChargeDrainToTargetKeys(
        float chargePoolEq,
        List<string> targetKeys,
        List<string> drainedKeys,
        Dictionary<string, float> drainedAmounts,
        bool recordSession)
    {
        if (targetKeys != null && targetKeys.Count > 0)
        {
            float share = chargePoolEq / targetKeys.Count;
            for (int i = 0; i < targetKeys.Count; i++)
            {
                string key = targetKeys[i];
                if (string.IsNullOrEmpty(key)) continue;
                RecordDrain(key, share, drainedKeys, drainedAmounts);
                if (recordSession) RecordSessionDrain(key, share);
            }
            return;
        }
        AttributeChargeDrainToSides(chargePoolEq, drainedKeys, drainedAmounts, recordSession);
    }

    void AttributeChargeDrainToSides(
        float chargePoolEq,
        List<string> drainedKeys,
        Dictionary<string, float> drainedAmounts,
        bool recordSession,
        Dictionary<string, float> fullnessWeightSnapshot = null)
    {
        var entries = OpBreastPoolEntries();
        if (entries == null || entries.Count == 0) return;
        float weightSum = 0f;
        for (int i = 0; i < entries.Count; i++)
            weightSum += ChargeSideWeight(entries[i].Key, fullnessWeightSnapshot);
        if (weightSum <= DualMilkStoreMath.Epsilon) return;
        for (int i = 0; i < entries.Count; i++)
        {
            string key = entries[i].Key;
            if (string.IsNullOrEmpty(key)) continue;
            float w = ChargeSideWeight(key, fullnessWeightSnapshot) / weightSum;
            float part = chargePoolEq * w;
            if (part <= DualMilkStoreMath.Epsilon) continue;
            if (drainedKeys != null && !drainedKeys.Contains(key))
                drainedKeys.Add(key);
            if (drainedAmounts != null)
            {
                if (drainedAmounts.TryGetValue(key, out float prev))
                    drainedAmounts[key] = prev + part;
                else
                    drainedAmounts[key] = part;
            }
            if (recordSession)
                RecordSessionDrain(key, part);
        }
    }

    float ChargeSideWeight(string key, Dictionary<string, float> fullnessWeightSnapshot)
    {
        if (!string.IsNullOrEmpty(key)
            && fullnessWeightSnapshot != null
            && fullnessWeightSnapshot.TryGetValue(key, out float snap))
            return Mathf.Max(0.01f, snap);
        return Mathf.Max(0.01f, GetFullnessForKey(key));
    }

    /// <summary>刷新排奶时刻。fromWorkGather：工单挤奶同时记 lastWorkGatherTick；drainedKeys 非空时同步更新按侧记录。</summary>
    internal void MarkGatheredNow(bool fromWorkGather = false, IReadOnlyList<string> drainedKeys = null)
    {
        int now = Find.TickManager.TicksGame;
        lastGatheredTick = now;
        if (fromWorkGather)
            lastWorkGatherTick = now;
        if (drainedKeys != null && drainedKeys.Count > 0)
        {
            lastGatheredTickBySide ??= new Dictionary<string, int>();
            if (fromWorkGather) lastWorkGatherTickBySide ??= new Dictionary<string, int>();
            for (int i = 0; i < drainedKeys.Count; i++)
            {
                string key = drainedKeys[i];
                if (string.IsNullOrEmpty(key)) continue;
                lastGatheredTickBySide[key] = now;
                if (fromWorkGather)
                    lastWorkGatherTickBySide[key] = now;
            }
        }
    }

    /// <summary>
    /// 吸奶/挤奶时从池中扣量：按「哪对最满」优先（总满度高的对先扣），同对内先扣较满的一侧，相同时先左（与性别无关）。见 记忆库/逻辑.md、记忆库/要点.md。
    /// </summary>
    /// <param name="amount">要扣的池单位量（与 Charge/Fullness 同单位）</param>
    /// <param name="drainedKeys">若非 null，会填入本次被扣量的池侧 key（用于按侧加喷乳反射刺激）</param>
    /// <param name="drainedAmounts">若非 null，按侧累加本次扣量（便携泵按侧分瓶用）</param>
    /// <returns>实际扣掉的量</returns>
    /// <param name="ignoreBreastLock">密封泵闷渗/泄压时 true，绕过胸部密封拦截。</param>
    public float DrainForConsume(
        float amount,
        List<string> drainedKeys = null,
        bool ignoreBreastLock = false,
        Dictionary<string, float> drainedAmounts = null,
        bool countAsEmptying = true,
        bool recordSessionDrain = false,
        DrainSideOptions sideOptions = default)
    {
        if (amount <= 0f || Pawn == null) return 0f;
        float fullnessBefore = Fullness;
        // 胸部密封（关着的带锁泵）禁止常规扣池；临时开锁后 IsBreastChastityLocked=false
        if (!ignoreBreastLock && MilkCum.RJW.RjwBondageHelper.IsBreastChastityLocked(Pawn))
        {
            CommitQualityPoolDrainedKeys(null);
            return 0f;
        }
        breastFullness ??= new Dictionary<string, float>();
        var entries = OpBreastPoolEntries();
        if (entries.Count == 0)
        {
            SyncLeftRightFromBreastFullness();
            SyncBaseFullness();
            CommitQualityPoolDrainedKeys(null);
            return 0f;
        }
        if (sideOptions.SingleSideOnly
            && TryPickMilkingPrimarySide(sideOptions, out string onlyKey, out _, out _)
            && !string.IsNullOrEmpty(onlyKey))
        {
            return DrainSingleSideOnly(amount, onlyKey, drainedKeys, drainedAmounts, countAsEmptying, recordSessionDrain, sideOptions);
        }
        float remaining = amount;
        var qualityKeysThisDrain = new List<string>(4);
        bool recordSession = countAsEmptying || recordSessionDrain;
        // 单对快路径：绝大多数角色只有 1 对乳房，避免多对排序数组分配
        if (entries.Count <= 2
            && (entries.Count == 1 || (entries.Count == 2 && entries[0].PairIndex == entries[1].PairIndex)))
        {
            remaining = DrainPairEntries(entries, remaining, drainedKeys, drainedAmounts, recordSession, qualityKeysThisDrain, sideOptions);
        }
        else
        {
            // 按单侧 (parentLoadID, L/R) 独立排序：护理优先侧(-1) → 健康侧(0) → 炎症侧(1)；同档满度高先，不连坐拖累健康对侧
            PruneMastitisInflamedSides();
            int[] order = BuildSortedSideOrder(entries, sideOptions);
            for (int oi = 0; oi < order.Length; oi++)
            {
                if (remaining <= 0f) break;
                var e = entries[order[oi]];
                if (string.IsNullOrEmpty(e.Key)) continue;
                float f = GetFullnessForKey(e.Key);
                float take = Mathf.Min(remaining, f);
                if (take > 0f)
                {
                    breastFullness[e.Key] = Mathf.Max(0f, f - take);
                    RecordDrain(e.Key, take, drainedKeys, drainedAmounts);
                    qualityKeysThisDrain?.Add(e.Key);
                    if (recordSession) RecordSessionDrain(e.Key, take);
                    remaining -= take;
                }
            }
        }
        SyncLeftRightFromBreastFullness();
        SyncBaseFullness();
        // 写在 SyncBaseFullness 之后：对账可能再入 DrainDualStore / DrainForConsume，不能留下那一次的侧集
        CommitQualityPoolDrainedKeys(qualityKeysThisDrain);
        float drained = amount - remaining;
        if (countAsEmptying && drained > 0f)
            Pawn.LactatingHediffComp()?.NotifyCountedDrain(drained, fullnessBefore, maxFullness);
        if (drained > 0f)
        {
            MilkCum.RJW.RJWBreastVisualSync.Sync(this);
            BreastSideSync.Sync(this);
        }
        return drained;
    }

    /// <summary>
    /// 性爱泄压：扣各侧超出基础容量的撑大余量。
    /// amountMult&gt;1（塞子/恶魔）可略切入基础容量；&lt;1 只泄部分撑大。
    /// 不刷新维持窗；可抬喷乳。胸部锁则 0。
    /// </summary>
    /// <param name="onlyKeys">非空时只泄这些侧（胸部接触限定碰到侧）。</param>
    public float DrainStretchOverflowOnly(List<string> drainedKeys = null, ICollection<string> onlyKeys = null, float amountMult = 1f)
    {
        if (Pawn == null) return 0f;
        if (MilkCum.RJW.RjwBondageHelper.IsBreastChastityLocked(Pawn)) return 0f;
        if (amountMult <= 0f) return 0f;
        breastFullness ??= new Dictionary<string, float>();
        var entries = OpBreastPoolEntries();
        if (entries == null || entries.Count == 0) return 0f;
        float adaptMult = GetAdaptationCapacityMultiplier(SumEntryCapacity(entries, 0f));
        float drained = 0f;
        for (int i = 0; i < entries.Count; i++)
        {
            BreastPoolEntry e = entries[i];
            if (string.IsNullOrEmpty(e.Key)) continue;
            if (onlyKeys != null && onlyKeys.Count > 0 && !onlyKeys.Contains(e.Key)) continue;
            float cur = GetFullnessForKey(e.Key);
            float baseCap = e.Capacity * adaptMult;
            float overflow = Mathf.Max(0f, cur - baseCap);
            if (overflow <= 1e-4f) continue;
            // mult>1：撑大余量放大切入基础容量，仍不抽成负
            float take = Mathf.Min(cur, overflow * amountMult);
            if (take <= 1e-4f) continue;
            breastFullness[e.Key] = cur - take;
            RecordDrain(e.Key, take, drainedKeys, null);
            drained += take;
        }
        if (drained <= 0f) return 0f;
        SyncLeftRightFromBreastFullness(entries);
        SyncBaseFullness();
        MilkCum.RJW.RJWBreastVisualSync.Sync(this);
        BreastSideSync.Sync(this, entries);
        return drained;
    }

    void CommitQualityPoolDrainedKeys(List<string> drainedThisCall)
    {
        QualityPoolDrainMath.Replace(qualityPoolDrainedKeys, drainedThisCall);
        qualityPoolDrainedKeysValid = true;
    }

    int[] BuildSortedSideOrder(IReadOnlyList<BreastPoolEntry> entries, DrainSideOptions opts)
    {
        var order = new int[entries.Count];
        for (int i = 0; i < order.Length; i++) order[i] = i;
        Array.Sort(order, (a, b) =>
        {
            BreastPoolEntry ea = entries[a];
            BreastPoolEntry eb = entries[b];
            bool priA = opts.PriorityKeys != null && !string.IsNullOrEmpty(ea.Key) && opts.PriorityKeys.Contains(ea.Key);
            bool priB = opts.PriorityKeys != null && !string.IsNullOrEmpty(eb.Key) && opts.PriorityKeys.Contains(eb.Key);
            bool infA = !string.IsNullOrEmpty(ea.Key) && mastitisInflamedSides != null && mastitisInflamedSides.Contains(ea.Key);
            bool infB = !string.IsNullOrEmpty(eb.Key) && mastitisInflamedSides != null && mastitisInflamedSides.Contains(eb.Key);
            float fa = GetFullnessForKey(ea.Key);
            float fb = GetFullnessForKey(eb.Key);
            int cmp = BreastDrainMath.CompareSidesForDrain(
                priA, infA, fa, ea.IsLeft,
                priB, infB, fb, eb.IsLeft,
                opts.SidePreference, opts.PreferHealthy);
            return cmp != 0 ? cmp : a.CompareTo(b);
        });
        return order;
    }

    /// <summary>同对（或单侧）按满度扣减；返回剩余未扣量。</summary>
    float DrainPairEntries(
        IReadOnlyList<BreastPoolEntry> list,
        float remaining,
        List<string> drainedKeys,
        Dictionary<string, float> drainedAmounts,
        bool recordSessionDrain = true,
        List<string> qualityKeysThisDrain = null,
        DrainSideOptions sideOptions = default)
    {
        if (list == null || list.Count == 0 || remaining <= 0f) return remaining;
        if (list.Count == 2)
        {
            BreastPoolEntry leftE = default;
            BreastPoolEntry rightE = default;
            bool hasLeft = false, hasRight = false;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].IsLeft) { leftE = list[i]; hasLeft = true; }
                else { rightE = list[i]; hasRight = true; }
            }
            if (!hasLeft || !hasRight || string.IsNullOrEmpty(leftE.Key) || string.IsNullOrEmpty(rightE.Key))
                return remaining;
            float leftF = GetFullnessForKey(leftE.Key);
            float rightF = GetFullnessForKey(rightE.Key);
            bool leftInf = mastitisInflamedSides != null && mastitisInflamedSides.Contains(leftE.Key);
            bool rightInf = mastitisInflamedSides != null && mastitisInflamedSides.Contains(rightE.Key);
            bool? forceLeft = null;
            if (sideOptions.PriorityKeys != null && sideOptions.PriorityKeys.Count > 0)
            {
                bool priL = sideOptions.PriorityKeys.Contains(leftE.Key);
                bool priR = sideOptions.PriorityKeys.Contains(rightE.Key);
                if (priL != priR)
                    forceLeft = priL;
            }
            bool drainLeftFirst = BreastDrainMath.PreferLeftFirst(
                leftF, rightF, sideOptions.SidePreference, leftInf, rightInf, sideOptions.PreferHealthy, forceLeft);
            string firstKey = drainLeftFirst ? leftE.Key : rightE.Key;
            string secondKey = drainLeftFirst ? rightE.Key : leftE.Key;
            float firstF = drainLeftFirst ? leftF : rightF;
            float secondF = drainLeftFirst ? rightF : leftF;
            float take1 = Mathf.Min(remaining, firstF);
            if (take1 > 0f)
            {
                breastFullness[firstKey] = Mathf.Max(0f, firstF - take1);
                RecordDrain(firstKey, take1, drainedKeys, drainedAmounts);
                qualityKeysThisDrain?.Add(firstKey);
                if (recordSessionDrain) RecordSessionDrain(firstKey, take1);
                remaining -= take1;
            }
            if (remaining > 0f && secondF > 0f)
            {
                float take2 = Mathf.Min(remaining, secondF);
                breastFullness[secondKey] = Mathf.Max(0f, secondF - take2);
                RecordDrain(secondKey, take2, drainedKeys, drainedAmounts);
                qualityKeysThisDrain?.Add(secondKey);
                if (recordSessionDrain) RecordSessionDrain(secondKey, take2);
                remaining -= take2;
            }
            return remaining;
        }
        for (int i = 0; i < list.Count; i++)
        {
            var e = list[i];
            if (remaining <= 0f || string.IsNullOrEmpty(e.Key)) continue;
            float f = GetFullnessForKey(e.Key);
            float take = Mathf.Min(remaining, f);
            if (take > 0f)
            {
                breastFullness[e.Key] = Mathf.Max(0f, f - take);
                RecordDrain(e.Key, take, drainedKeys, drainedAmounts);
                qualityKeysThisDrain?.Add(e.Key);
                if (recordSessionDrain) RecordSessionDrain(e.Key, take);
                remaining -= take;
            }
        }
        return remaining;
    }

    static readonly List<string> GatheredDrainedKeysScratch = new();
    static readonly Dictionary<string, float> GatheredDrainedAmountsScratch = new();

    /// <summary>工单挤奶工时：与本次扣池优先侧相同的满度比例（侧满度/该侧条目容量）。</summary>
    public float GetMilkingWorkSideFullnessRatio()
    {
        var opts = BuildMilkingSideOptions();
        if (TryPickMilkingPrimarySide(opts, out _, out float fullness, out float capacity))
            return Mathf.Clamp01(fullness / Mathf.Max(0.01f, capacity));
        return Mathf.Clamp01(Fullness / Mathf.Max(0.01f, maxFullness));
    }

    DrainSideOptions BuildMilkingSideOptions()
    {
        var milkSideOpts = DrainSideOptions.ForMilking(
            MilkSettings?.preferMilkSide ?? BreastSidePreference.Auto);
        int preferLoadId = MilkSettings?.preferPairLoadId ?? -1;
        if (preferLoadId >= 0)
        {
            var entries = OpBreastPoolEntries();
            if (entries != null)
            {
                var keys = new List<string>(2);
                for (int i = 0; i < entries.Count; i++)
                {
                    if (entries[i].ParentBreastLoadId == preferLoadId && !string.IsNullOrEmpty(entries[i].Key))
                        keys.Add(entries[i].Key);
                }
                if (keys.Count > 0)
                {
                    milkSideOpts.PriorityKeys = keys;
                    return milkSideOpts;
                }
            }
        }
        int preferPair = MilkSettings?.preferPairIndex ?? -1;
        if (preferPair >= 0)
        {
            var entries = OpBreastPoolEntries();
            if (entries != null)
            {
                var keys = new List<string>(2);
                for (int i = 0; i < entries.Count; i++)
                {
                    if (entries[i].PairIndex == preferPair && !string.IsNullOrEmpty(entries[i].Key))
                        keys.Add(entries[i].Key);
                }
                if (keys.Count > 0)
                    milkSideOpts.PriorityKeys = keys;
            }
        }
        return milkSideOpts;
    }

    float DrainSingleSideOnly(
        float amount,
        string sideKey,
        List<string> drainedKeys,
        Dictionary<string, float> drainedAmounts,
        bool countAsEmptying,
        bool recordSessionDrain,
        DrainSideOptions _)
    {
        float fullnessBefore = Fullness;
        float f = GetFullnessForKey(sideKey);
        float take = Mathf.Min(amount, f);
        DrainQualityKeysScratch.Clear();
        bool recordSession = countAsEmptying || recordSessionDrain;
        if (take > 0f)
        {
            breastFullness[sideKey] = Mathf.Max(0f, f - take);
            RecordDrain(sideKey, take, drainedKeys, drainedAmounts);
            DrainQualityKeysScratch.Add(sideKey);
            if (recordSession) RecordSessionDrain(sideKey, take);
        }
        SyncLeftRightFromBreastFullness();
        SyncBaseFullness();
        CommitQualityPoolDrainedKeys(DrainQualityKeysScratch);
        if (countAsEmptying && take > 0f)
            Pawn.LactatingHediffComp()?.NotifyCountedDrain(take, fullnessBefore, maxFullness);
        if (take > 0f)
        {
            MilkCum.RJW.RJWBreastVisualSync.Sync(this);
            BreastSideSync.Sync(this);
        }
        return take;
    }

    /// <summary>与 <see cref="DrainForConsume"/> 同序的工单挤奶首选侧。</summary>
    public bool TryPickMilkingPrimarySide(
        DrainSideOptions sideOptions,
        out string sideKey,
        out float fullness,
        out float sideCapacity)
    {
        sideKey = null;
        fullness = 0f;
        sideCapacity = 0f;
        var entries = OpBreastPoolEntries();
        if (entries == null || entries.Count == 0) return false;
        float baseMax = SumEntryCapacity(entries, 0f);
        float adaptMult = GetAdaptationCapacityMultiplier(baseMax);

        if (entries.Count <= 2
            && (entries.Count == 1 || entries[0].PairIndex == entries[1].PairIndex))
        {
            return TryPickPrimarySideInPair(entries, sideOptions, adaptMult, out sideKey, out fullness, out sideCapacity);
        }

        PruneMastitisInflamedSides();
        int[] order = BuildSortedSideOrder(entries, sideOptions);
        BreastPoolEntry fallback = default;
        float fallbackFull = 0f;
        bool hasFallback = false;
        for (int oi = 0; oi < order.Length; oi++)
        {
            var e = entries[order[oi]];
            if (string.IsNullOrEmpty(e.Key)) continue;
            float cap = e.Capacity * adaptMult;
            if (cap <= 0f) continue;
            float f = GetFullnessForKey(e.Key);
            if (!hasFallback)
            {
                fallback = e;
                fallbackFull = f;
                hasFallback = true;
            }
            if (!sideOptions.SingleSideOnly || f > DualMilkStoreMath.Epsilon)
            {
                sideKey = e.Key;
                fullness = f;
                sideCapacity = cap;
                return true;
            }
        }
        if (hasFallback)
        {
            sideKey = fallback.Key;
            fullness = fallbackFull;
            sideCapacity = fallback.Capacity * adaptMult;
            return true;
        }
        return false;
    }

    bool TryPickPrimarySideInPair(
        IReadOnlyList<BreastPoolEntry> list,
        DrainSideOptions sideOptions,
        float adaptMult,
        out string sideKey,
        out float fullness,
        out float sideCapacity)
    {
        sideKey = null;
        fullness = 0f;
        sideCapacity = 0f;
        if (list == null || list.Count == 0) return false;

        if (list.Count == 2)
        {
            BreastPoolEntry leftE = default;
            BreastPoolEntry rightE = default;
            bool hasLeft = false, hasRight = false;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].IsLeft) { leftE = list[i]; hasLeft = true; }
                else { rightE = list[i]; hasRight = true; }
            }
            if (!hasLeft || !hasRight || string.IsNullOrEmpty(leftE.Key) || string.IsNullOrEmpty(rightE.Key))
                return false;
            float leftF = GetFullnessForKey(leftE.Key);
            float rightF = GetFullnessForKey(rightE.Key);
            bool leftInf = mastitisInflamedSides != null && mastitisInflamedSides.Contains(leftE.Key);
            bool rightInf = mastitisInflamedSides != null && mastitisInflamedSides.Contains(rightE.Key);
            bool? forceLeft = null;
            if (sideOptions.PriorityKeys != null && sideOptions.PriorityKeys.Count > 0)
            {
                bool priL = sideOptions.PriorityKeys.Contains(leftE.Key);
                bool priR = sideOptions.PriorityKeys.Contains(rightE.Key);
                if (priL != priR)
                    forceLeft = priL;
            }
            bool drainLeftFirst = BreastDrainMath.PreferLeftFirst(
                leftF, rightF, sideOptions.SidePreference, leftInf, rightInf, sideOptions.PreferHealthy, forceLeft);
            BreastPoolEntry chosen = drainLeftFirst ? leftE : rightE;
            sideKey = chosen.Key;
            fullness = drainLeftFirst ? leftF : rightF;
            if (sideOptions.SingleSideOnly && fullness <= DualMilkStoreMath.Epsilon)
            {
                BreastPoolEntry alt = drainLeftFirst ? rightE : leftE;
                float altF = drainLeftFirst ? rightF : leftF;
                if (altF > fullness)
                {
                    chosen = alt;
                    sideKey = alt.Key;
                    fullness = altF;
                }
            }
            sideCapacity = chosen.Capacity * adaptMult;
            return !string.IsNullOrEmpty(sideKey) && sideCapacity > 0f;
        }

        var e0 = list[0];
        if (string.IsNullOrEmpty(e0.Key)) return false;
        sideKey = e0.Key;
        fullness = GetFullnessForKey(sideKey);
        sideCapacity = e0.Capacity * adaptMult;
        return sideCapacity > 0f;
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
    /// milkAmount（fResourceAmount）仅为单次可排池上限。大乳只扣整瓶；小数经 <see cref="gatherCarryover"/> 累计取整，杜绝 RoundRandom 刷/丢营养。
    /// </summary>
    new public void Gathered(Pawn doer)
    {
        if (!Active)
        {
            Log.Error(string.Concat(doer, " gathered body resources while not Active: ", parent));
            return; // BUG-09：报错后早退，不再继续扣池与结算。
        }
        Pawn pawn = parent as Pawn;
        BreastPoolExtensions.DiscoverBreasts(pawn);
        float available = Mathf.Min(fResourceAmount, TotalPoolEquivalent());
        float amountToTake;
        if (maxFullness >= 1f)
        {
            // 大乳：只取整瓶，小数残量留池不白扣
            int whole = Mathf.FloorToInt(available);
            if (whole <= 0)
            {
                SyncBaseFullness();
                return;
            }
            amountToTake = whole;
        }
        else
        {
            // 极小乳房：近满排空（可产生小数），靠 gatherCarryover 累计成瓶
            if (available <= 0f)
            {
                SyncBaseFullness();
                return;
            }
            amountToTake = available;
        }
        float fullnessRatioBefore = Mathf.Clamp01(TotalPoolEquivalent() / Mathf.Max(0.01f, maxFullness));
        LactationPhysiologyHelper.BeginSessionDrain(this);
        GatheredDrainedKeysScratch.Clear();
        GatheredDrainedAmountsScratch.Clear();
        var milkSideOpts = BuildMilkingSideOptions();
        float drained = DrainDualStore(
            amountToTake, GatheredDrainedKeysScratch, ignoreBreastLock: false, GatheredDrainedAmountsScratch,
            wantIsNutrition: false, sideOptions: milkSideOpts);
        if (drained > 0f)
            MilkingSprayVisualHelper.Burst(pawn, drained);
        // 挤空/明显排池后清掉溢出累计量，避免 Alert 挤干仍常驻
        if (Fullness < maxFullness * 0.45f)
        {
            ShirtWetLeft = 0f;
            ShirtWetRight = 0f;
        }
        if (Fullness < maxFullness * 0.5f)
            overflowAccumulator = 0f;
        else if (drained > 0f)
            overflowAccumulator = Mathf.Max(0f, overflowAccumulator - drained);
        Building_Milking milkingSpot = (doer.jobs?.curDriver as JobDriver_MilkCumMilk)?.MilkBuilding;
        // 停药/应激外乘已在 AddLetdownReflexStimulus 内；此处只乘台与氛围
        float letdownMult = (milkingSpot?.LetdownStimulusMult() ?? 1f)
            * LactationSocialHelper.GatherLetdownAmbienceMult(pawn);
        var lactHediff = pawn.LactatingHediffWithComps();
        lactHediff?.OnGatheredLetdownByKeys(GatheredDrainedKeysScratch, letdownMult);
        // 与便携泵同口径：相对整池容量，避免 drained/amountToTake≈1 几乎每次都清 undrained
        float drainRatio = drained / Mathf.Max(0.01f, maxFullness);
        LactationPhysiologyHelper.NotifyGatherIntensity(this,
            milkingSpot?.intensityMode ?? MilkingIntensityMode.Normal, drainRatio);
        LactationPhysiologyHelper.EndSessionDrain(this);
        if (milkingSpot != null && MilkCumSettings.enableInflammationModel)
            lactHediff?.TryGetComp<HediffComp_MilkCumLactating>()?.AddInflammationPulse(milkingSpot.InflammationPulse() * IdeoCompat.MilkerInflammationMultiplier(doer));
        LactationSocialHelper.NotifyGatherAmbienceEffects(pawn, milkingSpot);
        LactationSocialHelper.TryMomTeaChatOnActivity(pawn);
        // 仅自挤走机格时算机挤 θ；他人近台带 TargetB 仍是贴身手挤
        bool usedMachineCell = milkingSpot != null && doer == pawn;
        NotifyGatherAdaptationBias(usedMachineCell, milkingSpot?.intensityMode ?? MilkingIntensityMode.Normal);
        float yieldFactor = doer.GetStatValue(StatDefOf.AnimalGatherYield);
        if (milkingSpot != null)
            yieldFactor += milkingSpot.YieldOffset();
        yieldFactor *= LactationSocialHelper.GatherYieldAmbienceMult(pawn, milkingSpot);
        // AnimalGatherYield 仍封顶在扣掉的池量。胸型 GatherSpeedMult 在封顶之后乘，大于 1 的加成才能生效。
        float effectiveYield = Mathf.Min(drained, drained * Mathf.Max(0f, yieldFactor));
        pawn.GetBreastPoolEntries(GatherYieldPoolScratch);
        effectiveYield *= MilkCum.RJW.RJWBreastTypeProfile.AggregateGatherSpeedMult(GatherYieldPoolScratch);
        effectiveYield *= MilkCumSettings.GetLactatingStackYieldMultiplier(pawn);
        // 累计取整：小乳残量与 yieldFactor 折损小数一律进 carryover，永不 RoundRandom
        float total = effectiveYield + gatherCarryover;
        int num = Mathf.FloorToInt(total);
        gatherCarryover = total - num;
        // 扣到池即抬 S（产量取整为 0 也不漏）
        if (drained > 0f)
            lactHediff?.OnGathered();
        if (num <= 0 && parent.Map != null && effectiveYield < drained)
        {
            MoteMaker.ThrowText((doer.DrawPos + parent.DrawPos) / 2f, parent.Map, Lang.ProductWasted, 3.65f);
        }
        else if (num > 0)
        {
            // 挤奶「允许」看手/机名单（自挤始终允许）；吃制品/吸奶不授予工业挤奶权
            bool allowed = doer == pawn || MilkPermissionExtensions.IsAllowedAnyMilker(pawn, doer);
            IdeoCompat.NotifyMilked(pawn, doer, allowed, fullnessRatioBefore, IdeoCompat.IsMachineMilkingSession(pawn, doer, milkingSpot));
            SexperienceCompat.LearnFromMilking(doer, QuirksCompat.HasLactationQuirk(doer) ? 55f : 40f);
            EcoSocialHelper.NotifyMilkedSuppression(pawn, doer);
            // 按侧分摊件数，各侧独立盖章（与便携泵同口径）
            EmitGatheredBySide(doer, milkingSpot, GatheredDrainedAmountsScratch, drained, num);
        }
        SyncBaseFullness();
        // 10.8-5：挤奶心情细分 — 被允许的人挤奶给正面记忆，否则给强制挤奶负面记忆
        if (drained > 0f && parent is Pawn milkedPawn && milkedPawn.RaceProps.Humanlike && milkedPawn.needs?.mood?.thoughts?.memories != null)
        {
            if (doer == milkedPawn || MilkPermissionExtensions.IsAllowedAnyMilker(milkedPawn, doer))
            {
                if (MilkCumDefOf.MilkCum_AllowedMilking != null)
                    milkedPawn.needs.mood.thoughts.memories.TryGainMemory(MilkCumDefOf.MilkCum_AllowedMilking);
                if (milkedPawn.HasDrugInducedLactation() && MilkCumDefOf.MilkCum_Prolactin_Joy != null)
                    milkedPawn.needs.mood.thoughts.memories.TryGainMemory(MilkCumDefOf.MilkCum_Prolactin_Joy);
            }
            else if (MilkCumDefOf.MilkCum_ForcedMilking != null)
                milkedPawn.needs.mood.thoughts.memories.TryGainMemory(MilkCumDefOf.MilkCum_ForcedMilking);
            // 束缚全面榨取梯度：多重拘束时给记忆；Masochist/Cumslut 反转档
            if (drained > 0f && MilkCum.RJW.RjwBondageHelper.IsHeavilyRestrained(milkedPawn))
            {
                ThoughtDef bound = MilkCumDefOf.MilkCum_BondageFullExtract;
                if (bound != null)
                {
                    var mem = (Thought_Memory)ThoughtMaker.MakeThought(bound);
                    if (mem != null)
                    {
                        if (bound.stages != null && bound.stages.Count > 1
                            && (QuirksCompat.HasNamedQuirk(milkedPawn, "Masochist")
                                || QuirksCompat.HasNamedQuirk(milkedPawn, "Cumslut")))
                            mem.SetForcedStage(1);
                        milkedPawn.needs.mood.thoughts.memories.TryGainMemory(mem);
                    }
                }
            }
        }
        // 工单挤奶：刷心情计时 + 残量窗（按实际扣到的侧写入）
        if (drained > 0f)
            MarkGatheredNow(fromWorkGather: true, drainedKeys: GatheredDrainedKeysScratch);
        // 规格：挤奶时仅缓解本次实际扣到的侧对应的乳腺炎（修复“隔山打牛”）
        if (parent is Pawn pawnForMastitis && MilkCumDefOf.MilkCum_Mastitis != null
            && pawnForMastitis.health?.hediffSet != null
            && GatheredDrainedAmountsScratch.Count > 0)
        {
            var drainedParts = new HashSet<BodyPartRecord>();
            foreach (var kv in GatheredDrainedAmountsScratch)
            {
                if (kv.Value <= 1e-6f) continue;
                BodyPartRecord dp = pawnForMastitis.GetPartForSideKey(kv.Key);
                if (dp != null) drainedParts.Add(dp);
            }
            if (drainedParts.Count > 0)
            {
                var hediffs = pawnForMastitis.health.hediffSet.hediffs;
                for (int i = hediffs.Count - 1; i >= 0; i--)
                {
                    Hediff mastitis = hediffs[i];
                    if (mastitis.def != MilkCumDefOf.MilkCum_Mastitis || mastitis.Severity <= 0.01f) continue;
                    if (mastitis.Part != null && !drainedParts.Contains(mastitis.Part)) continue;
                    mastitis.Severity = Mathf.Max(0f, mastitis.Severity - 0.05f);
                    if (mastitis.Severity <= 0f)
                        pawnForMastitis.health.RemoveHediff(mastitis);
                }
                PruneMastitisInflamedSides();
            }
        }
        // RJW Menstruation：挤奶推进乳头进度（替代对方旧 MilkModule）
        if (pawn != null)
            MenstruationCompat.NotifyGathered(pawn, doer == pawn ? 1f : 0.7f);
    }

    /// <summary>规格：乳腺炎/堵塞可由长时间满池、卫生、受伤等触发。每 2000 tick 判定一次；参数由 MilkCumSettings 可调；营养好则 MTB 延长（风险降低）。</summary>
    private void TryTriggerMastitis()
    {
        if (MilkCumDefOf.MilkCum_Mastitis == null || Pawn == null || !Pawn.IsLactating()) return;
        if (!MilkCumSettings.allowMastitis) return;
        if (!Pawn.RaceProps.Humanlike && !MilkCumSettings.allowAnimalMastitis) return;
        var poolEntries = OpBreastPoolEntries();
        if (!MilkCum.RJW.RJWBreastTypeProfile.AggregateAnyMastitisSusceptible(poolEntries)) return;
        bool longFull = ticksFullPool >= 60000;
        float hygieneRisk = DubsBadHygieneCompat.GetHygieneRiskFactorForMastitis(Pawn);
        // MTB 路径门槛：仅简单乳腺炎触发用 ≥0.4；四层炎症 I 用连续 hygieneRisk，无此门槛
        bool badHygiene = hygieneRisk >= 0.4f;
        bool torsoInjury = HasTorsoOrBreastInjury(Pawn);
        if (!longFull && !badHygiene && !torsoInjury) return;
        float mtbDays = MilkCumSettings.mastitisBaseMtbDays;
        if (mtbDays < 0.1f) mtbDays = 0.1f;
        if (longFull) mtbDays /= Mathf.Max(0.1f, MilkCumSettings.overFullnessRiskMultiplier);
        if (badHygiene) mtbDays /= Mathf.Max(0.1f, (0.5f + hygieneRisk) * MilkCumSettings.hygieneRiskMultiplier);
        if (torsoInjury) mtbDays /= 1.3f;
        // 营养/饥饿缓解：饱腹时 MTB 延长（风险降低），饥饿时缩短
        float nutritionFactor = 0.5f + 0.5f * Mathf.Clamp(PawnUtility.BodyResourceGrowthSpeed(Pawn), 0f, 1f);
        mtbDays *= Mathf.Max(0.3f, nutritionFactor);
        float raceMultiplier = Pawn.RaceProps.Humanlike ? MilkCumSettings.mastitisMtbDaysMultiplierHumanlike : MilkCumSettings.mastitisMtbDaysMultiplierAnimal;
        mtbDays *= Mathf.Max(0.01f, raceMultiplier);
        mtbDays *= Mathf.Max(0.01f, Pawn.GetMastitisMtbGeneMultiplier());
        mtbDays *= Mathf.Max(0.5f, EcoSocialHelper.GetWeatherMastitisMtbMult(Pawn));
        mtbDays *= Mathf.Max(0.5f, KcdPiercingFluidAccessHelper.GetBreastMastitisMtbMult(Pawn));
        // 停药大池期：更容易堵塞/炎
        if (InPostDrugWithdrawalWindow)
            mtbDays *= 0.65f;
        mtbDays /= Mathf.Max(0.1f, MilkCum.RJW.RjwBondageHelper.LockedBraRiskMult(Pawn));
        if (!Rand.MTBEventOccurs(mtbDays, 60000f, 2000f)) return;
        if (!TryPickMastitisTarget(out BodyPartRecord targetPart, out string sideKey)) return;
        if (string.IsNullOrEmpty(sideKey)) return;
        ApplyMastitisHit(targetPart, sideKey, 0.15f);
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
            EmitGatheredAdultDrainStacks(doer, milkingSpot, keys[0], totalCount, keys);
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
            EmitGatheredAdultDrainStacks(doer, milkingSpot, keys[i], floor[i], oneKey);
        }
    }

    void EmitGatheredAdultDrainStacks(Pawn doer, Building_Milking milkingSpot, string sideKey, int count, List<string> qualityKeys)
    {
        if (count <= 0) return;
        ThingDef sideMilkDef = ResolveMilkDefForSide(sideKey);
        bool adultDepth = Pawn != null && Pawn.IsAdult();
        for (int i = 0; i < count; i++)
        {
            float q;
            if (adultDepth)
            {
                float depth = TakeNextAdultDrainDepth01(sideKey);
                q = MilkQualityHelper.QualityForAdultDrainStamp(Pawn, qualityKeys, depth);
            }
            else
                q = MilkQualityHelper.QualityForGather(Pawn, qualityKeys);
            // 双池玩法 1：按抽取前后水位计算前奶/后奶比例并盖章
            float hindmilkRatio = ComputeSideHindmilkStamp(sideKey);
            EmitGatheredStack(doer, milkingSpot, 1, q, sideMilkDef, hindmilkRatio);
        }
    }

    float ComputeSideHindmilkStamp(string sideKey)
    {
        if (string.IsNullOrEmpty(sideKey)) return -1f;
        var entries = OpBreastPoolEntries();
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i].Key != sideKey) continue;
            float baseCap = Mathf.Max(0.01f, entries[i].Capacity * GetSideAdaptationMultiplier(sideKey, entries[i].Capacity, GetAdaptationCapacityMultiplier()));
            float afterRatio = Mathf.Clamp01(GetFullnessForKey(sideKey) / baseCap);
            float drainedAmt = GatheredDrainedAmountsScratch.TryGetValue(sideKey, out float da) ? da : 0f;
            float beforeRatio = Mathf.Clamp01((GetFullnessForKey(sideKey) + drainedAmt) / baseCap);
            return DualMilkStoreMath.ComputeHindmilkRatio(beforeRatio, afterRatio);
        }
        return -1f;
    }

    void EmitGatheredStack(Pawn doer, Building_Milking milkingSpot, int count, float milkQuality, ThingDef overrideDef = null, float hindmilkRatio = -1f)
    {
        ThingDef outDef = overrideDef ?? ResourceDef;
        if (outDef == null) return;
        int num = count;
        while (num > 0)
        {
            int stack = Mathf.Clamp(num, 1, outDef.stackLimit);
            num -= stack;
            Thing thing = ThingMaker.MakeThing(outDef);
            if (thing.TryGetComp<CompShowProducer>() is CompShowProducer show)
            {
                if (Pawn.RaceProps.Humanlike)
                {
                    show.producer = Pawn;
                    show.producerKind = Pawn.kindDef;
                }
                if (milkQuality >= 0f)
                    show.milkQuality = milkQuality;
                if (hindmilkRatio >= 0f)
                    show.hindmilkRatio = hindmilkRatio;
                LactationPhysiologyHelper.ApplyColostrumStamp(show, this);
                var fo = CompShowProducer.FlavorFromDef(outDef);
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
        if (!MilkCumSettings.enableTissueAdaptation) return;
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

    /// <summary>选当前最满、非免疫侧；不改炎侧集合（由调用方在新挂炎时 Clear+Mark）。</summary>
    public bool TryPickMastitisTarget(out BodyPartRecord part, out string sideKey)
    {
        part = null;
        sideKey = null;
        var entries = OpBreastPoolEntries();
        if (entries == null || entries.Count == 0)
        {
            part = Pawn.GetBreastOrChestPart();
            return part != null;
        }
        float bestFull = -1f;
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i].ImmuneToMastitis) continue;
            float f = GetFullnessForKey(entries[i].Key);
            if (f > bestFull)
            {
                bestFull = f;
                sideKey = entries[i].Key;
            }
        }
        if (string.IsNullOrEmpty(sideKey))
            return false;
        part = Pawn.GetPartForSideKey(sideKey)
            ?? Pawn.GetBreastOrChestPart();
        return part != null;
    }

    /// <summary>兼容入口：只选部位，不绑定侧炎。</summary>
    public BodyPartRecord PickMastitisPart()
        => TryPickMastitisTarget(out BodyPartRecord part, out _) ? part : null;

    /// <summary>Anomaly 可选：长期胀满且未治乳腺炎时，低概率挂诡秘压力 hediff 并发信。</summary>
    private void TryWeirdMilkPressureEvent()
    {
        if (!ModsConfig.AnomalyActive || Pawn == null || !Pawn.IsLactating()) return;
        if (MilkCumDefOf.MilkCum_WeirdMilkPressure == null) return;
        if (Pawn.health?.hediffSet?.HasHediff(MilkCumDefOf.MilkCum_WeirdMilkPressure) == true) return;
        bool longEngorged = ticksFullPool >= 120000; // ~2 日连续满
        bool untreatedMastitis = MilkCumDefOf.MilkCum_Mastitis != null
            && Pawn.health.hediffSet.HasHediff(MilkCumDefOf.MilkCum_Mastitis);
        if (!longEngorged && !untreatedMastitis) return;
        if (!longEngorged || !untreatedMastitis) return; // 两者同时才掷
        // 约每 15 游戏日一次机会
        if (!Rand.MTBEventOccurs(15f, 60000f, 2000f)) return;
        Pawn.health.AddHediff(MilkCumDefOf.MilkCum_WeirdMilkPressure, Pawn.GetBreastOrChestPart());
        if (Pawn.Faction == Faction.OfPlayer && Pawn.MapHeld != null)
        {
            Find.LetterStack.ReceiveLetter(
                "MilkCum.WeirdMilkPressureLetterLabel".Translate(),
                "MilkCum.WeirdMilkPressureLetterText".Translate(Pawn.Named("PAWN")),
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
            if (MilkCumDefOf.MilkCum_Mastitis != null && h.def == MilkCumDefOf.MilkCum_Mastitis) continue;
            if (h.def is HediffDef_SexPart) continue;
            if (h.Part?.def?.defName == null) continue;
            string dn = h.Part.def.defName;
            if (dn.StartsWith("Torso") || dn.StartsWith("Chest")
                || dn.IndexOf("Breast", System.StringComparison.OrdinalIgnoreCase) >= 0
                || dn.IndexOf("Nipple", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
        }
        return false;
    }
}
