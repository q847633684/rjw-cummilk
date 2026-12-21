using System.Collections.Generic;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Fluids;
using MilkCum.RJW;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.Helpers;

/// <summary>
/// 统一三关权限入口：意愿 → 能力 → 由外到内清障（含部位钥）。
/// 吸奶 / 挤奶 / 开口 / 换设备 / 锁具控制应走这里；Holokey / IsLockedApparel 仍作底层事实。
/// </summary>
public enum AccessGateAction : byte
{
    Suckle = 0,
    HandMilk = 1,
    MachineMilk = 2,
    MilkOther = 3,
    ConsumeMilk = 4,
    ConsumeCum = 5,
    OpenPart = 6,
    ReplaceDevice = 7,
    LockControl = 8,
    ForcedDress = 9,
    Contact = 10,
    BreastCare = 11,
    TogglePump = 12,
}

public enum AccessGatePart : byte
{
    None = 0,
    Breasts = 1,
    Genitals = 2,
    Anus = 3,
    Urethra = 4,
    Head = 5,
}

/// <summary>临时清障会话：结束时倒序恢复（关开口 → 恢复旧设备 → 重锁）。</summary>
public sealed class AccessGateSession
{
    public Pawn Actor;
    public Pawn Target;
    public AccessGatePart Part;
    public readonly List<Apparel> Unlocked = new();
    public readonly List<(Apparel apparel, bool wasOn)> StoppedPumps = new();
    public bool OpenedBreasts;
    public bool OpenedGenitals;
    public bool OpenedAnus;
    public bool OpenedUrethra;
    public bool RemovedPlug;
    public bool ResumeBreastPump;
    public bool ResumeGenitalPump;
}

public static class AccessGate
{
    /// <summary>访客/盟友等外部人员：不可操作我方锁具；也不被我方 AI 自动强挤。</summary>
    public static bool IsVisitorOrAllyOperator(Pawn pawn)
    {
        if (pawn == null) return true;
        if (pawn.IsColonist) return false;
        if (pawn.IsPrisonerOfColony || pawn.IsSlaveOfColony) return false;
        if (pawn.IsColonyMech) return false;
        if (pawn.Faction != null && pawn.Faction.IsPlayer) return false;
        return true;
    }

    public static bool IsColonySubject(Pawn pawn)
        => pawn != null && (pawn.IsPrisonerOfColony || pawn.IsSlaveOfColony);

    /// <summary>对囚犯/奴隶动手时绕开白名单（方向：别人对他们操作）。只在第1关开头判断一次。</summary>
    public static bool BypassesWhitelist(Pawn target)
        => IsColonySubject(target);

    /// <summary>目标身上是否存在相关锁具（便携泵/纳米衣/导尿管/其他锁具）。有锁时持钥人独占白名单。</summary>
    public static bool HasRelevantLock(Pawn target)
    {
        if (target == null) return false;
        if (Comp_PortableBreastPump.GetWornBreastPump(target) is Apparel bp
            && bp.TryGetComp<Comp_PortableBreastPump>() is { IsLockedPump: true })
            return true;
        if (Comp_PortableGenitalPumpBase.GetWornGenitalPump(target, lockedOnly: true) != null)
            return true;
        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(target);
        if (nano != null && (nano.IsHololocked || nano.BreastsLocked || nano.GenitalsLocked || nano.AnusLocked || nano.UrethraLocked))
            return true;
        var wornCath = CatheterUtility.GetWornCatheterComp(target);
        if (wornCath?.parent is Apparel ca && Comp_LockableApparel.IsLockedApparel(ca))
            return true;
        if (target.apparel?.WornApparel == null) return false;
        for (int i = 0; i < target.apparel.WornApparel.Count; i++)
        {
            Apparel a = target.apparel.WornApparel[i];
            if (a != null && Comp_LockableApparel.IsLockedApparel(a))
                return true;
        }
        return false;
    }

