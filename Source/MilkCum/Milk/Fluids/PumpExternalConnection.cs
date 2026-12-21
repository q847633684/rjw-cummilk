using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using Verse;

namespace MilkCum.Milk.Fluids;

/// <summary>便携泵/纳米衣泵外接四态：互联-导管 &gt; 床边站 &gt; 集液袋 &gt; 未接入。</summary>
public enum PumpExternalConnection : byte
{
    None = 0,
    SterileBag = 1,
    BedsideStation = 2,
    Interconnect = 3,
}

public static class PumpExternalConnectionUtility
{
    public static PumpExternalConnection Resolve(Pawn wearer, out Thing bagOrStation, out Pawn linkPartner)
    {
        bagOrStation = null;
        linkPartner = null;
        if (wearer == null) return PumpExternalConnection.None;

        // 最高优先：互绑导尿管对连通道
        if (CatheterLinkUtility.TryGetActiveLink(wearer, out Pawn partner) && partner != null)
        {
            linkPartner = partner;
            return PumpExternalConnection.Interconnect;
        }

        // 床边集液站
        Thing station = PortablePumpBedDrainHelper.GetActiveBedsideStation(wearer);
        if (station != null)
        {
            bagOrStation = station;
            return PumpExternalConnection.BedsideStation;
        }

        // 导尿管挂袋或背包/穿戴无菌袋
        if (CatheterUtility.TryGetActiveCatheter(wearer, out _, out _, out Thing bag, out _)
            && bag?.TryGetComp<Comp_SterileBag>() != null
            && !bag.TryGetComp<Comp_SterileBag>().IsFull)
        {
            bagOrStation = bag;
            return PumpExternalConnection.SterileBag;
        }

        Thing invBag = FindSterileBagInInventory(wearer);
        if (invBag != null)
        {
            bagOrStation = invBag;
            return PumpExternalConnection.SterileBag;
        }

        return PumpExternalConnection.None;
    }

    public static string Label(PumpExternalConnection state) => state switch
    {
        PumpExternalConnection.Interconnect => "MilkCum.PumpExtInterconnect".Translate(),
        PumpExternalConnection.BedsideStation => "MilkCum.PumpExtBedside".Translate(),
        PumpExternalConnection.SterileBag => "MilkCum.PumpExtSterileBag".Translate(),
        _ => "MilkCum.PumpExtNone".Translate(),
    };

    public static Thing FindSterileBagInInventory(Pawn pawn)
    {
        if (pawn?.inventory?.innerContainer == null) return null;
        Thing best = null;
        float bestFill = 2f;
        foreach (Thing t in pawn.inventory.innerContainer)
        {
            Comp_SterileBag bag = t?.TryGetComp<Comp_SterileBag>();
            if (bag == null || bag.IsFull) continue;
            if (bag.Fill01 < bestFill)
            {
                bestFill = bag.Fill01;
                best = t;
            }
        }
        return best;
    }

    /// <summary>
    /// 将泵产出的一份液体按外接优先级路由。返回 true 表示已处理（含对连通道吸收、入袋、入站）；
    /// false 表示未接入，调用方应走浸湿/漏地。
    /// </summary>
    public static bool TryRouteFluid(Pawn wearer, InfusedFluidKind kind, float amount, Pawn source, Thing bottledFallback = null)
        => TryRouteFluid(wearer, kind, amount, source, bottledFallback, out _);

    /// <summary>
    /// 将泵产出的一份液体按外接优先级路由。返回 true 表示已处理（含对连通道吸收、入袋、入站、对连暂停）；
    /// false 表示未接入，调用方应走浸湿/漏地。unrouted 为未送出的量：&gt;0 时 bottledFallback 未被销毁，
    /// 调用方应把 unrouted 折回泵的出瓶缓冲，不能漏地也不能销毁瓶子。
    /// </summary>
    public static bool TryRouteFluid(Pawn wearer, InfusedFluidKind kind, float amount, Pawn source, Thing bottledFallback, out float unrouted)
    {
        unrouted = 0f;
        if (wearer == null || kind == InfusedFluidKind.None || amount <= 0f) return false;

        PumpExternalConnection state = Resolve(wearer, out Thing target, out Pawn partner);
        switch (state)
        {
            case PumpExternalConnection.Interconnect:
            {
                float added = partner == null ? 0f
                    : FluidInfusionUtility.AddFluid(partner, FluidInfusionChamber.Bladder, kind, amount, source);
                float left = amount - added;
                if (left > 0.0001f)
                    left -= CatheterLinkUtility.TryStoreOverflowExternal(wearer, partner, kind, left, source);
                if (left <= 0.0001f)
                {
                    if (bottledFallback != null && !bottledFallback.Destroyed) bottledFallback.Destroy();
                    return true;
                }
                // 对方膀胱已满且无处可存：暂停送入，不停泵、不漏地
                unrouted = left;
                return true;
            }
            case PumpExternalConnection.BedsideStation:
                if (bottledFallback != null && PortablePumpBedDrainHelper.TryRouteFromBed(wearer, bottledFallback))
                    return true;
                // 无瓶时尽量入站失败则继续
                return false;
            case PumpExternalConnection.SterileBag:
            {
                Comp_SterileBag bag = target?.TryGetComp<Comp_SterileBag>();
                if (bag == null) return false;
                // 不同种液体不混装：袋子装不下这份时不视为已处理，交给后续床边站/落地逻辑
                if (!bag.IsEmpty && bag.FluidKind != kind) return false;
                float stored = bag.Add(kind, amount, source);
                if (stored <= 0f) return false;
                if (stored >= amount - 0.0001f)
                {
                    if (bottledFallback != null && !bottledFallback.Destroyed) bottledFallback.Destroy();
                    return true;
                }
                // 只装下一部分：已装入部分保留，剩余折回缓冲
                unrouted = amount - stored;
                return true;
            }
            default:
                return false;
        }
    }
}
