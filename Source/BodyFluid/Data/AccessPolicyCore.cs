using System;

namespace BodyFluid.Data;

/// <summary>统一 7 端口（支持聚合掩码如 Breasts / Genitals）。</summary>
[Flags]
public enum UnifiedBodyPort
{
    None = 0,
    LeftBreast = 1 << 0,
    RightBreast = 1 << 1,
    Penis = 1 << 2,
    Vagina = 1 << 3,
    Urethra = 1 << 4,
    Anus = 1 << 5,
    Head = 1 << 6,

    Breasts = LeftBreast | RightBreast,
    Genitals = Penis | Vagina,
    All = LeftBreast | RightBreast | Penis | Vagina | Urethra | Anus | Head
}

/// <summary>统一权限动作意图。</summary>
public enum AccessIntent
{
    Use = 0,
    Configure = 1,
    WearOrRemove = 2,
    Surgery = 3,
    Emergency = 4
}

/// <summary>统一裁决输出执行模式。</summary>
public enum AccessExecutionMode
{
    Denied = 0,
    RemoteInstant = 1,
    PhysicalWalk = 2
}

/// <summary>第 0 层轻路径成品类型。</summary>
public enum ConsumableKind
{
    Milk = 0,
    Cum = 1,
    GirlCum = 2
}

/// <summary>统一裁决结果。</summary>
public readonly struct AccessDecision
{
    public readonly bool Allowed;
    public readonly AccessExecutionMode ExecutionMode;
    public readonly UnifiedBodyPort AllowedPorts;
    public readonly string FailReasonKey;
    public readonly bool NeedsTempOpen;
    public readonly bool KeepOpenAfter;

    public AccessDecision(
        bool allowed,
        AccessExecutionMode executionMode,
        UnifiedBodyPort allowedPorts,
        string failReasonKey,
        bool needsTempOpen = false,
        bool keepOpenAfter = false)
    {
        Allowed = allowed;
        ExecutionMode = executionMode;
        AllowedPorts = allowedPorts;
        FailReasonKey = failReasonKey;
        NeedsTempOpen = needsTempOpen;
        KeepOpenAfter = keepOpenAfter;
    }

    public static AccessDecision Deny(string failReasonKey)
        => new(false, AccessExecutionMode.Denied, UnifiedBodyPort.None, failReasonKey);
}

/// <summary>第 0 层轻路径输入（纯数据）。</summary>
public readonly struct ConsumablePolicyInput
{
    public readonly ConsumableKind Kind;
    public readonly bool IsSelfProduct;
    public readonly bool IsSteal;
    public readonly bool BypassWhitelist;
    public readonly bool ListedOnMilkWhitelist;
    public readonly bool ListedOnCumWhitelist;
    public readonly bool EaterMouthBlocked;
    public readonly string EaterMouthFailKey;

    public ConsumablePolicyInput(
        ConsumableKind kind,
        bool isSelfProduct,
        bool isSteal,
        bool bypassWhitelist,
        bool listedOnMilkWhitelist,
        bool listedOnCumWhitelist,
        bool eaterMouthBlocked,
        string eaterMouthFailKey = null)
    {
        Kind = kind;
        IsSelfProduct = isSelfProduct;
        IsSteal = isSteal;
        BypassWhitelist = bypassWhitelist;
        ListedOnMilkWhitelist = listedOnMilkWhitelist;
        ListedOnCumWhitelist = listedOnCumWhitelist;
        EaterMouthBlocked = eaterMouthBlocked;
        EaterMouthFailKey = eaterMouthFailKey;
    }
}

/// <summary>单个统一端口的纯只读物理事实。</summary>
public readonly struct PortLockFacts
{
    public readonly UnifiedBodyPort Port;
    public readonly bool IsActive;
    public readonly bool IsOpen;
    public readonly bool HasMasterLock;
    public readonly bool HasPartLock;
    public readonly bool HasInnerLock;
    public readonly bool IsAssimilated100;
    public readonly bool ActorHoldsAllKeys;
    public readonly bool ActorHoldsPhysicalKeys;
    public readonly bool ActorCanRemoteControl;
    public readonly bool BlockedBySiblingMutualLock;
    public readonly string FailReasonKey;

    public PortLockFacts(
        UnifiedBodyPort port,
        bool isActive,
        bool isOpen,
        bool hasMasterLock,
        bool hasPartLock,
        bool hasInnerLock,
        bool isAssimilated100,
        bool actorHoldsAllKeys,
        bool actorHoldsPhysicalKeys,
        bool actorCanRemoteControl,
        bool blockedBySiblingMutualLock,
        string failReasonKey = null)
    {
        Port = port;
        IsActive = isActive;
        IsOpen = isOpen;
        HasMasterLock = hasMasterLock;
        HasPartLock = hasPartLock;
        HasInnerLock = hasInnerLock;
        IsAssimilated100 = isAssimilated100;
        ActorHoldsAllKeys = actorHoldsAllKeys;
        ActorHoldsPhysicalKeys = actorHoldsPhysicalKeys;
        ActorCanRemoteControl = actorCanRemoteControl;
        BlockedBySiblingMutualLock = blockedBySiblingMutualLock;
        FailReasonKey = failReasonKey;
    }

    public bool HasAnyPartOrInnerLock => HasPartLock || HasInnerLock;
    public bool HasAnyLock => HasMasterLock || HasPartLock || HasInnerLock;
}