    /// <summary>
    /// 第1关白名单有效性：囚犯/奴隶目标绕开；有相关锁时仅持钥人通过（其他人关闭，不删名单）；无锁时看名单事实。
    /// </summary>
    public static bool WhitelistOpenFor(Pawn actor, Pawn target, bool listed)
        => WhitelistOpenFor(actor, target, listed, AccessGatePart.None);

    /// <summary>白名单是否因该部位仍锁着而关闭。整衣主锁本身不算；部位解开后恢复原来的勾选。</summary>
    public static bool HasPartWhitelistLock(Pawn target, AccessGatePart part)
    {
        if (target == null) return false;
        if (part == AccessGatePart.Genitals)
            return PartAccessUtility.Get(target, BodyAccessPart.Genitals).Locked;
        if (part == AccessGatePart.Anus)
            return PartAccessUtility.Get(target, BodyAccessPart.Anus).Locked;
        if (part == AccessGatePart.Urethra)
            return PartAccessUtility.Get(target, BodyAccessPart.Urethra).Locked;
        // 乳房名单，以及未指定部位时，只看胸部自己的锁。
        return PartAccessUtility.Get(target, BodyAccessPart.Breasts).Locked;
    }

    public static bool WhitelistOpenFor(Pawn actor, Pawn target, bool listed, AccessGatePart part)
    {
        if (actor == null || target == null) return false;
        if (BypassesWhitelist(target)) return true;
        if (HasPartWhitelistLock(target, part))
            return IsKeyholderFor(actor, target);
        return listed;
    }

    public static bool IsKeyholderFor(Pawn actor, Pawn target)
    {
        if (actor == null || target == null) return false;
        if (LatexAssimilationSystem.CanProducerRemoteControl(actor, target)) return true;
        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(target);
        if (nano?.Suit != null && RjwBondageHelper.HasMatchingHolokey(actor, nano.Suit))
            return true;
        Apparel breastPump = Comp_PortableBreastPump.GetWornBreastPump(target);
        if (breastPump != null && RjwBondageHelper.HasMatchingHolokey(actor, breastPump))
            return true;
        Apparel genitalPump = Comp_PortableGenitalPumpBase.GetWornGenitalPump(target, lockedOnly: false);
        if (genitalPump != null && RjwBondageHelper.HasMatchingHolokey(actor, genitalPump))
            return true;
        var cathComp = CatheterUtility.GetWornCatheterComp(target);
        Apparel cathAp = cathComp?.parent as Apparel;
        if (cathAp != null && RjwBondageHelper.HasMatchingHolokey(actor, cathAp))
            return true;
        if (target.apparel?.WornApparel == null) return false;
        for (int i = 0; i < target.apparel.WornApparel.Count; i++)
        {
            Apparel a = target.apparel.WornApparel[i];
            if (a == null) continue;
            if (Comp_LockableApparel.IsLockedApparel(a) && RjwBondageHelper.HasMatchingHolokey(actor, a))
                return true;
        }
        return false;
    }

    /// <summary>三关总判定。failKey 为拒绝原因键（可不显示分层）。</summary>
    public static bool Can(AccessGateAction action, Pawn actor, Pawn target, out string failKey, AccessGatePart part = AccessGatePart.None)
    {
        failKey = null;
        if (actor == null || target == null)
        {
            failKey = "MilkCum.FailBreastChastityLocked";
            return false;
        }

        if (action == AccessGateAction.LockControl || action == AccessGateAction.OpenPart || action == AccessGateAction.ReplaceDevice)
        {
            if (IsVisitorOrAllyOperator(actor))
            {
                failKey = "MilkCum.SterileBagLocked";
                return false;
            }
        }

        if (!PassesWillingness(action, actor, target, out failKey))
            return false;
        if (!PassesCapability(action, actor, target, out failKey))
            return false;
        if (!PassesPhysical(action, actor, target, part, out failKey))
            return false;
        return true;
    }

