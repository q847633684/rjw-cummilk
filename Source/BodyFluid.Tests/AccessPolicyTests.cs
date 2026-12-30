using Xunit;
using BodyFluid.Data;

namespace BodyFluid.Tests;

public class AccessPolicyTests
{
    static PortLockFacts OpenPort(UnifiedBodyPort port, bool isAssimilated = false, bool canRemote = false)
        => new(port, isActive: true, isOpen: true, hasMasterLock: false, hasPartLock: false, hasInnerLock: false,
            isAssimilated100: isAssimilated, actorHoldsAllKeys: false, actorHoldsPhysicalKeys: false,
            actorCanRemoteControl: canRemote, blockedBySiblingMutualLock: false);

    static PortLockFacts LockedPort(UnifiedBodyPort port, bool isOpen, bool holdsAll, bool holdsPhys,
        bool isAssimilated = false, bool canRemote = false, bool mutualBlocked = false, bool innerLock = false)
        => new(port, isActive: true, isOpen: isOpen, hasMasterLock: true, hasPartLock: !innerLock, hasInnerLock: innerLock,
            isAssimilated100: isAssimilated, actorHoldsAllKeys: holdsAll, actorHoldsPhysicalKeys: holdsPhys,
            actorCanRemoteControl: canRemote, blockedBySiblingMutualLock: mutualBlocked);

    static AccessPolicyInput BaseInput(
        AccessIntent intent,
        PortLockFacts[] ports,
        bool isSelf = false,
        bool actorVisitor = false,
        bool targetVisitor = false,
        bool targetPrisoner = false,
        bool targetDowned = false,
        bool armbinder = false,
        bool needsHands = false,
        bool bypassWillingness = false,
        bool refusing = false,
        bool voluntary = false,
        bool whitelistRequired = false,
        bool listed = false,
        bool medicalBlocked = false,
        bool actorMouthCheck = false,
        bool actorMouthBlocked = false)
        => new(intent, isSelf, actorVisitor, targetVisitor, targetPrisoner, targetDowned, armbinder, needsHands,
            bypassWillingness, refusing, voluntary, whitelistRequired, listed, medicalBlocked,
            actorMouthCheck, actorMouthBlocked, null, ports);

    [Fact]
    public void Consumable_MilkChecksMilkWhitelistOnly_NotCumWhitelist()
    {
        var milkBlocked = AccessPolicyCore.EvaluateConsumablePure(new ConsumablePolicyInput(
            ConsumableKind.Milk, false, false, false, listedOnMilkWhitelist: false, listedOnCumWhitelist: true, eaterMouthBlocked: false));
        Assert.False(milkBlocked.Allowed);
        Assert.Equal(AccessPolicyCore.FailNotOnMilkList, milkBlocked.FailReasonKey);

        var milkOk = AccessPolicyCore.EvaluateConsumablePure(new ConsumablePolicyInput(
            ConsumableKind.Milk, false, false, false, listedOnMilkWhitelist: true, listedOnCumWhitelist: false, eaterMouthBlocked: false));
        Assert.True(milkOk.Allowed);

        var cumOk = AccessPolicyCore.EvaluateConsumablePure(new ConsumablePolicyInput(
            ConsumableKind.Cum, false, false, false, listedOnMilkWhitelist: false, listedOnCumWhitelist: true, eaterMouthBlocked: false));
        Assert.True(cumOk.Allowed);
    }

    [Fact]
    public void Consumable_StealSkipsWhitelist_ButStillChecksThiefMouth()
    {
        var stealAllowed = AccessPolicyCore.EvaluateConsumablePure(new ConsumablePolicyInput(
            ConsumableKind.Milk, false, isSteal: true, false, false, false, eaterMouthBlocked: false));
        Assert.True(stealAllowed.Allowed);

        var stealGagged = AccessPolicyCore.EvaluateConsumablePure(new ConsumablePolicyInput(
            ConsumableKind.Milk, false, isSteal: true, false, true, true, eaterMouthBlocked: true));
        Assert.False(stealGagged.Allowed);
        Assert.Equal(AccessPolicyCore.FailMouthBlocked, stealGagged.FailReasonKey);
    }