/// <summary>第 1–4 层完整身体路径输入（纯数据）。</summary>
public readonly struct AccessPolicyInput
{
    public readonly AccessIntent Intent;
    public readonly bool IsSelf;
    public readonly bool ActorIsVisitorOrAlly;
    public readonly bool TargetIsVisitorOrAlly;
    public readonly bool TargetIsPrisonerOrSlave;
    public readonly bool TargetIsDownedOrSurgery;
    public readonly bool ActorWearingArmbinder;
    public readonly bool NeedsHands;
    public readonly bool BypassWillingness;
    public readonly bool TargetRefusingMilking;
    public readonly bool IsVoluntaryMilkingOrSuckle;
    public readonly bool WhitelistRequired;
    public readonly bool ListedOnWhitelist;
    public readonly bool BlockedByMedicalExclusivity;
    public readonly bool ActorMouthCheckRequired;
    public readonly bool ActorMouthBlocked;
    public readonly string ActorMouthFailKey;
    public readonly PortLockFacts[] TargetPortFacts;
    public readonly bool RequireMasterLockKey;

    public AccessPolicyInput(
        AccessIntent intent,
        bool isSelf,
        bool actorIsVisitorOrAlly,
        bool targetIsVisitorOrAlly,
        bool targetIsPrisonerOrSlave,
        bool targetIsDownedOrSurgery,
        bool actorWearingArmbinder,
        bool needsHands,
        bool bypassWillingness,
        bool targetRefusingMilking,
        bool isVoluntaryMilkingOrSuckle,
        bool whitelistRequired,
        bool listedOnWhitelist,
        bool blockedByMedicalExclusivity,
        bool actorMouthCheckRequired,
        bool actorMouthBlocked,
        string actorMouthFailKey,
        PortLockFacts[] targetPortFacts,
        bool requireMasterLockKey = false)
    {
        Intent = intent;
        IsSelf = isSelf;
        ActorIsVisitorOrAlly = actorIsVisitorOrAlly;
        TargetIsVisitorOrAlly = targetIsVisitorOrAlly;
        TargetIsPrisonerOrSlave = targetIsPrisonerOrSlave;
        TargetIsDownedOrSurgery = targetIsDownedOrSurgery;
        ActorWearingArmbinder = actorWearingArmbinder;
        NeedsHands = needsHands;
        BypassWillingness = bypassWillingness;
        TargetRefusingMilking = targetRefusingMilking;
        IsVoluntaryMilkingOrSuckle = isVoluntaryMilkingOrSuckle;
        WhitelistRequired = whitelistRequired;
        ListedOnWhitelist = listedOnWhitelist;
        BlockedByMedicalExclusivity = blockedByMedicalExclusivity;
        ActorMouthCheckRequired = actorMouthCheckRequired;
        ActorMouthBlocked = actorMouthBlocked;
        ActorMouthFailKey = actorMouthFailKey;
        TargetPortFacts = targetPortFacts;
        RequireMasterLockKey = requireMasterLockKey;
    }
}

/// <summary>
/// 零副作用、100% 可单测的纯权限裁决核心。
/// 覆盖：第 0 层轻路径（含偷奶口球与奶/精白名单分流）+ 第 1–4 层完整身体路径。
/// </summary>
public static class AccessPolicyCore
{
    public const string FailArmbinderHands = "BodyFluid.FailArmbinderHands";
    public const string FailNotOnMilkList = "BodyFluid.FailNotOnMilkList";
    public const string FailMouthBlocked = "BodyFluid.NanoSuitHoodLocked";
    public const string FailVisitorProtected = "BodyFluid.SterileBagLocked";
    public const string FailRefusingMilking = "BodyFluid.FailRefusingMilking";
    public const string FailMedicalExclusivity = "BodyFluid.SiblingBond.RejectMedicalOnlyYou";
    public const string FailMutualLock = "BodyFluid.SiblingBond.RejectUnlockOnlyYou";
    public const string FailBreastLocked = "BodyFluid.FailBreastChastityLocked";
    public const string FailGenitalLocked = "BodyFluid.FailGenitalChastityLocked";
    public const string FailAnusBlocked = "BodyFluid.AnusBlocked";
    public const string FailUrethraLocked = "BodyFluid.UrethraLocked";
    public const string FailMasterLock = "BodyFluid.NanoSuitBodyLocked";