    public static bool PassesWillingness(AccessGateAction action, Pawn actor, Pawn target, out string failKey)
    {
        failKey = null;
        var milk = target.CompMilkCumMilkable();
        var ms = milk?.MilkSettings;

        switch (action)
        {
            case AccessGateAction.Contact:
            case AccessGateAction.BreastCare:
            case AccessGateAction.TogglePump:
            case AccessGateAction.OpenPart:
            case AccessGateAction.ReplaceDevice:
            case AccessGateAction.LockControl:
                return true;

            case AccessGateAction.ForcedDress:
                // 强制穿戴：囚犯/奴隶绕开；否则目标相关白名单须全部允许（手挤+机挤，且吃制品名单若启用也要允许）
                if (BypassesWhitelist(target)) return true;
                if (milk == null) return true;
                bool dressHand = milk.allowedHandMilkers?.Contains(actor) == true;
                bool dressMach = milk.allowedMachineMilkers?.Contains(actor) == true;
                if (!(dressHand && dressMach))
                {
                    failKey = "MilkCum.FailNotOnMilkList";
                    return false;
                }
                // 吃制品名单：若名单已启用（非空）则也必须允许
                if (milk.allowedConsumers != null && milk.allowedConsumers.Count > 0
                    && !milk.allowedConsumers.Contains(actor))
                {
                    failKey = "MilkCum.FailNotOnMilkList";
                    return false;
                }
                return true;

            case AccessGateAction.Suckle:
                if (actor == target) return true;
                // 囚犯/奴隶目标只在此判断一次并绕开；有锁时仅持钥人，其他人关闭（不删名单）
                if (!WhitelistOpenFor(actor, target, MilkPermissionExtensions.IsAllowedSuckler(target, actor), AccessGatePart.Breasts))
                {
                    failKey = "MilkCum.FailNotOnMilkList";
                    return false;
                }
                return true;

            case AccessGateAction.HandMilk:
                if (actor == target)
                {
                    if (ms?.allowSelfHand != true)
                    {
                        failKey = "MilkCum.FailNotOnMilkList";
                        return false;
                    }
                    return true;
                }
                if (!WhitelistOpenFor(actor, target, MilkPermissionExtensions.IsAllowedHandMilker(target, actor), AccessGatePart.Breasts))
                {
                    failKey = "MilkCum.FailNotOnMilkList";
                    return false;
                }
                return true;

            case AccessGateAction.MachineMilk:
                if (actor == target)
                {
                    if (ms?.allowSelfMachine != true)
                    {
                        failKey = "MilkCum.FailNotOnMilkList";
                        return false;
                    }
                    return true;
                }
                if (!WhitelistOpenFor(actor, target, MilkPermissionExtensions.IsAllowedMachineMilker(target, actor), AccessGatePart.Breasts))
                {
                    failKey = "MilkCum.FailNotOnMilkList";
                    return false;
                }
                return true;

            case AccessGateAction.MilkOther:
                if (actor == target)
                {
                    failKey = "MilkCum.FailNotOnMilkList";
                    return false;
                }
                bool listedOther = MilkPermissionExtensions.IsAllowedHandMilker(target, actor)
                    || MilkPermissionExtensions.IsAllowedMachineMilker(target, actor);
                if (!WhitelistOpenFor(actor, target, listedOther, AccessGatePart.Breasts))
                {
                    failKey = "MilkCum.FailNotOnMilkList";
                    return false;
                }
                return true;

            case AccessGateAction.ConsumeMilk:
                bool listedMilk = milk?.allowedConsumers != null && milk.allowedConsumers.Contains(actor);
                if (!WhitelistOpenFor(actor, target, listedMilk, AccessGatePart.Breasts))
                {
                    failKey = "MilkCum.FailNotOnMilkList";
                    return false;
                }
                return true;

            case AccessGateAction.ConsumeCum:
                bool listedCum = (milk?.allowedCumConsumers != null && milk.allowedCumConsumers.Contains(actor))
                    || (milk?.allowedConsumers != null && milk.allowedConsumers.Contains(actor));
                if (!WhitelistOpenFor(actor, target, listedCum, AccessGatePart.Genitals))
                {
                    failKey = "MilkCum.FailNotOnMilkList";
                    return false;
                }
                return true;

            default:
                return true;
        }
    }