    [Fact]
    public void Evaluate_BidirectionalMouthCheckBlocksSuckling()
    {
        var dec = AccessPolicyCore.EvaluatePure(BaseInput(
            AccessIntent.Use,
            new[] { OpenPort(UnifiedBodyPort.LeftBreast) },
            actorMouthCheck: true,
            actorMouthBlocked: true));
        Assert.False(dec.Allowed);
        Assert.Equal(AccessPolicyCore.FailMouthBlocked, dec.FailReasonKey);
    }

    [Fact]
    public void Evaluate_AggregateBreastsAllowsUnlockedRightWhenLeftLocked()
    {
        var dec = AccessPolicyCore.EvaluatePure(BaseInput(
            AccessIntent.Use,
            new[]
            {
                LockedPort(UnifiedBodyPort.LeftBreast, isOpen: false, holdsAll: false, holdsPhys: false),
                OpenPort(UnifiedBodyPort.RightBreast)
            }));
        Assert.True(dec.Allowed);
        Assert.Equal(UnifiedBodyPort.RightBreast, dec.AllowedPorts);
        Assert.False(dec.KeepOpenAfter);
    }

    [Fact]
    public void Evaluate_ArmbinderBlocksHandsUnlessRemoteOrPassive()
    {
        var machineBlocked = AccessPolicyCore.EvaluatePure(BaseInput(
            AccessIntent.Use,
            new[] { OpenPort(UnifiedBodyPort.LeftBreast) },
            armbinder: true,
            needsHands: true));
        Assert.False(machineBlocked.Allowed);
        Assert.Equal(AccessPolicyCore.FailArmbinderHands, machineBlocked.FailReasonKey);

        var passiveOk = AccessPolicyCore.EvaluatePure(BaseInput(
            AccessIntent.Use,
            new[] { OpenPort(UnifiedBodyPort.LeftBreast) },
            armbinder: true,
            needsHands: false));
        Assert.True(passiveOk.Allowed);

        var remoteOk = AccessPolicyCore.EvaluatePure(BaseInput(
            AccessIntent.Configure,
            new[] { LockedPort(UnifiedBodyPort.LeftBreast, isOpen: false, holdsAll: true, holdsPhys: false, isAssimilated: true, canRemote: true) },
            armbinder: true,
            needsHands: true));
        Assert.True(remoteOk.Allowed);
        Assert.Equal(AccessExecutionMode.RemoteInstant, remoteOk.ExecutionMode);
    }

    [Fact]
    public void Evaluate_UnassimilatedConfigureRequiresPhysicalWalk_WearNeverRemote()
    {
        var cfgWalk = AccessPolicyCore.EvaluatePure(BaseInput(
            AccessIntent.Configure,
            new[] { OpenPort(UnifiedBodyPort.Urethra, isAssimilated: false, canRemote: true) }));
        Assert.True(cfgWalk.Allowed);
        Assert.Equal(AccessExecutionMode.PhysicalWalk, cfgWalk.ExecutionMode);

        var wearNeedsPhysical = AccessPolicyCore.EvaluatePure(BaseInput(
            AccessIntent.WearOrRemove,
            new[] { LockedPort(UnifiedBodyPort.Genitals, isOpen: true, holdsAll: true, holdsPhys: false, isAssimilated: true, canRemote: true) }));
        Assert.False(wearNeedsPhysical.Allowed);
    }

    [Fact]
    public void Evaluate_RefuseMilkingDoesNotBlockPrisonerOrDowned()
    {
        var volBlocked = AccessPolicyCore.EvaluatePure(BaseInput(
            AccessIntent.Use,
            new[] { OpenPort(UnifiedBodyPort.LeftBreast) },
            refusing: true,
            voluntary: true));
        Assert.False(volBlocked.Allowed);
        Assert.Equal(AccessPolicyCore.FailRefusingMilking, volBlocked.FailReasonKey);

        var prisonerOk = AccessPolicyCore.EvaluatePure(BaseInput(
            AccessIntent.Use,
            new[] { OpenPort(UnifiedBodyPort.LeftBreast) },
            targetPrisoner: true,
            refusing: true,
            voluntary: true));
        Assert.True(prisonerOk.Allowed);
    }

