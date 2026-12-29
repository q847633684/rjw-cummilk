using Cumpilation;
using rjw;
using UnityEngine;
using System.Collections.Generic;
using BodyFluid.Core;
using RimWorld;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Fluids;

/// <summary>
/// 便携泵睡梦/卧床自动排空辅助（方案 A：严格依赖已关联且通电的床边集液站 <c>BodyFluid_BedsidePumpStation</c>）。
/// 穿戴便携吸奶/吸精/吸阴泵的小人躺在关联了通电床边集液站的床上时：
/// 1. 收入集液站内置储存（<see cref="Comp_BedsideStationStorage"/>，通电保鲜）；
/// 2. 储存满时整齐堆叠在集液站同格或附近；
/// 3. 仅深度睡眠撇脂路径向便携泵提供床边流速加成（<see cref="BedsideStationFlowMult"/>）；醒着躺床边不加速。
/// 人形便携泵产出不进奶管。
/// 未关联床边集液站或未通电时，不触发自动排空。
/// </summary>
public static class PortablePumpBedDrainHelper
{
    static readonly List<BreastPoolEntry> BedDrainPoolScratch = new(8);
    public const string BedsideStationDefName = "BodyFluid_BedsidePumpStation";
    public const float BedsideStationFlowMult = 1.2f;
    public const float UdderBedsideExtraMult = 1.25f; // Udder 在床边再乘（相对统一 1.2）

    /// <summary>深度睡眠：LayDown.asleep，或 Rest 高且未醒。</summary>
    public static bool IsDeepSleeping(Pawn pawn)
    {
        if (pawn == null) return false;
        if (pawn.jobs?.curDriver is JobDriver_LayDown lay)
        {
            try
            {
                if (lay.asleep) return true;
            }
            catch { /* API */ }
        }
        if (pawn.Awake()) return false;
        return (pawn.needs?.rest?.CurLevelPercentage ?? 0f) >= 0.65f;
    }

    /// <summary>床边流速：基础 1.2；Udder 胸型再 ×1.25。</summary>
    public static float GetBedsideFlowMult(Pawn wearer)
    {
        if (!HasActiveBedsideStation(wearer)) return 1f;
        float m = BedsideStationFlowMult;
        wearer.GetBreastPoolEntries(BedDrainPoolScratch);
        var entries = BedDrainPoolScratch;
        if (entries != null && BodyFluid.RJW.RJWBreastTypeProfile.AggregateGatherSpeedMult(entries) >= 1.15f)
            m *= UdderBedsideExtraMult;
        return m;
    }

    /// <summary>返回该小人当前所躺床铺上已关联且通电运行中的床边集液站；无则返回 null。</summary>
    public static Thing GetActiveBedsideStation(Pawn wearer)
    {
        if (wearer == null || !wearer.Spawned || wearer.Map == null)
            return null;

        Building_Bed bed = wearer.CurrentBed();
        if (bed == null || bed.Destroyed || bed.Map != wearer.Map)
            return null;

        CompAffectedByFacilities affected = bed.TryGetComp<CompAffectedByFacilities>();
        if (affected == null)
            return null;

        List<Thing> linked = affected.LinkedFacilitiesListForReading;
        if (linked == null || linked.Count == 0)
            return null;

        for (int i = 0; i < linked.Count; i++)
        {
            Thing f = linked[i];
            if (f == null || f.Destroyed || f.def?.defName != BedsideStationDefName)
                continue;
            CompPowerTrader power = f.TryGetComp<CompPowerTrader>();
            if (power != null && !power.PowerOn)
                continue;
            return f;
        }

        return null;
    }

    /// <summary>小人当前是否正受益于已关联且通电的床边集液站。</summary>
    public static bool HasActiveBedsideStation(Pawn wearer) => GetActiveBedsideStation(wearer) != null;

    /// <summary>
    /// 尝试通过已关联且通电的床边集液站自动排空便携泵产出的 1 份液体。
    /// 返回 true 表示已处理；返回 false 表示无有效集液站，由调用方走原有背包/脚下掉落逻辑。
    /// </summary>
    public static bool TryRouteFromBed(Pawn wearer, Thing thing)
    {
        if (wearer == null || thing == null)
            return false;

        Thing station = GetActiveBedsideStation(wearer);
        if (station == null || station.Map == null)
            return false;

        // 人形便携泵产出留在床边站，不进奶管。
        if (station.TryGetComp<Comp_BedsideStationStorage>()?.TryAccept(thing) == true)
            return true;

        // 储存满：整齐堆叠在集液站同格，放不下则附近落地
        if (GenPlace.TryPlaceThing(thing, station.Position, station.Map, ThingPlaceMode.Direct))
            return true;
        return GenPlace.TryPlaceThing(thing, station.Position, station.Map, ThingPlaceMode.Near);
    }

    /// <summary>泵/对连体系里 1 件瓶装物折合的液体量（与便携泵出瓶时送入袋/对连的 0.2 一致）。</summary>
    public const float FluidPerBottledItem = 0.2f;