    public static bool PassesCapability(AccessGateAction action, Pawn actor, Pawn target, out string failKey)
    {
        failKey = null;
        // 吸奶不用手；同化远程也不跳过绑手检查（仅对手动类动作）
        // MilkOther 可能是机挤：绑手只拦手挤；机挤不要求手
        bool needsHands = action == AccessGateAction.HandMilk
            || action == AccessGateAction.BreastCare
            || action == AccessGateAction.ForcedDress
            || action == AccessGateAction.ReplaceDevice;
        if (!needsHands) return true;
        if (RjwBondageHelper.WearingArmbinder(actor))
        {
            failKey = "MilkCum.FailArmbinderHands";
            return false;
        }
        return true;
    }

    public static bool PassesPhysical(AccessGateAction action, Pawn actor, Pawn target, AccessGatePart part, out string failKey)
    {
        failKey = null;
        if (action == AccessGateAction.TogglePump)
        {
            // 泵开关仍要求匹配 Holokey；由调用方部位决定
            return true;
        }

        AccessGatePart usePart = part;
        if (usePart == AccessGatePart.None)
        {
            usePart = action switch
            {
                AccessGateAction.Suckle or AccessGateAction.HandMilk or AccessGateAction.MachineMilk
                    or AccessGateAction.MilkOther or AccessGateAction.BreastCare => AccessGatePart.Breasts,
                AccessGateAction.OpenPart => AccessGatePart.None,
                _ => AccessGatePart.None,
            };
        }

        if (usePart == AccessGatePart.Breasts || usePart == AccessGatePart.None && IsBreastAction(action))
            return CanReachBreasts(actor, target, out failKey);
        if (usePart == AccessGatePart.Genitals)
            return CanReachGenitals(actor, target, ignoreMasterLock: true, out failKey);
        if (usePart == AccessGatePart.Anus)
            return CanReachAnus(actor, target, ignoreMasterLock: true, out failKey);
        if (usePart == AccessGatePart.Urethra)
            return CanReachUrethra(actor, target, out failKey);

        // 开口/换设备/锁控：按部位钥；无部位则只拒绝访客（已在 Can 里）
        if (action == AccessGateAction.OpenPart || action == AccessGateAction.ReplaceDevice || action == AccessGateAction.LockControl)
            return CanControlPart(actor, target, usePart, out failKey);

        return true;
    }

    static bool IsBreastAction(AccessGateAction action)
        => action is AccessGateAction.Suckle or AccessGateAction.HandMilk or AccessGateAction.MachineMilk
            or AccessGateAction.MilkOther or AccessGateAction.BreastCare or AccessGateAction.Contact;

    /// <summary>胸部接触：部位锁无钥则不过；有钥或未锁则可继续（清障在 Prepare）。</summary>
    public static bool CanReachBreasts(Pawn actor, Pawn wearer, out string failKey)
    {
        failKey = null;
        if (actor == null || wearer == null)
        {
            failKey = "MilkCum.FailBreastChastityLocked";
            return false;
        }
        PartAccessState st = PartAccessUtility.Get(wearer, BodyAccessPart.Breasts);
        if (st.PhysicallyBlocked && !CanUnlockPart(actor, wearer, AccessGatePart.Breasts))
        {
            failKey = st.ReasonKey ?? "MilkCum.FailBreastChastityLocked";
            return false;
        }
        if (!NanoBodysuitUtility.CanQueryBreastAccess(wearer) && !CanUnlockPart(actor, wearer, AccessGatePart.Breasts))
        {
            failKey = "MilkCum.NanoSuitBodyLocked";
            return false;
        }
        if (!RjwBondageHelper.CanAccessBreasts(actor, wearer, out failKey))
            return false;
        if (!Comp_PortableBreastPump.CanActorStopPumpForAccess(wearer, actor))
        {
            failKey = "MilkCum.FailBreastChastityLocked";
            return false;
        }
        return true;
    }