    [Fact]
    public void Evaluate_VisitorProtectionAndSiblingMutualLockAndSurgeryKeepOpen()
    {
        var visitorBlocked = AccessPolicyCore.EvaluatePure(BaseInput(
            AccessIntent.Configure,
            new[] { OpenPort(UnifiedBodyPort.Vagina) },
            targetVisitor: true));
        Assert.False(visitorBlocked.Allowed);

        var mutualBlockedSelfNoPhysKey = AccessPolicyCore.EvaluatePure(BaseInput(
            AccessIntent.Configure,
            new[] { LockedPort(UnifiedBodyPort.Urethra, isOpen: false, holdsAll: true, holdsPhys: false, mutualBlocked: true) },
            isSelf: true));
        Assert.False(mutualBlockedSelfNoPhysKey.Allowed);
        Assert.Equal(AccessPolicyCore.FailMutualLock, mutualBlockedSelfNoPhysKey.FailReasonKey);

        var mutualSelfRescueWithPhysKey = AccessPolicyCore.EvaluatePure(BaseInput(
            AccessIntent.Configure,
            new[] { LockedPort(UnifiedBodyPort.Urethra, isOpen: false, holdsAll: true, holdsPhys: true, mutualBlocked: true) },
            isSelf: true));
        Assert.True(mutualSelfRescueWithPhysKey.Allowed);

        var surgeryOk = AccessPolicyCore.EvaluatePure(BaseInput(
            AccessIntent.Surgery,
            new[] { LockedPort(UnifiedBodyPort.Vagina, isOpen: false, holdsAll: true, holdsPhys: true) }));
        Assert.True(surgeryOk.Allowed);
        Assert.True(surgeryOk.KeepOpenAfter);
        Assert.True(surgeryOk.NeedsTempOpen);
    }

    [Fact]
    public void Evaluate_SiblingMutualLock_AllowsSelfPhysicalKeyAndKeyedSurgery_BlocksOthers()
    {
        var selfRemoveWithPhysKey = AccessPolicyCore.EvaluatePure(BaseInput(
            AccessIntent.WearOrRemove,
            new[] { LockedPort(UnifiedBodyPort.Urethra, isOpen: false, holdsAll: true, holdsPhys: true, mutualBlocked: true) },
            isSelf: true));
        Assert.True(selfRemoveWithPhysKey.Allowed);

        var selfRemoveNoKey = AccessPolicyCore.EvaluatePure(BaseInput(
            AccessIntent.WearOrRemove,
            new[] { LockedPort(UnifiedBodyPort.Urethra, isOpen: false, holdsAll: false, holdsPhys: false, mutualBlocked: true) },
            isSelf: true));
        Assert.False(selfRemoveNoKey.Allowed);
        Assert.Equal(AccessPolicyCore.FailMutualLock, selfRemoveNoKey.FailReasonKey);

        var outsiderConfigureBlocked = AccessPolicyCore.EvaluatePure(BaseInput(
            AccessIntent.Configure,
            new[] { LockedPort(UnifiedBodyPort.Urethra, isOpen: false, holdsAll: true, holdsPhys: true, mutualBlocked: true) },
            isSelf: false));
        Assert.False(outsiderConfigureBlocked.Allowed);
        Assert.Equal(AccessPolicyCore.FailMutualLock, outsiderConfigureBlocked.FailReasonKey);

        var keyedDoctorSurgery = AccessPolicyCore.EvaluatePure(BaseInput(
            AccessIntent.Surgery,
            new[] { LockedPort(UnifiedBodyPort.Vagina, isOpen: false, holdsAll: true, holdsPhys: true, mutualBlocked: true) },
            isSelf: false,
            medicalBlocked: true));
        Assert.True(keyedDoctorSurgery.Allowed);
        Assert.True(keyedDoctorSurgery.KeepOpenAfter);
        Assert.True(keyedDoctorSurgery.NeedsTempOpen);

        var unkeyedDoctorSurgeryBlocked = AccessPolicyCore.EvaluatePure(BaseInput(
            AccessIntent.Surgery,
            new[] { LockedPort(UnifiedBodyPort.Vagina, isOpen: false, holdsAll: false, holdsPhys: false, mutualBlocked: true) },
            isSelf: false,
            medicalBlocked: true));
        Assert.False(unkeyedDoctorSurgeryBlocked.Allowed);
        Assert.Equal(AccessPolicyCore.FailMedicalExclusivity, unkeyedDoctorSurgeryBlocked.FailReasonKey);
    }

