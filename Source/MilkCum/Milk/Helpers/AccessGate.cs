using System.Collections.Generic;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Fluids;
using MilkCum.RJW;
using RimWorld;
using rjw;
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
        if (nano != null && (nano.IsHololocked || nano.HoodLocked || nano.BreastsLocked || nano.GenitalsLocked || nano.AnusLocked || nano.UrethraLocked))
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
    /// 第1关白名单有效性：囚犯/奴隶目标绕开；该部位持钥人通过；否则看名单事实。
    /// 名单里已勾选的非持钥人不在此拦截，缺钥匙交给第 3 关物理清障。
    /// </summary>
    public static bool WhitelistOpenFor(Pawn actor, Pawn target, bool listed)
        => WhitelistOpenFor(actor, target, listed, AccessGatePart.None);

    /// <summary>白名单是否因该部位仍锁着而关闭。整衣主锁本身不算；部位解开后恢复原来的勾选。</summary>
    public static bool HasPartWhitelistLock(Pawn target, AccessGatePart part)
    {
        if (target == null) return false;
        if (part == AccessGatePart.Genitals)
            return MilkCum.Milk.Permissions.BodyPortResolver.IsPortLocked(target, MilkCum.Milk.Data.UnifiedBodyPort.Genitals);
        if (part == AccessGatePart.Anus)
            return MilkCum.Milk.Permissions.BodyPortResolver.IsPortLocked(target, MilkCum.Milk.Data.UnifiedBodyPort.Anus);
        if (part == AccessGatePart.Urethra)
            return MilkCum.Milk.Permissions.BodyPortResolver.IsPortLocked(target, MilkCum.Milk.Data.UnifiedBodyPort.Urethra);
        // 乳房名单，以及未指定部位时，只看胸部自己的锁。
        return MilkCum.Milk.Permissions.BodyPortResolver.IsPortLocked(target, MilkCum.Milk.Data.UnifiedBodyPort.Breasts);
    }

    public static bool WhitelistOpenFor(Pawn actor, Pawn target, bool listed, AccessGatePart part)
    {
        if (actor == null || target == null) return false;
        if (BypassesWhitelist(target)) return true;
        if (IsKeyholderForPart(actor, target, part))
            return true;
        return listed;
    }

    /// <summary>装备是否真的处于上锁状态。带动态锁组件的以组件为准；否则看 RJW has_lock。未上锁装备不能算持钥。</summary>
    public static bool IsGearLocked(Apparel gear)
    {
        if (gear == null) return false;
        Comp_LockableApparel lc = gear.TryGetComp<Comp_LockableApparel>();
        if (lc != null) return lc.IsLocked;
        try { return RjwBondageHelper.Active && gear.has_lock(); }
        catch { return false; }
    }

    /// <summary>已上锁且 actor 持有匹配钥匙。</summary>
    public static bool HoldsLockedGearKey(Pawn actor, Apparel gear)
        => actor != null && IsGearLocked(gear) && RjwBondageHelper.HasMatchingHolokey(actor, gear);

    /// <summary>旧接口：穿纳米活体衣时查活体衣那把钥匙；否则任一已上锁装备匹配即算。按部位判断请用 IsKeyholderForPart。</summary>
    public static bool IsKeyholderFor(Pawn actor, Pawn target)
    {
        if (actor == null || target == null) return false;
        if (LatexAssimilationSystem.CanProducerRemoteControl(actor, target)) return true;
        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(target);
        if (nano?.Suit != null && IsGearLocked(nano.Suit))
            return HoldsLockedGearKey(actor, nano.Suit);
        if (target.apparel?.WornApparel == null) return false;
        for (int i = 0; i < target.apparel.WornApparel.Count; i++)
        {
            if (HoldsLockedGearKey(actor, target.apparel.WornApparel[i]))
                return true;
        }
        return false;
    }

    /// <summary>
    /// 按部位的持钥人：穿纳米活体衣时统一查活体衣那一把已上锁的钥匙；
    /// 穿多件独立锁具时只查属于该部位的已上锁装备，避免不同人锁的独立装备互相串权。
    /// 未指定部位时：活体衣查整衣钥匙；独立锁具需持有身上每一件已上锁装备的钥匙。
    /// </summary>
    public static bool IsKeyholderForPart(Pawn actor, Pawn target, AccessGatePart part)
    {
        if (actor == null || target == null) return false;
        if (LatexAssimilationSystem.CanProducerRemoteControl(actor, target)) return true;
        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(target);
        if (nano?.Suit != null && IsGearLocked(nano.Suit))
            return HoldsLockedGearKey(actor, nano.Suit);
        if (target.apparel?.WornApparel == null) return false;
        var worn = target.apparel.WornApparel;
        if (part == AccessGatePart.None)
        {
            bool any = false;
            for (int i = 0; i < worn.Count; i++)
            {
                Apparel a = worn[i];
                if (!IsGearLocked(a)) continue;
                any = true;
                if (!RjwBondageHelper.HasMatchingHolokey(actor, a)) return false;
            }
            return any;
        }
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel a = worn[i];
            if (!GearBelongsToPart(a, part)) continue;
            if (HoldsLockedGearKey(actor, a)) return true;
        }
        return false;
    }

    /// <summary>独立装备属于哪个部位。</summary>
    public static bool GearBelongsToPart(Apparel a, AccessGatePart part)
    {
        if (a?.def == null) return false;
        switch (part)
        {
            case AccessGatePart.Breasts:
                return a.TryGetComp<Comp_PortableBreastPump>() != null || RjwBondageHelper.ApparelBlocksBreasts(a);
            case AccessGatePart.Genitals:
                return a.TryGetComp<Comp_PortableGenitalPumpBase>() != null || RjwBondageHelper.ApparelBlocksGenitals(a);
            case AccessGatePart.Anus:
                return a.def is rjwex.anal_plug_def
                    || (a.def is rjw.bondage_gear_def bgA && bgA.blocks_anus)
                    || (a.TryGetComp<Comp_LockableApparel>() is { } la && la.LockProps.blocksAnusWhenLocked);
            case AccessGatePart.Urethra:
                return a.TryGetComp<Comp_Catheter>() != null
                    || (a.TryGetComp<Comp_LockableApparel>() is { } lu && lu.LockProps.blocksUrethraWhenLocked)
                    || a.def.defName == "ChastityBelt"
                    || a.def.defName == "ChastityCage"
                    || a.TryGetComp<Comp_PortableCumPump>() != null
                    || a.TryGetComp<Comp_PortableVaginaPump>() != null;
            case AccessGatePart.Head:
                return (a.def is rjw.bondage_gear_def bgO && bgO.blocks_oral)
                    || (a.TryGetComp<Comp_LockableApparel>() is { } lh && lh.LockProps.blocksOralWhenLocked);
            default:
                return false;
        }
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
                return PassesForcedDressLists(actor, target, genitalsInvolved: false, out failKey);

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
        // 产主远程操控：豁免绑手检查
        if (LatexAssimilationSystem.CanProducerRemoteControl(actor, target)) return true;
        // 吸奶不用手；手挤、押送/操作挤奶机、护理、穿脱与换设备要求手部自由（产主远程已豁免）
        bool needsHands = action == AccessGateAction.HandMilk
            || action == AccessGateAction.MachineMilk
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
        var st = MilkCum.Milk.Permissions.BodyPortResolver.GetPortFacts(wearer, MilkCum.Milk.Data.UnifiedBodyPort.Breasts, actor);
        if ((!st.IsOpen || st.HasInnerLock) && !CanUnlockPart(actor, wearer, AccessGatePart.Breasts))
        {
            failKey = st.FailReasonKey ?? "MilkCum.FailBreastChastityLocked";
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
        var st = MilkCum.Milk.Permissions.BodyPortResolver.GetPortFacts(wearer, MilkCum.Milk.Data.UnifiedBodyPort.Anus, actor);
        if ((!st.IsOpen || st.HasInnerLock) && !CanUnlockPart(actor, wearer, AccessGatePart.Anus))
        {
            failKey = st.FailReasonKey ?? "MilkCum.AnusBlocked";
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
        var st = MilkCum.Milk.Permissions.BodyPortResolver.GetPortFacts(wearer, MilkCum.Milk.Data.UnifiedBodyPort.Urethra, actor);
        if (st.HasAnyPartOrInnerLock && !CanUnlockPart(actor, wearer, AccessGatePart.Urethra))
        {
            failKey = st.FailReasonKey ?? "MilkCum.UrethraLocked";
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
            if (nano != null && nano.IsHololocked && !IsKeyholderForPart(actor, target, AccessGatePart.None)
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
        => MilkCum.Milk.Permissions.BodyPortResolver.IsPortLocked(target, MilkCum.Milk.Permissions.BodyPortResolver.FromLegacyPart(part == AccessGatePart.None ? AccessGatePart.Breasts : part));

    /// <summary>部位钥：只认该部位已上锁装备 / 已上锁活体衣的匹配 Holokey，或远程产主。</summary>
    public static bool CanUnlockPart(Pawn actor, Pawn target, AccessGatePart part)
    {
        if (actor == null || target == null) return false;
        if (actor == target)
        {
            if (!PartIsLocked(target, part)) return true;
            var uPort = MilkCum.Milk.Permissions.BodyPortResolver.FromLegacyPart(part);
            return MilkCum.Milk.Permissions.BodyPortResolver.HoldsAllRequiredKeys(actor, target, uPort == MilkCum.Milk.Data.UnifiedBodyPort.None ? MilkCum.Milk.Data.UnifiedBodyPort.All : uPort, physicalOnly: true);
        }
        return IsKeyholderForPart(actor, target, part == AccessGatePart.Head ? AccessGatePart.Head : part);
    }

    /// <summary>
    /// 强制穿戴意愿：囚犯/奴隶绕开白名单；否则目标相关名单须全部允许（吸奶、手挤、机挤；
    /// 涉及下体时再加吃精名单）。
    /// </summary>
    public static bool PassesForcedDressLists(Pawn actor, Pawn target, bool genitalsInvolved, out string failKey)
    {
        failKey = null;
        if (actor == null || target == null) return false;
        if (BypassesWhitelist(target)) return true;
        var milk = target.CompMilkCumMilkable();
        if (milk == null) return true;
        bool ok = MilkPermissionExtensions.IsAllowedSuckler(target, actor)
            && milk.allowedHandMilkers?.Contains(actor) == true
            && milk.allowedMachineMilkers?.Contains(actor) == true;
        if (ok && genitalsInvolved)
            ok = milk.allowedCumConsumers?.Contains(actor) == true;
        if (!ok)
        {
            failKey = "MilkCum.FailNotOnMilkList";
            return false;
        }
        return true;
    }

    /// <summary>带产主且已上全息锁的衣服：产主本人，或 CompShowProducer 记录的产主。</summary>
    public static bool IsProducerHololockedApparel(Apparel apparel, out Pawn producer)
    {
        producer = null;
        if (apparel == null || !Comp_LockableApparel.IsLockedApparel(apparel)) return false;
        producer = apparel.TryGetComp<Comp_LockableApparel>()?.LockProducer
            ?? apparel.TryGetComp<CompShowProducer>()?.producer;
        return producer != null;
    }

    /// <summary>目标倒地、昏迷或正在接受手术。</summary>
    public static bool IsDownedOrSurgery(Pawn target)
    {
        if (target == null) return false;
        if (target.Downed) return true;
        if (target.health?.capacities != null && !target.health.capacities.CapableOf(PawnCapacityDefOf.Consciousness)) return true;
        if (target.jobs?.curDriver is JobDriver_DoBill) return true;
        return target.health?.hediffSet?.HasHediff(HediffDefOf.Anesthetic) == true;
    }
}
