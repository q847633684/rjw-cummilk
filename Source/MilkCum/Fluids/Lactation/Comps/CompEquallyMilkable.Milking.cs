using System.Collections.Generic;
using MilkCum.Core;
using MilkCum.Core.Settings;
using MilkCum.Fluids.Lactation.Hediffs;
using MilkCum.Fluids.Lactation.Helpers;
using MilkCum.Fluids.Shared.Comps;
using MilkCum.Fluids.Shared.Data;
using MilkCum.Fluids.Shared.Utils;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Fluids.Lactation.Comps;

/// <summary>挤奶流速与产奶：单侧/总流速、SpawnBottles、PlaceMilkThingOnce。见 记忆库/docs/泌乳系统逻辑图。</summary>
public partial class CompEquallyMilkable
{
    /// <summary>单侧流速（池单位/秒），index 为 GetCachedEntries() 下标。吸奶只关心一侧时用此方法避免分配全表。</summary>
    private float GetMilkingFlowRateForSideIndex(int index, bool isMachine, Building_Milking building)
    {
        float baseFlowPerSecond = 60f / Mathf.Max(0.01f, MilkCumSettings.milkingWorkTotalBase);
        var lactatingComp = Pawn?.LactatingHediffComp();
        breastFullness ??= new Dictionary<string, float>();
        var entries = GetCachedEntries();
        var network = FluidPoolNetwork.Build(entries, breastFullness);
        float speedMult = 1f + (isMachine ? (building?.SpeedOffset() ?? 0f) : 0f);
        speedMult = Mathf.Max(0.01f, speedMult);
        if (lactatingComp == null)
        {
            float maxF = Mathf.Max(0.01f, maxFullness);
            float f = Mathf.Clamp01(Fullness / maxF);
            return baseFlowPerSecond * (f * f) * speedMult;
        }
        if (entries.Count == 0)
        {
            float letdown = Mathf.Max(0.01f, lactatingComp.GetLetdownReflexFlowMultiplier());
            float maxF = Mathf.Max(0.01f, maxFullness);
            float f = Mathf.Clamp01(Fullness / maxF);
            return baseFlowPerSecond * (f * f) * letdown * speedMult;
        }
        if (index < 0 || index >= entries.Count) return 0f;
        var e = entries[index];
        if (string.IsNullOrEmpty(e.Key)) return 0f;
        float fullness = GetFullnessForKey(e.Key);
        float cap = Mathf.Max(0.01f, e.Capacity);
        float fSide = Mathf.Clamp01(fullness / cap);
        float letdownSide = Mathf.Max(0.01f, lactatingComp.GetLetdownReflexFlowMultiplier(e.Key));
        float duct = GetDuctTakeFactor(e, network, isMachine);
        return baseFlowPerSecond * (fSide * fSide) * letdownSide * speedMult * duct;
    }

    /// <summary>挤奶时的挤出流速（池单位/秒）：各侧按「该侧满度/该侧容量」算挤出乳压 f² 与该侧 letdown，求和后×基准×机器倍率。手挤用总流速；机器挤用 GetMilkingFlowRatesPerSide 每侧独立、并行。</summary>
    public float GetMilkingFlowRate(bool isMachine, Building_Milking building = null)
    {
        var perSide = GetMilkingFlowRatesPerSide(isMachine, building);
        float sum = 0f;
        for (int i = 0; i < perSide.Count; i++)
            sum += perSide[i];
        return sum;
    }

    /// <summary>各侧的挤出流速（池单位/秒），与 GetCachedEntries() 顺序一致。手挤用其和；机器挤用每侧独立排空、并行，总耗时由最慢一侧决定。无分侧时返回单元素列表。</summary>
    public List<float> GetMilkingFlowRatesPerSide(bool isMachine, Building_Milking building = null)
    {
        var entries = GetCachedEntries();
        int n = entries.Count > 0 ? entries.Count : 1;
        var list = new List<float>(n);
        for (int i = 0; i < n; i++)
            list.Add(GetMilkingFlowRateForSideIndex(i, isMachine, building));
        return list;
    }