    public static AccessDecision EvaluateConsumablePure(ConsumablePolicyInput input)
    {
        if (input.EaterMouthBlocked)
            return AccessDecision.Deny(input.EaterMouthFailKey ?? FailMouthBlocked);

        if (!input.IsSteal && !input.IsSelfProduct && !input.BypassWhitelist)
        {
            bool allowed = input.Kind == ConsumableKind.Milk
                ? input.ListedOnMilkWhitelist
                : (input.ListedOnCumWhitelist || input.ListedOnMilkWhitelist);
            if (!allowed)
                return AccessDecision.Deny(FailNotOnMilkList);
        }

        return new AccessDecision(true, AccessExecutionMode.PhysicalWalk, UnifiedBodyPort.Head, null);
    }

    public static AccessDecision EvaluatePure(AccessPolicyInput input)
    {
        if (input.ActorIsVisitorOrAlly && input.Intent is AccessIntent.Configure or AccessIntent.WearOrRemove or AccessIntent.Surgery)
            return AccessDecision.Deny(FailVisitorProtected);

        if (input.TargetIsVisitorOrAlly && !input.IsSelf && input.Intent != AccessIntent.Emergency
            && (input.BypassWillingness || input.Intent is AccessIntent.Configure or AccessIntent.WearOrRemove))
            return AccessDecision.Deny(FailVisitorProtected);

        if (input.ActorMouthCheckRequired && input.ActorMouthBlocked)
            return AccessDecision.Deny(input.ActorMouthFailKey ?? FailMouthBlocked);

        bool surgeryWithHeldKey = input.Intent == AccessIntent.Surgery
            && HasHeldKeyForLockedTargetPort(input.TargetPortFacts);
        if (input.BlockedByMedicalExclusivity && input.Intent != AccessIntent.Emergency && !surgeryWithHeldKey)
            return AccessDecision.Deny(FailMedicalExclusivity);

        if (input.TargetRefusingMilking && input.IsVoluntaryMilkingOrSuckle
            && !input.TargetIsPrisonerOrSlave && !input.TargetIsDownedOrSurgery && !input.BypassWillingness)
            return AccessDecision.Deny(FailRefusingMilking);

        bool skipWillingness = input.IsSelf || input.TargetIsPrisonerOrSlave || input.TargetIsDownedOrSurgery || input.BypassWillingness;
        bool keepOpenAfter = input.Intent == AccessIntent.Surgery;

        if (input.TargetPortFacts == null || input.TargetPortFacts.Length == 0)
        {
            if (input.WhitelistRequired && !skipWillingness && !input.ListedOnWhitelist)
                return AccessDecision.Deny(FailNotOnMilkList);
            if (input.NeedsHands && input.ActorWearingArmbinder)
                return AccessDecision.Deny(FailArmbinderHands);
            return new AccessDecision(true, AccessExecutionMode.PhysicalWalk, UnifiedBodyPort.None, null, keepOpenAfter: keepOpenAfter);
        }

        UnifiedBodyPort allowedPorts = UnifiedBodyPort.None;
        bool anyTempOpen = false;
        bool allAllowedRemote = true;
        string firstFail = null;

        for (int i = 0; i < input.TargetPortFacts.Length; i++)
        {
            PortLockFacts f = input.TargetPortFacts[i];
            if (!f.IsActive && input.Intent != AccessIntent.WearOrRemove) continue;

            bool canRemote = input.Intent == AccessIntent.Configure
                && !input.IsSelf
                && f.ActorCanRemoteControl
                && f.IsAssimilated100;

            bool portAllowed = true;
            bool portNeedsTempOpen = false;
            string portFail = null;

            bool bypassMutualLock = (input.IsSelf && f.ActorHoldsPhysicalKeys)
                || (input.Intent == AccessIntent.Surgery && f.ActorHoldsAllKeys)
                || input.Intent == AccessIntent.Emergency;
            bool effectiveMutualBlock = f.BlockedBySiblingMutualLock && !bypassMutualLock;
            bool holdsKeyForPort = f.ActorHoldsAllKeys || (input.IsSelf && f.ActorHoldsPhysicalKeys);

            if (input.Intent == AccessIntent.WearOrRemove)
            {
                if (f.HasAnyLock)
                {
                    if (effectiveMutualBlock)
                    {
                        portAllowed = false;
                        portFail = FailMutualLock;
                    }
                    else if (!f.ActorHoldsPhysicalKeys)
                    {
                        portAllowed = false;
                        portFail = DefaultFailForPort(f);
                    }
                }
            }
            else if (input.Intent == AccessIntent.Configure)
            {
                bool needLockCheck = f.HasAnyPartOrInnerLock || (input.RequireMasterLockKey && f.HasMasterLock);
                if (needLockCheck)
                {
                    if (effectiveMutualBlock)
                    {
                        portAllowed = false;
                        portFail = FailMutualLock;
                    }
                    else if (!holdsKeyForPort && !canRemote)
                    {
                        portAllowed = false;
                        portFail = (input.RequireMasterLockKey && f.HasMasterLock && !f.HasAnyPartOrInnerLock)
                            ? FailMasterLock
                            : DefaultFailForPort(f);
                    }
                }
            }
            else
            {
                // Use / Surgery / Emergency: 使用看开口，关口时按锁验钥，术后保持打开，Use 结束复原
                if (!f.IsOpen || f.HasInnerLock)
                {
                    if (f.HasAnyPartOrInnerLock)
                    {
                        if (effectiveMutualBlock)
                        {
                            portAllowed = false;
                            portFail = FailMutualLock;
                        }
                        else if (!holdsKeyForPort)
                        {
                            portAllowed = false;
                            portFail = DefaultFailForPort(f);
                        }
                        else if (!f.IsOpen)
                        {
                            portNeedsTempOpen = true;
                        }
                    }
                    else if (!f.IsOpen)
                    {
                        portNeedsTempOpen = true;
                    }
                }
            }

            if (portAllowed && input.WhitelistRequired && !skipWillingness)
            {
                if (f.HasAnyPartOrInnerLock)
                {
                    // 已上锁压制白名单为仅持钥人（不清空原名单）
                    if (!f.ActorHoldsAllKeys && !canRemote)
                    {
                        portAllowed = false;
                        portFail = FailNotOnMilkList;
                    }
                }
                else if (!input.ListedOnWhitelist && !f.ActorHoldsAllKeys && !canRemote)
                {
                    portAllowed = false;
                    portFail = FailNotOnMilkList;
                }
            }

            if (portAllowed)
            {
                allowedPorts |= f.Port;
                if (portNeedsTempOpen) anyTempOpen = true;
                if (!canRemote) allAllowedRemote = false;
            }
            else
            {
                firstFail ??= portFail ?? DefaultFailForPort(f);
            }
        }

        if (allowedPorts == UnifiedBodyPort.None)
            return AccessDecision.Deny(firstFail ?? FailBreastLocked);

        AccessExecutionMode mode = (input.Intent == AccessIntent.Configure && allAllowedRemote)
            ? AccessExecutionMode.RemoteInstant
            : AccessExecutionMode.PhysicalWalk;

        if (input.NeedsHands && input.ActorWearingArmbinder && mode != AccessExecutionMode.RemoteInstant)
            return AccessDecision.Deny(FailArmbinderHands);

        return new AccessDecision(true, mode, allowedPorts, null, anyTempOpen, keepOpenAfter);
    }

