using System;
using System.Collections.Generic;
using MilkCum.Milk.Comps;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.Helpers;

/// <summary>
/// 便携泵睡梦/卧床自动排空辅助（方案 A：严格依赖已关联且通电的床边集液站 <c>MilkCum_BedsidePumpStation</c>）。
/// 穿戴便携吸奶/吸精/吸阴泵的小人躺在关联了通电床边集液站的床上时：
/// 1. 优先将产出并入集液站自身或相邻格的管网（由 PipeSystem 程序集注入）；
/// 2. 否则收入集液站内置储存（<see cref="Comp_BedsideStationStorage"/>，通电保鲜）；
/// 3. 储存满时整齐堆叠在集液站同格或附近；
/// 4. 仅深度睡眠撇脂路径向便携泵提供床边流速加成（<see cref="BedsideStationFlowMult"/>）；醒着躺床边不加速。
/// 未关联床边集液站或未通电时，不触发自动排空。
/// </summary>
public static class PortablePumpBedDrainHelper
{
    public const string BedsideStationDefName = "MilkCum_BedsidePumpStation";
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
        var entries = wearer.GetBreastPoolEntries();
        if (entries != null && MilkCum.RJW.RJWBreastTypeProfile.AggregateGatherSpeedMult(entries) >= 1.15f)
            m *= UdderBedsideExtraMult;
        return m;
    }

    /// <summary>
    /// 可选软桥：由 PipeSystem 程序集启动时注册。
    /// 参数：(wearer, station, thing)；若已写入管网并销毁 thing 则返回 true。
    /// </summary>
    public static Func<Pawn, Thing, Thing, bool> TryRouteToPipeNet;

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

        // 1. 优先尝试并入集液站同格或相邻格的管网（VEF PipeSystem 可选模块）
        if (TryRouteToPipeNet != null && TryRouteToPipeNet(wearer, station, thing))
            return true;

        // 2. 收入集液站内置储存（通电保鲜）
        if (station.TryGetComp<Comp_BedsideStationStorage>()?.TryAccept(thing) == true)
            return true;

        // 3. 储存满：整齐堆叠在集液站同格，放不下则附近落地
        if (GenPlace.TryPlaceThing(thing, station.Position, station.Map, ThingPlaceMode.Direct))
            return true;
        return GenPlace.TryPlaceThing(thing, station.Position, station.Map, ThingPlaceMode.Near);
    }
}