    static PortLockFacts InactivePort(UnifiedBodyPort port, bool hasMasterLock = false, bool holdsPhys = false)
        => new(port, isActive: false, isOpen: false, hasMasterLock: hasMasterLock, hasPartLock: false, hasInnerLock: false,
            isAssimilated100: false, actorHoldsAllKeys: holdsPhys, actorHoldsPhysicalKeys: holdsPhys,
            actorCanRemoteControl: false, blockedBySiblingMutualLock: false);

    [Fact]
    public void Evaluate_BreastsOneMissingAllowsOtherSideUse()
    {
        var dec = AccessPolicyCore.EvaluatePure(BaseInput(
            AccessIntent.Use,
            new[] { InactivePort(UnifiedBodyPort.LeftBreast), OpenPort(UnifiedBodyPort.RightBreast) }));
        Assert.True(dec.Allowed);
        Assert.Equal(UnifiedBodyPort.RightBreast, dec.AllowedPorts);
    }

    [Fact]
    public void Evaluate_BreastsBothMissingDeniesUse()
    {
        var dec = AccessPolicyCore.EvaluatePure(BaseInput(
            AccessIntent.Use,
            new[] { InactivePort(UnifiedBodyPort.LeftBreast), InactivePort(UnifiedBodyPort.RightBreast) }));
        Assert.False(dec.Allowed);
    }

    [Fact]
    public void Evaluate_BreastsBothMissingStillAllowsWearOrRemoveWhenUnlockedOrKeyed()
    {
        var unlocked = AccessPolicyCore.EvaluatePure(BaseInput(
            AccessIntent.WearOrRemove,
            new[] { InactivePort(UnifiedBodyPort.LeftBreast), InactivePort(UnifiedBodyPort.RightBreast) }));
        Assert.True(unlocked.Allowed);

        var lockedNoKey = AccessPolicyCore.EvaluatePure(BaseInput(
            AccessIntent.WearOrRemove,
            new[] { InactivePort(UnifiedBodyPort.LeftBreast, hasMasterLock: true, holdsPhys: false), InactivePort(UnifiedBodyPort.RightBreast, hasMasterLock: true, holdsPhys: false) }));
        Assert.False(lockedNoKey.Allowed);

        var lockedWithKey = AccessPolicyCore.EvaluatePure(BaseInput(
            AccessIntent.WearOrRemove,
            new[] { InactivePort(UnifiedBodyPort.LeftBreast, hasMasterLock: true, holdsPhys: true), InactivePort(UnifiedBodyPort.RightBreast, hasMasterLock: true, holdsPhys: true) }));
        Assert.True(lockedWithKey.Allowed);
    }

    [Fact]
    public void Evaluate_WearOrRemoveGenitalsFemaleUnaffectedByInactivePenis()
    {
        var unlocked = AccessPolicyCore.EvaluatePure(BaseInput(
            AccessIntent.WearOrRemove,
            new[] { InactivePort(UnifiedBodyPort.Penis), OpenPort(UnifiedBodyPort.Vagina) }));
        Assert.True(unlocked.Allowed);

        var lockedNoKey = AccessPolicyCore.EvaluatePure(BaseInput(
            AccessIntent.WearOrRemove,
            new[] { InactivePort(UnifiedBodyPort.Penis, hasMasterLock: true, holdsPhys: false), LockedPort(UnifiedBodyPort.Vagina, isOpen: false, holdsAll: false, holdsPhys: false) }));
        Assert.False(lockedNoKey.Allowed);

        var lockedWithKey = AccessPolicyCore.EvaluatePure(BaseInput(
            AccessIntent.WearOrRemove,
            new[] { InactivePort(UnifiedBodyPort.Penis, hasMasterLock: true, holdsPhys: true), LockedPort(UnifiedBodyPort.Vagina, isOpen: false, holdsAll: true, holdsPhys: true) }));
        Assert.True(lockedWithKey.Allowed);
    }