    /// <summary>吸奶专用：按「即将被吸的那一侧」的流速，选侧规则与 DrainForConsume(..., singleSideOnly: true) 一致；只算单侧不分配全表。</summary>
    public float GetMilkingFlowRateForSingleSide()
    {
        int idx = GetFirstDrainSideIndex();
        return GetMilkingFlowRateForSideIndex(idx, false, null);
    }

    /// <summary>放置一个奶物品并设置产主信息与品质；整瓶与未满瓶共用，减少重复。</summary>
    private static void PlaceMilkThingOnce(Thing thing, Pawn producer, Building_Milking milkingSpot, Pawn doer)
    {
        if (thing.TryGetComp<CompShowProducer>() is CompShowProducer compShowProducer && producer != null && producer.RaceProps.Humanlike)
        {
            if (MilkCumSettings.HasRaceTag(thing))
                compShowProducer.producerKind = producer.kindDef;
            if (MilkCumSettings.HasPawnTag(thing))
                compShowProducer.producer = producer;
        }
        float bottleQuality = 0.7f;
        if (producer != null)
            bottleQuality = GetMilkQualityForProducer(producer);
        if (thing.TryGetComp<CompMilkQuality>() is CompMilkQuality milkQuality)
            milkQuality.quality = bottleQuality;
        // 可选：内部 0..1 → 原版 QualityCategory（默认关；见 记忆库/design/奶瓶品质与QualityCategory.md）
        MilkQualityCategoryUtility.TryApplyVanillaQuality(thing, bottleQuality);
        if (milkingSpot != null)
            milkingSpot.PlaceMilkThing(thing);
        else if (doer != null && doer.Spawned)
            GenPlace.TryPlaceThing(thing, doer.Position, doer.Map, ThingPlaceMode.Near);
    }

    /// <summary>瓶品质权威路径（见 记忆库/design/代码审阅-泌乳系统核心逻辑-2026-07 品质双轨）：急性病灶（乳腺炎/脓肿/淤积）硬覆盖为低值；
    /// 否则若四层模型 <see cref="MilkCumSettings.enableMilkQuality"/> 开启，直接采用 <see cref="HediffComp_EqualMilkingLactating.GetMilkQuality"/>（饱食度×炎症）；
    /// 未开启时回退到旧的 L 高低二档启发式。<see cref="HediffComp_EqualMilkingLactating.GetMilkQuality"/> 不再被其他产瓶路径单独调用。</summary>
    /// <summary>产主当前乳汁品质（吸奶/直接哺乳等无瓶路径取用，与产瓶品质同源）。缺省用中性品质 0.7（营养因子=1）。</summary>
    internal float CurrentMilkQuality() => parent is Pawn p ? GetMilkQualityForProducer(p) : 0.7f;

    private static float GetMilkQualityForProducer(Pawn producer)
    {
        if (producer?.health?.hediffSet == null) return 0.7f;
        if (MilkCumDefOf.EM_BreastAbscess != null && producer.health.hediffSet.GetFirstHediffOfDef(MilkCumDefOf.EM_BreastAbscess) != null)
            return 0.12f;
        if (MilkCumDefOf.EM_Mastitis != null && producer.health.hediffSet.GetFirstHediffOfDef(MilkCumDefOf.EM_Mastitis) != null)
            return 0.3f;
        if (MilkCumDefOf.EM_LactationalMilkStasis != null && producer.health.hediffSet.GetFirstHediffOfDef(MilkCumDefOf.EM_LactationalMilkStasis) != null)
            return 0.48f;
        var lactating = producer.LactatingHediffComp();
        float q;
        if (MilkCumSettings.enableMilkQuality && lactating != null)
            q = lactating.GetMilkQuality();
        else
        {
            float effectiveL = lactating?.EffectiveLactationAmountForFlow ?? 0f;
            q = effectiveL >= 0.5f ? 0.9f : 0.6f;
        }
        if (MilkCumDefOf.EM_Colostrum != null && producer.health.hediffSet.HasHediff(MilkCumDefOf.EM_Colostrum))
            q = Mathf.Clamp01(q + Mathf.Clamp(MilkCumSettings.colostrumQualityBonus, 0f, 0.5f));
        return q;
    }

