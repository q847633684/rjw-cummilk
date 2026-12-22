using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;

namespace MilkCum.Milk.Fluids;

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
            isLocked = worn.IsEffectivelyLocked(pawn);
            return true;
        }

        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(pawn);
        if (nano != null && nano.HasBuiltInCatheter)
        {
            valveOpen = nano.CatheterValveOpen;
            hangPos = nano.CatheterHangPos;
            sterileBag = nano.AttachedSterileBag;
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

    /// <summary>导尿管流路是否真正生效（已开阀、已挂袋、已设高低挂，且内置导尿管未被尿道开口隐藏）。</summary>
    public static bool IsFlowPathActive(Pawn pawn, out BagHangPosition hangPos)
    {
        hangPos = BagHangPosition.None;
        if (!TryGetActiveCatheter(pawn, out bool vOpen, out _, out Thing bag, out hangPos))
            return false;
        if (!vOpen || bag == null || hangPos == BagHangPosition.None)
            return false;
        if (GetWornCatheterComp(pawn) == null)
        {
            var nano = NanoBodysuitUtility.GetWornComp(pawn);
            if (nano != null && nano.OpenUrethra)
            {
                hangPos = BagHangPosition.None;
                return false;
            }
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
        var nano = NanoBodysuitUtility.GetWornComp(pawn);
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
        var nano = NanoBodysuitUtility.GetWornComp(pawn);
        if (nano != null && nano.HasBuiltInCatheter)
        {
            nano.SetCatheterHangPos(hang, byKeyholder);
            return true;
        }
        return false;
    }

    /// <summary>无菌袋可挂任意接口：导尿管 / 纳米衣内置泵与导管 / 便携泵。显示为挂在身上。</summary>
    public static bool TryAttachBag(Pawn pawn, Thing bag, bool byKeyholder, out string failReason)
    {
        failReason = null;
        if (bag?.TryGetComp<Comp_SterileBag>() == null)
        {
            failReason = "MilkCum.SterileBagNotBag".Translate();
            return false;
        }

        bool hasCath = TryGetActiveCatheter(pawn, out _, out bool locked, out Thing existing, out _);
        var nano = NanoBodysuitUtility.GetWornComp(pawn);
        bool hasPump = Comp_PortableBreastPump.GetWornBreastPump(pawn) != null
            || Comp_PortableGenitalPumpBase.GetWornGenitalPump(pawn, lockedOnly: false) != null
            || (nano != null && nano.BodyForm != NanoBodyForm.None);
        if (!hasCath && !hasPump)
        {
            failReason = "MilkCum.SterileBagNeedCatheter".Translate();
            return false;
        }
        if (hasCath && !byKeyholder && locked)
        {
            failReason = "MilkCum.SterileBagLocked".Translate();
            return false;
        }
        if (existing != null || (nano != null && nano.AttachedSterileBag != null))
        {
            failReason = "MilkCum.SterileBagAlreadyAttached".Translate();
            return false;
        }

        bool attached = false;
        var worn = GetWornCatheterComp(pawn);
        if (worn != null)
            attached = worn.AttachBag(bag);
        else if (nano != null)
            attached = nano.AttachSterileBag(bag);
        else
        {
            // 仅便携泵：挂到身上 = 放入背包并由 PumpExternalConnection 识别为挂袋
            if (bag.Spawned) bag.DeSpawn();
            if (pawn.inventory != null && pawn.inventory.innerContainer.TryAdd(bag, false))
                attached = true;
        }
        if (attached)
        {
            CatheterLinkUtility.NotifyManualBagAttach(pawn);
            return true;
        }
        failReason = "MilkCum.SterileBagNeedCatheter".Translate();
        return false;
    }

    public static Thing TryDetachBag(Pawn pawn, bool byKeyholder)
    {
        if (!TryGetActiveCatheter(pawn, out _, out bool locked, out _, out _))
            return null;
        if (!byKeyholder && locked) return null;
        var worn = GetWornCatheterComp(pawn);
        if (worn != null) return worn.DetachBag();
        var nano = NanoBodysuitUtility.GetWornComp(pawn);
        if (nano != null && nano.HasBuiltInCatheter) return nano.DetachSterileBag();
        return null;
    }
}
