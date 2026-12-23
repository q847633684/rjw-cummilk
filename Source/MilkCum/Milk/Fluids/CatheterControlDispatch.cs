using System;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using MilkCum.Milk.Jobs;
using MilkCum.RJW;
using RimWorld;
using Verse;

namespace MilkCum.Milk.Fluids;

/// <summary>
/// 弹窗/底栏/右键共用：严格按显式传入的 actor 校验；可远程则立即生效，否则派持钥人走近 1.5 秒后再改。
/// </summary>
public static class CatheterControlDispatch
{
    public static bool IsAuthorizedKeyholder(Pawn actor, Pawn target, AccessGatePart part = AccessGatePart.None)
    {
        if (actor == null || target == null) return false;
        if (actor == target) return HoldsPhysicalKeyForLockedGear(actor, target, part);
        return IsRemote(actor, target, part) || HasAnyMatchingHolokey(actor, target);
    }

    /// <summary>本人持匹配实体全息钥。脑内神经钥匙不算，总锁仍需双人神经解绑。按部位或活体衣那一把锁匹配。</summary>
    public static bool HoldsPhysicalKeyForLockedGear(Pawn actor, Pawn target, AccessGatePart part = AccessGatePart.None)
    {
        if (actor == null || target == null) return false;
        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(target);
        if (nano?.Suit != null && AccessGate.IsGearLocked(nano.Suit))
            return RjwBondageHelper.HasMatchingPhysicalHolokey(actor, nano.Suit);
        if (target.apparel?.WornApparel == null) return false;
        var worn = target.apparel.WornApparel;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            if (ap == null || !AccessGate.IsGearLocked(ap)) continue;
            if (part != AccessGatePart.None && !AccessGate.GearBelongsToPart(ap, part)) continue;
            if (RjwBondageHelper.HasMatchingPhysicalHolokey(actor, ap))
                return true;
        }
        if (part == AccessGatePart.None || part == AccessGatePart.Urethra)
        {
            var cath = CatheterUtility.GetWornCatheterComp(target);
            if (cath?.Apparel != null && AccessGate.IsGearLocked(cath.Apparel)
                && RjwBondageHelper.HasMatchingPhysicalHolokey(actor, cath.Apparel))
                return true;
        }
        return false;
    }

    static bool HasAnyMatchingHolokey(Pawn actor, Pawn target)
    {
        if (actor == null || target?.apparel?.WornApparel == null) return false;
        var worn = target.apparel.WornApparel;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            if (ap == null) continue;
            if (AccessGate.HoldsLockedGearKey(actor, ap))
                return true;
        }
        var cath = CatheterUtility.GetWornCatheterComp(target);
        if (AccessGate.HoldsLockedGearKey(actor, cath?.Apparel))
            return true;
        return false;
    }

    /// <summary>远程 = 非本人且产主可远程操控（或互绑完全乳胶化部位）。本人操作自己不算远程。</summary>
    public static bool IsRemote(Pawn actor, Pawn target, AccessGatePart part = AccessGatePart.None)
    {
        if (actor == null || target == null || actor == target) return false;
        if (LatexAssimilationSystem.CanProducerRemoteControl(actor, target))
            return true;
        if (part == AccessGatePart.None) return false;
        if (!LatexDualResonanceHelper.TryGetMutualPartner(target, out Pawn partner, out _, out _) || partner != actor)
            return false;
        return FluidInfusionUtility.IsPartFullyAssimilated(target, part);
    }

    /// <summary>导尿管控制是否上锁。</summary>
    public static bool IsCatheterLocked(Pawn target)
        => CatheterUtility.TryGetActiveCatheter(target, out _, out bool cathLocked, out _, out _) && cathLocked;

    /// <summary>
    /// 严格按传入的 actor 执行控制：成功排队或立即执行返回 true；无权限或不可达则提示并返回 false。
    /// </summary>
    public static bool TryApply(Pawn actor, Pawn target, Action action, bool requireKeyholderIfLocked = true, bool? controlLocked = null, AccessGatePart part = AccessGatePart.None)
    {
        if (target == null || action == null) return false;
        bool locked = requireKeyholderIfLocked && (controlLocked ?? IsCatheterLocked(target));
        if (actor == null)
        {
            if (!locked)
            {
                action();
                return true;
            }
            Messages.Message("MilkCum.FluidAccessLockedNeedKeyholder".Translate(), target, MessageTypeDefOf.RejectInput, false);
            return false;
        }

        if (locked && !IsAuthorizedKeyholder(actor, target, part))
        {
            Messages.Message("MilkCum.FluidAccessLockedNeedKeyholder".Translate(), target, MessageTypeDefOf.RejectInput, false);
            return false;
        }

        if (actor == target)
        {
            action();
            return true;
        }
        if (!locked || IsRemote(actor, target, part))
        {
            action();
            return true;
        }
        if (!JobDriver_KeyholderAdjustGear.QueueAction(actor, target, action))
        {
            Messages.Message("MilkCum.NanoUnreachable".Translate(), target, MessageTypeDefOf.RejectInput, false);
            return false;
        }
        Messages.Message("MilkCum.FluidAccessQueuedKeyholder".Translate(actor.LabelShort), target, MessageTypeDefOf.NeutralEvent, false);
        return true;
    }

    public static bool TryApplyPartControl(Pawn actor, Pawn target, bool controlLocked, Action action, AccessGatePart part = AccessGatePart.None)
        => TryApply(actor, target, action, requireKeyholderIfLocked: true, controlLocked: controlLocked, part: part);
}