    /// <summary>流速驱动挤奶：根据已扣池总量生成奶瓶并处理心情/乳腺炎等（不再次扣池）。由 JobDriver 按速率逐 tick 扣池后调用。1 池单位 = 1 瓶，不做采集加成。drainedKeys 非空时对被扣量侧对应的乳腺炎做额外排空缓解。</summary>
    /// <param name="skipMilkingMoodMemories">为 true 时不写入允许/强制挤奶类记忆（如穿戴式挤奶器自采集）。</param>
    public void SpawnBottlesForDrainedAmount(float totalDrained, Pawn doer, Building_Milking milkingSpot = null, ICollection<string> drainedKeys = null, bool skipMilkingMoodMemories = false)
    {
        if (totalDrained <= 0f)
        {
            SyncBaseFullness();
            return;
        }
        totalDrainedLifetime += totalDrained;
        gatherCountLifetime++;
        Pawn pawn = parent as Pawn;
        int tick = Find.TickManager.TicksGame;
        float fullnessBeforeTotal = Fullness;
        const float onGatheredThreshold = 0.0001f;
        if (totalDrained > onGatheredThreshold)
            pawn?.LactatingHediffWithComps()?.OnGathered();
        pawn?.LactatingHediffWithComps()?.TryGetComp<HediffComp_EqualMilkingLactating>()?.AddRemainingDays(1f);
        int numBottles = Mathf.FloorToInt(totalDrained);
        if (totalDrained - numBottles >= 0.999f)
            numBottles++;
        int bottlesSpawned = 0;
        if (numBottles > 0)
        {
            int num = numBottles;
            while (num > 0)
            {
                int stack = Mathf.Clamp(num, 1, ResourceDef.stackLimit);
                num -= stack;
                Thing thing = ThingMaker.MakeThing(ResourceDef);
                thing.stackCount = stack;
                PlaceMilkThingOnce(thing, pawn, milkingSpot, doer);
                bottlesSpawned += stack;
            }
        }
        else if (totalDrained >= 0.001f && totalDrained < 1f && MilkCumDefOf.EM_HumanMilkPartial != null && ResourceDef == MilkCumDefOf.EM_HumanMilk)
        {
            Thing thing = ThingMaker.MakeThing(MilkCumDefOf.EM_HumanMilkPartial);
            if (thing.TryGetComp<CompPartialMilk>() is CompPartialMilk compPartial)
                compPartial.fillAmount = totalDrained;
            PlaceMilkThingOnce(thing, pawn, milkingSpot, doer);
            bottlesSpawned = 1;
        }
        SyncBaseFullness();
        if (MilkCumSettings.milkingActionLog && pawn != null && totalDrained > 0f)
        {
            float fullnessAfterTotal = Fullness;
            MilkCumSettings.MilkingActionLogMessage($"pawn={pawn.LabelShort} tick={tick} mode=SpawnBottles drained={totalDrained:F3} bottlesSpawned={bottlesSpawned} fullnessBefore={fullnessBeforeTotal:F3} fullnessAfter={fullnessAfterTotal:F3} doer={doer?.LabelShort}");
        }
        // 心情：被挤者 Allowed/Forced + 挤奶者 + 旁观。畜化手/机挤 skip 后由 McHandMilkingSocial 写 MC_* 并补挤奶者/旁观。
        if (!skipMilkingMoodMemories && parent is Pawn milkedPawn)
            MilkingMoodHelper.ApplyEmMilkingEventMoods(milkedPawn, doer);
        lastGatheredTick = Find.TickManager.TicksGame;
        if (parent is Pawn pawnForRelief)
            MilkRelatedHealthHelper.ApplyMilkingPhysicalRelief(pawnForRelief, drainedKeys);
    }
}