    public static string ResolveFixHintKey(string failReasonKey) => failReasonKey switch
    {
        FailArmbinderHands => "BodyFluid.AccessFixArmbinder",
        FailMouthBlocked => "BodyFluid.AccessFixMouth",
        FailVisitorProtected => "BodyFluid.AccessFixVisitor",
        FailRefusingMilking => "BodyFluid.AccessFixRefusing",
        FailMedicalExclusivity => "BodyFluid.AccessFixExclusive",
        FailMutualLock => "BodyFluid.AccessFixMutual",
        FailBreastLocked or FailGenitalLocked or FailAnusBlocked or FailUrethraLocked or FailMasterLock => "BodyFluid.AccessFixKeyholder",
        FailNotOnMilkList => "BodyFluid.AccessFixWhitelist",
        _ => "BodyFluid.AccessFixGeneric"
    };

    static bool HasHeldKeyForLockedTargetPort(PortLockFacts[] facts)
    {
        if (facts == null || facts.Length == 0) return false;
        bool anyLocked = false;
        for (int i = 0; i < facts.Length; i++)
        {
            PortLockFacts f = facts[i];
            if (!f.IsActive || !f.HasAnyLock) continue;
            anyLocked = true;
            if (!f.ActorHoldsAllKeys) return false;
        }
        return anyLocked;
    }

    static string DefaultFailForPort(PortLockFacts f)
    {
        if (!string.IsNullOrEmpty(f.FailReasonKey))
            return f.FailReasonKey;
        return f.Port switch
        {
            UnifiedBodyPort.LeftBreast or UnifiedBodyPort.RightBreast => FailBreastLocked,
            UnifiedBodyPort.Penis or UnifiedBodyPort.Vagina => FailGenitalLocked,
            UnifiedBodyPort.Anus => FailAnusBlocked,
            UnifiedBodyPort.Urethra => FailUrethraLocked,
            UnifiedBodyPort.Head => FailMouthBlocked,
            _ => FailBreastLocked
        };
    }
}
