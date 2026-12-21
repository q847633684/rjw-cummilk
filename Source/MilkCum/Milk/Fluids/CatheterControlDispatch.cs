using System;
using System.Collections.Generic;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using MilkCum.Milk.Jobs;
using MilkCum.RJW;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.Fluids;

/// <summary>
/// 弹窗/底栏/右键共用：可远程则立即生效，否则派持钥人走近 1.5 秒后再改。
/// </summary>
public static class CatheterControlDispatch
{
    public static Pawn FindActorFor(Pawn target) => FindActorFor(target, false);

    /// <summary>选操作者。控制已上锁时穿戴者本人不能操作，只能由持钥人/可远程产主操作。</summary>
    public static Pawn FindActorFor(Pawn target, bool locked, AccessGatePart part = AccessGatePart.None)
    {
        if (target == null) return null;

        // 1) 当前选中的玩家殖民者
        try
        {
            Pawn sel = null;
            if (Find.Selector?.SingleSelectedThing is Pawn s && s.Spawned && s.IsColonistPlayerControlled)
                sel = s;
            else
            {
                var list = Find.Selector?.SelectedPawns;
                if (list != null)
                {
                    for (int i = 0; i < list.Count; i++)
                    {
                        Pawn p = list[i];
                        if (p != null && p.Spawned && p.IsColonistPlayerControlled) { sel = p; break; }
                    }
                }
            }
            if (sel != null)
            {
                if (sel == target)
                {
                    if (!locked) return sel;
                }
                else if (!locked || IsAuthorizedKeyholder(sel, target))
                    return sel;
            }
        }
        catch { }

        // 2) 可远程控制的产主
        try
        {
            if (target.Map?.mapPawns?.FreeColonistsSpawned != null)
            {
                var cols = target.Map.mapPawns.FreeColonistsSpawned;
                for (int i = 0; i < cols.Count; i++)
                {
                    Pawn p = cols[i];
                    if (p == null || p == target) continue;
                    if (IsRemote(p, target, part))
                        return p;
                }
                // 3) 持匹配 Holokey 且能走到的殖民者
                for (int i = 0; i < cols.Count; i++)
                {
                    Pawn p = cols[i];
                    if (p == null || p == target || !p.Spawned) continue;
                    if (!HasAnyMatchingHolokey(p, target)) continue;
                    if (p.CanReach(target, PathEndMode.Touch, Danger.Some))
                        return p;
                }
            }
        }
        catch { }

        // 4) 目标本人（仅未上锁自控时）
        if (!locked && target.IsColonistPlayerControlled)
            return target;
        return null;
    }

    public static bool IsAuthorizedKeyholder(Pawn actor, Pawn target)
    {
        if (actor == null || target == null || actor == target) return false;
        return LatexAssimilationSystem.CanProducerRemoteControl(actor, target) || HasAnyMatchingHolokey(actor, target);
    }

    static bool HasAnyMatchingHolokey(Pawn actor, Pawn target)
    {
        if (actor == null || target?.apparel?.WornApparel == null) return false;
        var worn = target.apparel.WornApparel;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            if (ap == null) continue;
            if (!Comp_LockableApparel.IsLockedApparel(ap)) continue;
            if (RjwBondageHelper.HasMatchingHolokey(actor, ap))
                return true;
        }
        // 独立导尿管锁
        var cath = CatheterUtility.GetWornCatheterComp(target);
        if (cath?.Apparel != null && Comp_LockableApparel.IsLockedApparel(cath.Apparel)
            && RjwBondageHelper.HasMatchingHolokey(actor, cath.Apparel))
            return true;
        return false;
    }

    /// <summary>远程 = 非本人且产主可远程操控。本人操作自己不算远程，由调用处按是否上锁决定能否自控。</summary>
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
    /// 成功排队或立即执行返回 true；无法到达或无授权持钥人则提示并返回 false。
    /// controlLocked 为 null 时按导尿管锁判断。
    /// </summary>
    public static bool TryApply(Pawn target, Action action, bool requireKeyholderIfLocked = true, bool? controlLocked = null, AccessGatePart part = AccessGatePart.None)
    {
        if (target == null || action == null) return false;
        bool locked = requireKeyholderIfLocked && (controlLocked ?? IsCatheterLocked(target));
        Pawn actor = FindActorFor(target, locked, part);
        if (actor == null)
        {
            Messages.Message((locked ? "MilkCum.SterileBagLocked" : "MilkCum.NanoUnreachable").Translate(), target, MessageTypeDefOf.RejectInput, false);
            return false;
        }

        if (locked && !IsAuthorizedKeyholder(actor, target))
        {
            Messages.Message("MilkCum.SterileBagLocked".Translate(), target, MessageTypeDefOf.RejectInput, false);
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
        return true;
    }

    public static bool TryApplyPartControl(Pawn target, bool controlLocked, Action action, AccessGatePart part = AccessGatePart.None)
        => TryApply(target, action, requireKeyholderIfLocked: true, controlLocked: controlLocked, part: part);
}
