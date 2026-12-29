using RimWorld;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Fluids;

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

        // 导尿管挂袋：流路未被尿道开口隐藏且已挂袋时锁定该袋（高挂时不往袋里硬塞；已满/产主不匹配也不串流到背包备用袋）
        if (!CatheterUtility.IsBuiltInHiddenByOpenUrethra(wearer)
            && CatheterUtility.TryGetActiveCatheter(wearer, out _, out _, out Thing bag, out _)
            && bag?.TryGetComp<Comp_SterileBag>() != null)
        {
            if (CatheterUtility.IsFlowPathActive(wearer, out var activeHang) && activeHang == BagHangPosition.HighInfuse)
                return PumpExternalConnection.None;
            bagOrStation = bag;
            return PumpExternalConnection.SterileBag;
        }

        // 背包备用袋只在实际穿着独立泵时算外接；没挂、没穿泵时不要当成已接无菌袋。
        if (HasStandalonePumpForBag(wearer))
        {
            Thing invBag = FindSterileBagInInventory(wearer);
            if (invBag != null)
            {
                bagOrStation = invBag;
                return PumpExternalConnection.SterileBag;
            }
        }

        return PumpExternalConnection.None;
    }

    public static bool IsConnectedBagBlocked(Pawn wearer, Pawn source, out float room)
    {
        room = float.PositiveInfinity;
        if (Resolve(wearer, out Thing target, out _) != PumpExternalConnection.SterileBag)
            return false;
        Comp_SterileBag bag = target?.TryGetComp<Comp_SterileBag>();
        if (bag == null) return false;
        room = Mathf.Max(0f, bag.Capacity - bag.Amount);
        return !FluidProducerUtility.IsValidProducer(source)
            || (!bag.IsEmpty && !bag.MatchesProducer(source))
            || bag.IsFull || room <= 0.0001f;
    }

    public static string Label(PumpExternalConnection state) => state switch
    {
        PumpExternalConnection.Interconnect => "BodyFluid.PumpExtInterconnect".Translate(),
        PumpExternalConnection.BedsideStation => "BodyFluid.PumpExtBedside".Translate(),
        PumpExternalConnection.SterileBag => "BodyFluid.PumpExtSterileBag".Translate(),
        _ => "BodyFluid.PumpExtNone".Translate(),
    };

    static bool HasStandalonePumpForBag(Pawn wearer)
    {
        if (Comp_PortableBreastPump.GetWornBreastPump(wearer) is Apparel bp
            && !NanoBodysuitUtility.IsNanoSuit(bp))
            return true;
        Apparel gp = Comp_PortableGenitalPumpBase.GetWornGenitalPump(wearer, lockedOnly: false);
        return gp != null && !NanoBodysuitUtility.IsNanoSuit(gp);
    }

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
                if (CatheterUtility.IsBuiltInHiddenByOpenUrethra(wearer) || CatheterUtility.IsBuiltInHiddenByOpenUrethra(partner))
                    return false;
                float left = amount;
                if (partner != null)
                {
                    bool onSameLatexBed = CatheterLinkUtility.BothOnLatexBed(wearer, partner);
                    Pawn fluidSrc = source ?? wearer;
                    if (onSameLatexBed)
                    {
                        if (kind == InfusedFluidKind.Milk && partner.needs?.food != null && partner.needs.food.CurLevelPercentage < 0.85f)
                        {
                            float milkNut = FluidInfusionUtility.GetNutritionPerBottle(InfusedFluidKind.Milk, fluidSrc);
                            if (milkNut > 0.001f)
                            {
                                float bottles = left / PortablePumpBedDrainHelper.FluidPerBottledItem;
                                float availNut = bottles * milkNut;
                                float needNut = partner.needs.food.MaxLevel * 0.85f - partner.needs.food.CurLevel;
                                float fed = Mathf.Min(availNut, Mathf.Max(0f, needNut));
                                if (fed > 0f)
                                {
                                    partner.needs.food.CurLevel += fed;
                                    float usedBottled = (fed / milkNut) * PortablePumpBedDrainHelper.FluidPerBottledItem;
                                    left = Mathf.Max(0f, left - usedBottled);
                                }
                            }
                        }
                        if ((kind == InfusedFluidKind.Cum || kind == InfusedFluidKind.GirlCum) && left > 0.0001f)
                        {
                            bool hasVag = false;
                            try { hasVag = rjw.Genital_Helper.has_vagina(partner); } catch { }
                            if (hasVag)
                                RouteBottledIntoChamber(partner, FluidInfusionChamber.Womb, kind, fluidSrc, ref left);
                        }
                    }
                    if (left > 0.0001f)
                        RouteBottledIntoChamber(partner, FluidInfusionChamber.Bladder, kind, fluidSrc, ref left);
                    if (onSameLatexBed && left > 0.0001f)
                    {
                        if (kind == InfusedFluidKind.LivingLatex)
                        {
                            bool hasVag = false;
                            try { hasVag = rjw.Genital_Helper.has_vagina(partner); } catch { }
                            if (hasVag)
                                RouteBottledIntoChamber(partner, FluidInfusionChamber.Womb, kind, fluidSrc, ref left);
                        }
                        if (left > 0.0001f)
                            RouteBottledIntoChamber(partner, FluidInfusionChamber.Anus, kind, fluidSrc, ref left);
                    }
                }
                if (left > 0.0001f)
                    left -= CatheterLinkUtility.TryStoreOverflowExternal(wearer, partner, kind, left, source);
                if (left <= 0.0001f)
                {
                    if (bottledFallback != null && !bottledFallback.Destroyed) bottledFallback.Destroy();
                    return true;
                }
                // 对方腔体已满且无处可存：暂停送入，不停泵、不漏地
                unrouted = left;
                return true;
            }
            case PumpExternalConnection.BedsideStation:
                if (bottledFallback != null && PortablePumpBedDrainHelper.TryRouteFromBed(wearer, bottledFallback))
                    return true;
                if (bottledFallback == null && target != null)
                {
                    float accepted = PortablePumpBedDrainHelper.TryAcceptFluid(target, kind, amount, source);
                    unrouted = Mathf.Max(0f, amount - accepted);
                    return true;
                }
                return false;
            case PumpExternalConnection.SterileBag:
            {
                Comp_SterileBag bag = target?.TryGetComp<Comp_SterileBag>();
                if (bag == null) return false;
                if (bag.IsFull || (!bag.IsEmpty && bag.SourceProducer != null && bag.SourceProducer != source))
                {
                    // 挂袋已满或装着其他产主液体：暂停送入，不误判漏地
                    unrouted = amount;
                    return true;
                }
                // 同产主允许多液种混装
                float stored = bag.Add(kind, amount, source);
                if (stored <= 0f)
                {
                    unrouted = amount;
                    return true;
                }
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

    static void RouteBottledIntoChamber(Pawn partner, FluidInfusionChamber chamber, InfusedFluidKind kind, Pawn source, ref float leftBottled)
    {
        if (partner == null || leftBottled <= 0.0001f) return;
        float wantFrac = FluidInfusionUtility.BottledAmountToChamberFraction(partner, chamber, kind, leftBottled);
        if (wantFrac <= 0.0001f) return;
        float addedFrac = FluidInfusionUtility.AddFluid(partner, chamber, kind, wantFrac, source);
        if (addedFrac <= 0.0001f) return;
        float usedRatio = Mathf.Clamp01(addedFrac / wantFrac);
        leftBottled = Mathf.Max(0f, leftBottled * (1f - usedRatio));
    }
}