    /// <summary>
    /// 床边集液站接收一份液体（对连溢出等）：
    /// 1. 先存入站内已有的同种或空无菌袋；
    /// 2. 其余按正常泵产出同样的方式折成瓶装物存入站内储存（不凭空生成无菌袋），不足 1 件的零头记在站上；
    /// 3. 没有对应瓶装物或站已满时，返回实际存入量，剩余由调用方保留（暂停送入，不漏地、不丢失）。
    /// </summary>
    public static float TryAcceptFluid(Thing station, InfusedFluidKind kind, float amount, Pawn source)
    {
        if (station == null || kind == InfusedFluidKind.None || amount <= 0f) return 0f;
        if (!FluidProducerUtility.IsValidProducer(source)) return 0f; // 无产主液体不存入床边站，也不补记
        Comp_BedsideStationStorage storage = station.TryGetComp<Comp_BedsideStationStorage>();
        ThingOwner<Thing> container = storage?.Container;
        if (container == null || !station.Spawned) return 0f;
        storage.PurgeProducerlessRemainders();

        float stored = 0f;
        for (int i = 0; i < container.Count && stored < amount - 0.0001f; i++)
        {
            Comp_SterileBag bag = container[i]?.TryGetComp<Comp_SterileBag>();
            if (bag == null || bag.IsFull) continue;
            if (!bag.IsEmpty && bag.SourceProducer != null && source != null && bag.SourceProducer != source) continue;
            stored += bag.Add(kind, amount - stored, source);
        }

        float left = amount - stored;
        if (left <= 0.0001f) return stored;
        if (!TryGetBottledItem(kind, source, out ThingDef itemDef)) return stored;

        float per = FluidPerBottledItem;
        float rem = storage.GetFluidRemainder(kind, source);
        Pawn remSource = source;
        float pool = rem + left;
        int want = (int)Mathf.Floor(pool / per + 0.0001f);
        int made = 0;
        while (made < want)
        {
            Thing bottle = MakeBottledItem(itemDef, remSource);
            if (bottle == null) break;
            if (!storage.TryAccept(bottle))
            {
                if (!bottle.Destroyed) bottle.Destroy();
                break;
            }
            made++;
        }
        float after = pool - made * per;
        if (made < want)
        {
            // 站满：只保留不足 1 件的零头，其余退回调用方
            float keep = Mathf.Min(after, per - 0.0001f);
            if (keep < 0f) keep = 0f;
            storage.SetFluidRemainder(kind, keep, remSource);
            float accepted = Mathf.Clamp(made * per + keep - rem, 0f, left);
            return stored + accepted;
        }
        storage.SetFluidRemainder(kind, after, remSource);
        return amount;
    }

    /// <summary>液体种类对应的瓶装物：奶按来源的奶制品；精液/潮吹液按 Cumpilation 收集 Def 的物品；尿液等没有瓶装物。</summary>
    static bool TryGetBottledItem(InfusedFluidKind kind, Pawn source, out ThingDef itemDef)
    {
        itemDef = null;
        switch (kind)
        {
            case InfusedFluidKind.Milk:
                itemDef = source?.MilkDef() ?? BodyFluidDefOf.BodyFluid_HumanMilk;
                return itemDef != null;
            case InfusedFluidKind.Cum:
                return TryGatheringItem("Cum", out itemDef);
            case InfusedFluidKind.GirlCum:
                return TryGatheringItem("GirlCum", out itemDef);
            case InfusedFluidKind.LivingLatex:
                itemDef = BodyFluidDefOf.BodyFluid_LivingLatex;
                return itemDef != null;
            default:
                return false;
        }
    }

    static bool TryGatheringItem(string fluidDefName, out ThingDef itemDef)
    {
        itemDef = null;
        SexFluidDef fluid = DefDatabase<SexFluidDef>.GetNamedSilentFail(fluidDefName);
        if (fluid == null) return false;
        return Cumpilation.Gathering.GatheringUtility.TryGetItemStep(fluid, out _, out itemDef) && itemDef != null;
    }

    static Thing MakeBottledItem(ThingDef itemDef, Pawn producer)
    {
        if (itemDef == null) return null;
        bool hook = producer != null && itemDef.defName == "Cumpilation_Cum";
        if (hook) BodyFluid.Fluids.CumpilationIntegration.CumProducerForNextSpawn = producer;
        Thing thing;
        try { thing = ThingMaker.MakeThing(itemDef); }
        finally { if (hook) BodyFluid.Fluids.CumpilationIntegration.CumProducerForNextSpawn = null; }
        if (thing == null) return null;
        thing.stackCount = 1;
        if (producer != null)
        {
            var show = thing.TryGetComp<Comp_ShowProducer>();
            if (show != null)
            {
                show.producer = producer;
                show.producerKind = producer.kindDef;
            }
        }
        return thing;
    }
}