    [Fact]
    public void Evaluate_ConfigureMasterLockOnlyEnforcedWhenRequested()
    {
        static PortLockFacts MasterOnly(UnifiedBodyPort port, bool holdsAll)
            => new(port, isActive: true, isOpen: true, hasMasterLock: true, hasPartLock: false, hasInnerLock: false,
                isAssimilated100: false, actorHoldsAllKeys: holdsAll, actorHoldsPhysicalKeys: holdsAll,
                actorCanRemoteControl: false, blockedBySiblingMutualLock: false);

        var singlePortAllowed = AccessPolicyCore.EvaluatePure(new AccessPolicyInput(
            AccessIntent.Configure, isSelf: false, actorIsVisitorOrAlly: false, targetIsVisitorOrAlly: false,
            targetIsPrisonerOrSlave: false, targetIsDownedOrSurgery: false, actorWearingArmbinder: false,
            needsHands: true, bypassWillingness: false, targetRefusingMilking: false, isVoluntaryMilkingOrSuckle: false,
            whitelistRequired: false, listedOnWhitelist: false, blockedByMedicalExclusivity: false,
            actorMouthCheckRequired: false, actorMouthBlocked: false, actorMouthFailKey: null,
            new[] { MasterOnly(UnifiedBodyPort.LeftBreast, holdsAll: false) },
            requireMasterLockKey: false));
        Assert.True(singlePortAllowed.Allowed);

        var wholeSuitDenied = AccessPolicyCore.EvaluatePure(new AccessPolicyInput(
            AccessIntent.Configure, isSelf: false, actorIsVisitorOrAlly: false, targetIsVisitorOrAlly: false,
            targetIsPrisonerOrSlave: false, targetIsDownedOrSurgery: false, actorWearingArmbinder: false,
            needsHands: true, bypassWillingness: false, targetRefusingMilking: false, isVoluntaryMilkingOrSuckle: false,
            whitelistRequired: false, listedOnWhitelist: false, blockedByMedicalExclusivity: false,
            actorMouthCheckRequired: false, actorMouthBlocked: false, actorMouthFailKey: null,
            new[] { MasterOnly(UnifiedBodyPort.LeftBreast, holdsAll: false) },
            requireMasterLockKey: true));
        Assert.False(wholeSuitDenied.Allowed);
        Assert.Equal(AccessPolicyCore.FailMasterLock, wholeSuitDenied.FailReasonKey);

        var wholeSuitAllowed = AccessPolicyCore.EvaluatePure(new AccessPolicyInput(
            AccessIntent.Configure, isSelf: false, actorIsVisitorOrAlly: false, targetIsVisitorOrAlly: false,
            targetIsPrisonerOrSlave: false, targetIsDownedOrSurgery: false, actorWearingArmbinder: false,
            needsHands: true, bypassWillingness: false, targetRefusingMilking: false, isVoluntaryMilkingOrSuckle: false,
            whitelistRequired: false, listedOnWhitelist: false, blockedByMedicalExclusivity: false,
            actorMouthCheckRequired: false, actorMouthBlocked: false, actorMouthFailKey: null,
            new[] { MasterOnly(UnifiedBodyPort.LeftBreast, holdsAll: true) },
            requireMasterLockKey: true));
        Assert.True(wholeSuitAllowed.Allowed);
    }

    [Fact]
    public void ResolveFixHintKey_MapsMajorDenialReasons()
    {
        Assert.Equal("BodyFluid.AccessFixArmbinder", AccessPolicyCore.ResolveFixHintKey(AccessPolicyCore.FailArmbinderHands));
        Assert.Equal("BodyFluid.AccessFixMouth", AccessPolicyCore.ResolveFixHintKey(AccessPolicyCore.FailMouthBlocked));
        Assert.Equal("BodyFluid.AccessFixVisitor", AccessPolicyCore.ResolveFixHintKey(AccessPolicyCore.FailVisitorProtected));
        Assert.Equal("BodyFluid.AccessFixKeyholder", AccessPolicyCore.ResolveFixHintKey(AccessPolicyCore.FailBreastLocked));
        Assert.Equal("BodyFluid.AccessFixKeyholder", AccessPolicyCore.ResolveFixHintKey(AccessPolicyCore.FailMasterLock));
        Assert.Equal("BodyFluid.AccessFixWhitelist", AccessPolicyCore.ResolveFixHintKey(AccessPolicyCore.FailNotOnMilkList));
        Assert.Equal("BodyFluid.AccessFixGeneric", AccessPolicyCore.ResolveFixHintKey("unknown_key"));
    }
}