    /// <summary>私处/后庭开口检查忽略整衣主锁；整衣脱卸与乳胶床真空释放仍走主锁。</summary>
    public static bool CanReachGenitals(Pawn actor, Pawn wearer, bool ignoreMasterLock, out string failKey)
    {
        failKey = null;
        if (actor == null || wearer == null)
        {
            failKey = "MilkCum.FailGenitalChastityLocked";
            return false;
        }
        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(wearer);
        if (nano != null && nano.BodyForm != NanoBodyForm.None)
        {
            bool partLocked = nano.GenitalsLocked && !nano.OpenGenitals;
            if (partLocked && !CanUnlockPart(actor, wearer, AccessGatePart.Genitals))
            {
                failKey = "MilkCum.FailGenitalChastityLocked";
                return false;
            }
            // 忽略主锁：即使 IsHololocked，只要部位未锁或持钥即可
            if (!ignoreMasterLock && nano.IsHololocked && !nano.OpenGenitals && !CanUnlockPart(actor, wearer, AccessGatePart.Genitals))
            {
                failKey = "MilkCum.NanoSuitBodyLocked";
                return false;
            }
        }
        else if (!NanoBodysuitUtility.CanQueryGenitalAccess(wearer)
                 && !CanUnlockPart(actor, wearer, AccessGatePart.Genitals))
        {
            failKey = "MilkCum.NanoSuitBodyLocked";
            return false;
        }
        if (RjwBondageHelper.WearingVaginaChastity(wearer)
            && !RjwBondageHelper.CanUnlockAllGenitalSeals(actor, wearer))
        {
            failKey = "MilkCum.FailGenitalChastityLocked";
            return false;
        }
        if (!Comp_PortableGenitalPumpBase.CanActorStopGenitalPumpForAccess(wearer, actor))
        {
            failKey = "MilkCum.FailGenitalChastityLocked";
            return false;
        }
        return true;
    }

    public static bool CanReachAnus(Pawn actor, Pawn wearer, bool ignoreMasterLock, out string failKey)
    {
        failKey = null;
        PartAccessState st = PartAccessUtility.Get(wearer, BodyAccessPart.Anus);
        if (st.PhysicallyBlocked && !CanUnlockPart(actor, wearer, AccessGatePart.Anus))
        {
            failKey = st.ReasonKey ?? "MilkCum.AnusBlocked";
            return false;
        }
        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(wearer);
        if (!ignoreMasterLock && nano != null && nano.IsHololocked && !nano.OpenAnus
            && !CanUnlockPart(actor, wearer, AccessGatePart.Anus))
        {
            failKey = "MilkCum.NanoSuitBodyLocked";
            return false;
        }
        return true;
    }

    public static bool CanReachUrethra(Pawn actor, Pawn wearer, out string failKey)
    {
        failKey = null;
        PartAccessState st = PartAccessUtility.Get(wearer, BodyAccessPart.Urethra);
        if (st.Locked && !CanUnlockPart(actor, wearer, AccessGatePart.Urethra))
        {
            failKey = st.ReasonKey ?? "MilkCum.UrethraLocked";
            return false;
        }
        return true;
    }

