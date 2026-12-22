using System;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using MilkCum.Milk.Jobs;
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
        if (actor == null || target == null || actor == target) return false;
        return IsRemote(actor, target, part) || HasAnyMatchingHolokey(actor, target);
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
            Messages.Message((locked ? "MilkCum.FluidAccessLockedNeedKeyholder" : "MilkCum.NanoUnreachable").Translate(), target, MessageTypeDefOf.RejectInput, false);
            return false;
        }

        if (locked && !IsAuthorizedKeyholder(actor, target, part))
        {
            Messages.Message("MilkCum.FluidAccessLockedNeedKeyholder".Translate(), target, MessageTypeDefOf.RejectInput, false);
            return false;
        }

        if (actor == target)
        {
            if (locked) return false;
            action();
            return true;
        }
        if (IsRemote(actor, target, part))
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
