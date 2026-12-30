using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Fluids;

/// <summary>统一导尿管入口：独立装备优先，否则纳米衣内置阀门。</summary>
public static class CatheterUtility
{
    public static bool TryGetActiveCatheter(
        Pawn pawn,
        out bool valveOpen,
        out bool isLocked,
        out Thing sterileBag,
        out BagHangPosition hangPos)
    {
        valveOpen = false;
        isLocked = false;
        sterileBag = null;
        hangPos = BagHangPosition.None;
        if (pawn == null) return false;

        Comp_Catheter worn = GetWornCatheterComp(pawn);
        if (worn != null)
        {
            valveOpen = worn.ValveOpen;
            hangPos = worn.HangPos;
            sterileBag = worn.AttachedBag;
            if (sterileBag != null && sterileBag.Destroyed)
                sterileBag = null;
            isLocked = worn.IsEffectivelyLocked(pawn);
            return true;
        }

        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornCompForPart(pawn, NanoBodysuitQueryPart.Bladder);
        if (nano != null && nano.HasBuiltInCatheter)
        {
            valveOpen = nano.CatheterValveOpen;
            hangPos = nano.CatheterHangPos;
            sterileBag = nano.AttachedSterileBag;
            if (sterileBag != null && sterileBag.Destroyed)
                sterileBag = null;
            isLocked = nano.IsCatheterControlLocked;
            return true;
        }

        return false;
    }

    public static Comp_Catheter GetWornCatheterComp(Pawn pawn)
    {
        if (pawn?.apparel?.WornApparel == null) return null;
        for (int i = 0; i < pawn.apparel.WornApparel.Count; i++)
        {
            Apparel ap = pawn.apparel.WornApparel[i];
            var c = ap?.TryGetComp<Comp_Catheter>();
            if (c != null) return c;
        }
        return null;
    }

    /// <summary>无独立导尿管时，活体衣内置导尿管是否因尿道开口打开而被隐藏停用。</summary>
    public static bool IsBuiltInHiddenByOpenUrethra(Pawn pawn)
    {
        if (pawn == null || GetWornCatheterComp(pawn) != null) return false;
        var nano = NanoBodysuitUtility.GetWornCompForPart(pawn, NanoBodysuitQueryPart.Bladder);
        return nano != null && nano.OpenUrethra;
    }

    /// <summary>把无菌袋安全移入穿戴者背包（先离地、再从其他持有人容器中移除，避免实物与引用分离）。</summary>
    public static bool MoveBagToWearerInventory(Pawn wearer, Thing bag, bool dropNearIfFull = false)
    {
        if (wearer == null || bag == null || bag.Destroyed) return false;
        ThingOwner inv = wearer.inventory?.innerContainer;
        if (inv != null && inv.Contains(bag)) return true;
        if (bag.Spawned) bag.DeSpawn();
        else if (bag.holdingOwner != null && bag.holdingOwner != inv)
            bag.holdingOwner.Remove(bag);
        if (inv != null && bag.holdingOwner == null && inv.TryAdd(bag, false)) return true;
        if (bag.holdingOwner != null) return inv != null && inv.Contains(bag);
        if (dropNearIfFull && wearer.MapHeld != null)
            return GenPlace.TryPlaceThing(bag, wearer.PositionHeld, wearer.MapHeld, ThingPlaceMode.Near);
        return false;
    }

    /// <summary>导尿管流路是否真正生效（已开阀、已挂袋、已设高低挂，且内置导尿管未被尿道开口隐藏）。</summary>
    public static bool IsFlowPathActive(Pawn pawn, out BagHangPosition hangPos)
    {
        hangPos = BagHangPosition.None;
        if (!TryGetActiveCatheter(pawn, out bool vOpen, out _, out Thing bag, out hangPos))
            return false;
        if (!vOpen || bag == null || bag.Destroyed || hangPos == BagHangPosition.None)
            return false;
        if (IsBuiltInHiddenByOpenUrethra(pawn)
            || FluidInfusionUtility.FindPart(pawn, FluidInfusionChamber.Bladder) == null)
        {
            hangPos = BagHangPosition.None;
            return false;
        }
        return true;
    }

    /// <summary>佩戴者本人是否可拨阀/换袋/改挂法。</summary>
    public static bool WearerCanOperate(Pawn pawn)
    {
        if (!TryGetActiveCatheter(pawn, out _, out bool locked, out _, out _))
            return false;
        return !locked;
    }

    public static bool TrySetValve(Pawn pawn, bool open, bool byKeyholder)
    {
        if (!byKeyholder && !WearerCanOperate(pawn)) return false;
        var worn = GetWornCatheterComp(pawn);
        if (worn != null)
        {
            worn.SetValveOpen(open);
            return true;
        }
        var nano = NanoBodysuitUtility.GetWornCompForPart(pawn, NanoBodysuitQueryPart.Bladder);
        if (nano != null && nano.HasBuiltInCatheter)
        {
            nano.SetCatheterValveOpen(open, byKeyholder);
            return true;
        }
        return false;
    }