    public static bool CanControlPart(Pawn actor, Pawn target, AccessGatePart part, out string failKey)
    {
        failKey = null;
        if (part == AccessGatePart.None || part == AccessGatePart.Head)
        {
            Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(target);
            if (nano != null && nano.IsHololocked && !IsKeyholderFor(actor, target)
                && !LatexAssimilationSystem.CanProducerRemoteControl(actor, target))
            {
                failKey = "MilkCum.NanoSuitBodyLocked";
                return false;
            }
            return true;
        }
        if (CanUnlockPart(actor, target, part) || !PartIsLocked(target, part))
            return true;
        failKey = "MilkCum.SterileBagLocked";
        return false;
    }

    public static bool PartIsLocked(Pawn target, AccessGatePart part)
    {
        BodyAccessPart body = part switch
        {
            AccessGatePart.Breasts => BodyAccessPart.Breasts,
            AccessGatePart.Genitals => BodyAccessPart.Genitals,
            AccessGatePart.Anus => BodyAccessPart.Anus,
            AccessGatePart.Urethra => BodyAccessPart.Urethra,
            AccessGatePart.Head => BodyAccessPart.Head,
            _ => BodyAccessPart.Breasts,
        };
        return PartAccessUtility.Get(target, body).Locked;
    }

    /// <summary>部位钥：匹配 Holokey / 远程产主，不只整衣钥。</summary>
    public static bool CanUnlockPart(Pawn actor, Pawn target, AccessGatePart part)
    {
        if (actor == null || target == null) return false;
        if (actor == target) return !PartIsLocked(target, part);
        if (LatexAssimilationSystem.CanProducerRemoteControl(actor, target)) return true;
        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(target);
        if (nano?.Suit != null && RjwBondageHelper.HasMatchingHolokey(actor, nano.Suit))
            return true;
        switch (part)
        {
            case AccessGatePart.Breasts:
            {
                Apparel pump = Comp_PortableBreastPump.GetWornBreastPump(target);
                if (pump != null && RjwBondageHelper.HasMatchingHolokey(actor, pump)) return true;
                break;
            }
            case AccessGatePart.Genitals:
            {
                Apparel pump = Comp_PortableGenitalPumpBase.GetWornGenitalPump(target, lockedOnly: false);
                if (pump != null && RjwBondageHelper.HasMatchingHolokey(actor, pump)) return true;
                break;
            }
            case AccessGatePart.Urethra:
            {
                var cathComp = CatheterUtility.GetWornCatheterComp(target);
                Apparel cathAp = cathComp?.parent as Apparel;
                if (cathAp != null && RjwBondageHelper.HasMatchingHolokey(actor, cathAp))
                    return true;
                break;
            }
        }
        return false;
    }

