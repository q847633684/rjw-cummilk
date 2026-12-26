using System.Collections.Generic;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Data;
using MilkCum.Milk.Helpers;
using MilkCum.Milk.SiblingBond;
using Verse;

namespace MilkCum.Milk.Permissions;

/// <summary>统一身体访问请求结构体（替代旧 AccessGateAction）。</summary>
public struct AccessRequest
{
    public Pawn Actor;
    public Pawn Target;
    public UnifiedBodyPort TargetPorts;
    public UnifiedBodyPort ActorPort;
    public AccessIntent Intent;
    public bool NeedsHands;
    public bool BypassWillingness;
    public bool IsVoluntaryMilkingOrSuckle;
    public bool WhitelistRequired;
    public bool ListedOnWhitelist;
    public bool CheckMedicalExclusivity;
    public bool RequireMasterLockKey;
}

/// <summary>
/// 三模块权限层 · 模块二：统一策略入口（委托给纯函数 AccessPolicyCore）。
/// </summary>
public static class AccessPolicy
{
    /// <summary>第 0 层轻路径：瓶装奶/精液/床头站/烹饪/偷喝瓶装奶（跳过产主身体与锁，仍查饮用者口部）。</summary>
    public static AccessDecision EvaluateConsumable(Pawn eater, Thing product, bool isSteal = false)
    {
        if (eater == null || product == null)
            return AccessDecision.Deny(AccessPolicyCore.FailNotOnMilkList);

        ConsumableKind kind = ResolveConsumableKind(product);
        CompShowProducer show = product.TryGetComp<CompShowProducer>();
        Pawn producer = show?.producer;
        bool isSelf = producer == null || producer == eater;
        bool bypass = eater.IsPrisonerOfColony || eater.IsSlaveOfColony;

        bool listedMilk = false;
        bool listedCum = false;
        if (!isSelf && producer != null)
        {
            CompMilkCumMilkable milk = producer.CompMilkCumMilkable();
            listedMilk = milk?.allowedConsumers != null && milk.allowedConsumers.Contains(eater);
            listedCum = milk?.allowedCumConsumers != null && milk.allowedCumConsumers.Contains(eater);
        }

        bool mouthBlocked = BodyPortResolver.IsMouthBlocked(eater, out string mouthFail);
        var input = new ConsumablePolicyInput(kind, isSelf, isSteal, bypass, listedMilk, listedCum, mouthBlocked, mouthFail);
        return AccessPolicyCore.EvaluateConsumablePure(input);
    }

    public static AccessDecision Evaluate(AccessRequest req)
    {
        if (req.Actor == null || req.Target == null)
            return AccessDecision.Deny(AccessPolicyCore.FailBreastLocked);

        bool isSelf = req.Actor == req.Target;
        bool actorVisitor = AccessGate.IsVisitorOrAllyOperator(req.Actor);
        bool targetVisitor = AccessGate.IsVisitorOrAllyOperator(req.Target);
        bool targetPrisonerOrSlave = req.Target.IsPrisonerOfColony || req.Target.IsSlaveOfColony;
        bool targetDowned = AccessGate.IsDownedOrSurgery(req.Target);
        bool armbinder = BodyPortResolver.IsWearingArmbinder(req.Actor);
        bool refusing = MilkCumDefOf.MilkCum_RefuseMilking != null
            && req.Target.MentalStateDef == MilkCumDefOf.MilkCum_RefuseMilking;
        bool medBlocked = req.CheckMedicalExclusivity
            && SiblingExclusivityHelper.IsOutsiderBlocked(req.Target, req.Actor, SiblingExclusivityHelper.BlockContext.Medical);

        bool actorMouthCheck = (req.ActorPort & UnifiedBodyPort.Head) != 0;
        bool actorMouthBlocked = false;
        string actorMouthFail = null;
        if (actorMouthCheck)
            actorMouthBlocked = BodyPortResolver.IsMouthBlocked(req.Actor, out actorMouthFail);

        PortLockFacts[] portFacts = null;
        if (req.TargetPorts != UnifiedBodyPort.None)
        {
            var singles = new List<UnifiedBodyPort>(4);
            BodyPortResolver.ExpandSinglePorts(req.TargetPorts, singles);
            portFacts = new PortLockFacts[singles.Count];
            for (int i = 0; i < singles.Count; i++)
            {
                portFacts[i] = BodyPortResolver.GetPortFacts(
                    req.Target,
                    singles[i],
                    req.Actor,
                    physicalKeysOnly: req.Intent == AccessIntent.WearOrRemove);
            }
        }

        var input = new AccessPolicyInput(
            req.Intent,
            isSelf,
            actorVisitor,
            targetVisitor,
            targetPrisonerOrSlave,
            targetDowned,
            armbinder,
            req.NeedsHands,
            req.BypassWillingness,
            refusing,
            req.IsVoluntaryMilkingOrSuckle,
            req.WhitelistRequired,
            req.ListedOnWhitelist,
            medBlocked,
            actorMouthCheck,
            actorMouthBlocked,
            actorMouthFail,
            portFacts,
            req.RequireMasterLockKey);

        return AccessPolicyCore.EvaluatePure(input);
    }

    static ConsumableKind ResolveConsumableKind(Thing product)
    {
        string defName = product.def?.defName ?? "";
        if (defName.IndexOf("GirlCum", System.StringComparison.OrdinalIgnoreCase) >= 0)
            return ConsumableKind.GirlCum;
        if (defName.IndexOf("Cum", System.StringComparison.OrdinalIgnoreCase) >= 0)
            return ConsumableKind.Cum;
        return ConsumableKind.Milk;
    }

    public static bool CanUsePort(
        Pawn actor,
        Pawn target,
        UnifiedBodyPort ports,
        out string failKey,
        bool needsHands = false,
        UnifiedBodyPort actorPort = UnifiedBodyPort.None,
        bool bypassWillingness = false)
    {
        var decision = Evaluate(new AccessRequest
        {
            Actor = actor,
            Target = target,
            TargetPorts = ports,
            ActorPort = actorPort,
            Intent = AccessIntent.Use,
            NeedsHands = needsHands,
            BypassWillingness = bypassWillingness
        });
        failKey = decision.FailReasonKey;
        return decision.Allowed;
    }

    public static bool CanSelfHandMilk(Pawn pawn, out string failKey)
    {
        failKey = null;
        if (pawn?.CompMilkCumMilkable()?.MilkSettings?.allowSelfHand != true)
        {
            failKey = AccessPolicyCore.FailNotOnMilkList;
            return false;
        }
        return CanUsePort(pawn, pawn, UnifiedBodyPort.Breasts, out failKey, needsHands: true);
    }

    public static bool CanSelfMachineMilk(Pawn pawn, out string failKey)
    {
        failKey = null;
        if (pawn?.CompMilkCumMilkable()?.MilkSettings?.allowSelfMachine != true)
        {
            failKey = AccessPolicyCore.FailNotOnMilkList;
            return false;
        }
        return CanUsePort(pawn, pawn, UnifiedBodyPort.Breasts, out failKey, needsHands: true);
    }
}