    public static bool TrySetHang(Pawn pawn, BagHangPosition hang, bool byKeyholder)
    {
        if (!byKeyholder && !WearerCanOperate(pawn)) return false;
        var worn = GetWornCatheterComp(pawn);
        if (worn != null)
        {
            worn.SetHangPos(hang);
            return true;
        }
        var nano = NanoBodysuitUtility.GetWornCompForPart(pawn, NanoBodysuitQueryPart.Bladder);
        if (nano != null && nano.HasBuiltInCatheter)
        {
            nano.SetCatheterHangPos(hang, byKeyholder);
            return true;
        }
        if (GameComponent_AnalSterileBag.HasInterface(pawn))
            return GameComponent_AnalSterileBag.SetHang(pawn, hang);
        return false;
    }

    /// <summary>无菌袋可挂任意接口：导尿管 / 纳米衣内置泵与导管 / 便携泵。显示为挂在身上。</summary>
    public static bool TryAttachBag(Pawn pawn, Thing bag, bool byKeyholder, out string failReason, bool notifyManual = true)
    {
        failReason = null;
        if (bag == null || bag.Destroyed || bag.TryGetComp<Comp_SterileBag>() == null)
        {
            failReason = "BodyFluid.SterileBagNotBag".Translate();
            return false;
        }

        var nano = NanoBodysuitUtility.GetWornCompForPart(pawn, NanoBodysuitQueryPart.Bladder);
        bool hasUrinary = GetWornCatheterComp(pawn) != null
            || nano?.HasBuiltInCatheter == true;
        TryGetActiveCatheter(pawn, out _, out bool locked, out Thing existing, out _);
        bool hasPump = Comp_PortableBreastPump.GetWornBreastPump(pawn) != null
            || Comp_PortableGenitalPumpBase.GetWornGenitalPump(pawn, lockedOnly: false) != null
            || (nano != null && nano.IsBodyLayerActive);
        bool hasAnalPort = GameComponent_AnalSterileBag.HasInterface(pawn);
        if (!hasUrinary && !hasPump && !hasAnalPort)
        {
            failReason = "BodyFluid.SterileBagNeedCatheter".Translate();
            return false;
        }
        if (hasUrinary && !hasPump && !hasAnalPort
            && !BodyFluid.Lactation.BodyPortResolver.IsPortPhysicallyPresent(pawn, BodyFluid.Data.UnifiedBodyPort.Urethra))
        {
            failReason = "BodyFluid.UrethraLocked".Translate();
            return false;
        }
        if (hasUrinary && !byKeyholder && locked)
        {
            failReason = "BodyFluid.SterileBagLocked".Translate();
            return false;
        }
        if ((existing != null && !existing.Destroyed)
            || (nano != null && nano.AttachedSterileBag != null && !nano.AttachedSterileBag.Destroyed)
            || (hasAnalPort && GameComponent_AnalSterileBag.TryGetPort(pawn, out Thing ab, out _) && ab != null && !ab.Destroyed))
        {
            failReason = "BodyFluid.SterileBagAlreadyAttached".Translate();
            return false;
        }

        bool attached = false;
        var worn = GetWornCatheterComp(pawn);
        if (worn != null)
            attached = worn.AttachBag(bag);
        else if (nano != null && nano.HasBuiltInCatheter)
            attached = nano.AttachSterileBag(bag);
        else if (hasAnalPort && !hasUrinary && !hasPump)
            attached = GameComponent_AnalSterileBag.Attach(pawn, bag);
        else
        {
            // 仅便携泵：挂到身上 = 移入穿戴者背包并由 PumpExternalConnection 识别为挂袋
            attached = MoveBagToWearerInventory(pawn, bag);
        }
        if (attached)
        {
            if (notifyManual)
                CatheterLinkUtility.NotifyManualBagAttach(pawn);
            return true;
        }
        failReason = "BodyFluid.SterileBagNeedCatheter".Translate();
        return false;
    }

    public static Thing TryDetachBag(Pawn pawn, bool byKeyholder)
    {
        if (!TryGetActiveCatheter(pawn, out _, out bool locked, out _, out _))
            return null;
        if (!byKeyholder && locked) return null;
        var worn = GetWornCatheterComp(pawn);
        if (worn != null) return worn.DetachBag();
        var nano = NanoBodysuitUtility.GetWornCompForPart(pawn, NanoBodysuitQueryPart.Bladder);
        if (nano != null && nano.HasBuiltInCatheter) return nano.DetachSterileBag();
        if (GameComponent_AnalSterileBag.HasInterface(pawn)) return GameComponent_AnalSterileBag.Detach(pawn);
        return null;
    }
}