    /// <summary>
    /// 由外到内清障：停泵 → 拆设备/塞 → 开口。持钥可自动开锁开口。
    /// 不做失败回滚分层提示；失败仅返回 false。
    /// </summary>
    public static bool TryPrepare(AccessGateAction action, Pawn actor, Pawn target, AccessGatePart part, AccessGateSession session)
    {
        if (session == null || actor == null || target == null) return false;
        session.Actor = actor;
        session.Target = target;
        session.Part = part;
        session.Unlocked.Clear();
        session.StoppedPumps.Clear();

        if (!Can(action, actor, target, out _, part))
            return false;

        // 胸部路径
        if (part == AccessGatePart.Breasts || IsBreastAction(action))
        {
            if (!Comp_PortableBreastPump.TryStopPumpForAccess(target, actor, out bool wasOn))
                return false;
            session.ResumeBreastPump = wasOn;
            if (wasOn)
            {
                Apparel pump = Comp_PortableBreastPump.GetWornBreastPump(target);
                if (pump != null) session.StoppedPumps.Add((pump, true));
            }

            Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(target);
            if (nano != null && !nano.OpenBreasts)
            {
                if (nano.BreastsLocked && !CanUnlockPart(actor, target, AccessGatePart.Breasts))
                    return false;
                if (nano.SetOpening(breasts: true, byKeyholder: CanUnlockPart(actor, target, AccessGatePart.Breasts) || !nano.BreastsLocked))
                    session.OpenedBreasts = true;
            }
            else if (!NanoBodysuitUtility.TryOpenBodyForAccess(target, NanoBodyForm.Robe, out _))
            {
                // 无纳米衣或形态切换失败时不硬失败：后续临时开锁仍可继续
            }

            RjwBondageHelper.CollectSealsNeedingUnlock(actor, target, session.Unlocked);
            for (int i = 0; i < session.Unlocked.Count; i++)
            {
                Apparel gear = session.Unlocked[i];
                if (gear == null || gear.Destroyed) continue;
                RjwBondageHelper.BeginTemporaryUnlock(gear, actor);
            }
            if (session.Unlocked.Count > 0)
                RjwBondageHelper.TryGiveKeyholderRelief(actor, target);
            return true;
        }

        if (part == AccessGatePart.Genitals)
        {
            if (!Comp_PortableGenitalPumpBase.TryStopGenitalPumpForAccess(target, actor, out bool wasOn))
                return false;
            session.ResumeGenitalPump = wasOn;
            Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(target);
            if (nano != null && !nano.OpenGenitals)
            {
                if (nano.GenitalsLocked && !CanUnlockPart(actor, target, AccessGatePart.Genitals))
                    return false;
                // 忽略主锁
                if (nano.SetOpening(genitals: true, byKeyholder: true))
                    session.OpenedGenitals = true;
            }
            RjwBondageHelper.CollectGenitalSealsNeedingUnlock(actor, target, session.Unlocked);
            for (int i = 0; i < session.Unlocked.Count; i++)
            {
                Apparel gear = session.Unlocked[i];
                if (gear == null || gear.Destroyed) continue;
                RjwBondageHelper.BeginTemporaryUnlock(gear, actor);
            }
            if (session.Unlocked.Count > 0)
                RjwBondageHelper.TryGiveKeyholderRelief(actor, target);
            return true;
        }

        if (part == AccessGatePart.Anus)
        {
            Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(target);
            if (nano != null)
            {
                if (nano.AnusLocked && !CanUnlockPart(actor, target, AccessGatePart.Anus))
                    return false;
                if (nano.PlugWorn)
                {
                    nano.SetPlugWorn(false, byKeyholder: true);
                    session.RemovedPlug = true;
                }
                if (!nano.OpenAnus && nano.SetOpening(anus: true, byKeyholder: true))
                    session.OpenedAnus = true;
            }
            return true;
        }

        return true;
    }

    /// <summary>结束或中断时立刻倒序恢复：关开口 → 恢复旧设备/塞 → 重锁。</summary>
    public static void Restore(AccessGateSession session)
    {
        if (session?.Target == null) return;
        Pawn target = session.Target;
        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(target);

        if (session.OpenedUrethra && nano != null)
            nano.SetOpening(urethra: false, byKeyholder: true);
        if (session.OpenedAnus && nano != null)
            nano.SetOpening(anus: false, byKeyholder: true);
        if (session.OpenedGenitals && nano != null)
            nano.SetOpening(genitals: false, byKeyholder: true);
        if (session.OpenedBreasts && nano != null)
            nano.SetOpening(breasts: false, byKeyholder: true);

        if (session.RemovedPlug && nano != null)
            nano.SetPlugWorn(true, byKeyholder: true);

        Comp_PortableGenitalPumpBase.TryResumeGenitalPumpAfterAccess(target, session.ResumeGenitalPump);
        Comp_PortableBreastPump.TryResumePumpAfterAccess(target, session.ResumeBreastPump);

        for (int i = session.Unlocked.Count - 1; i >= 0; i--)
            RjwBondageHelper.EndTemporaryUnlock(session.Unlocked[i]);
        session.Unlocked.Clear();
        session.StoppedPumps.Clear();
    }
}
