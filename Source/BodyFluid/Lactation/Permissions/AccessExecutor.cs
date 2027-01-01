using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>一次 Use / Surgery / Emergency 临时开口与复原记录。</summary>
public sealed class AccessExecutionSession
{
    public Pawn Actor;
    public Pawn Target;
    public UnifiedBodyPort Ports;
    public AccessIntent Intent;
    public bool KeepOpenAfter;
    public readonly List<OpenedSuitRecord> OpenedSuits = new();

    public sealed class OpenedSuitRecord
    {
        public Comp_NanoBodysuit Suit;
        public UnifiedBodyPort OpenedPorts;
        public bool RemovedAnalPlug;
        public bool RemovedVaginalPlug;
        public NanoHoodForm PreviousHoodForm;
    }
}

/// <summary>
/// 三模块权限层 · 模块三：唯一有副作用的执行与复原层。
/// - Use：临时开开口，结束关回开口并保留原有部位锁（内置泵回待机 Off，不自动恢复强榨）；
/// - Surgery：持钥自动开口，术后保持打开；
/// - Configure：RemoteInstant 秒生效，PhysicalWalk 统一派 1.5s 走近 Job（零隔空瞬移）。
/// </summary>
public static class AccessExecutor
{
    public static bool TryExecuteConfigure(AccessRequest req, Action applyAction, out string failReasonKey)
    {
        failReasonKey = null;
        if (applyAction == null) return false;
        req.Intent = AccessIntent.Configure;
        AccessDecision decision = AccessPolicy.Evaluate(req);
        if (!decision.Allowed)
        {
            failReasonKey = decision.FailReasonKey;
            if (!failReasonKey.NullOrEmpty())
                Messages.Message(failReasonKey.Translate(), req.Target, MessageTypeDefOf.RejectInput, false);
            return false;
        }

        if (decision.ExecutionMode == AccessExecutionMode.RemoteInstant || req.Actor == req.Target)
        {
            applyAction();
            return true;
        }

        if (!JobDriver_KeyholderAdjustGear.QueueAction(req.Actor, req.Target, applyAction))
        {
            failReasonKey = "BodyFluid.NanoUnreachable";
            Messages.Message(failReasonKey.Translate(), req.Target, MessageTypeDefOf.RejectInput, false);
            return false;
        }
        Messages.Message("BodyFluid.FluidAccessQueuedKeyholder".Translate(req.Actor.LabelShort), req.Target, MessageTypeDefOf.NeutralEvent, false);
        return true;
    }

    public static bool TryPrepareUseOrSurgery(AccessRequest req, AccessExecutionSession session, out AccessDecision decision)
    {
        decision = AccessPolicy.Evaluate(req);
        if (!decision.Allowed)
            return false;

        if (session == null)
            return true;

        session.Actor = req.Actor;
        session.Target = req.Target;
        session.Ports = decision.AllowedPorts;
        session.Intent = req.Intent;
        session.KeepOpenAfter = decision.KeepOpenAfter;
        session.OpenedSuits.Clear();

        var worn = req.Target?.apparel?.WornApparel;
        if (worn == null) return true;

        for (int i = 0; i < worn.Count; i++)
        {
            Comp_NanoBodysuit nano = worn[i]?.TryGetComp<Comp_NanoBodysuit>();
            if (nano == null) continue;

            UnifiedBodyPort openedOnSuit = UnifiedBodyPort.None;
            bool removedAnalPlug = false;
            bool removedVaginalPlug = false;

            if ((decision.AllowedPorts & UnifiedBodyPort.Breasts) != 0
                && nano.HasOpeningCapability(NanoOpeningFlags.Breasts) && !nano.OpenBreasts)
            {
                if (nano.SetOpening(breasts: true, byKeyholder: true))
                    openedOnSuit |= UnifiedBodyPort.Breasts;
            }
            if ((decision.AllowedPorts & UnifiedBodyPort.Genitals) != 0
                && nano.HasOpeningCapability(NanoOpeningFlags.Genitals))
            {
                if (nano.VaginalPlugWorn && (decision.AllowedPorts & UnifiedBodyPort.Vagina) != 0)
                {
                    if (nano.SetVaginalPlugWorn(false, byKeyholder: true))
                        removedVaginalPlug = true;
                }
                if (!nano.OpenGenitals && nano.SetOpening(genitals: true, byKeyholder: true))
                    openedOnSuit |= UnifiedBodyPort.Genitals;
            }
            if ((decision.AllowedPorts & UnifiedBodyPort.Urethra) != 0
                && nano.HasOpeningCapability(NanoOpeningFlags.Urethra) && !nano.OpenUrethra)
            {
                if (nano.SetOpening(urethra: true, byKeyholder: true))
                    openedOnSuit |= UnifiedBodyPort.Urethra;
            }
            if ((decision.AllowedPorts & UnifiedBodyPort.Anus) != 0
                && nano.HasOpeningCapability(NanoOpeningFlags.Anus))
            {
                if (nano.PlugWorn && nano.SetPlugWorn(false, byKeyholder: true))
                    removedAnalPlug = true;
                if (!nano.OpenAnus && nano.SetOpening(anus: true, byKeyholder: true))
                    openedOnSuit |= UnifiedBodyPort.Anus;
            }
            NanoHoodForm previousHoodForm = NanoHoodForm.None;
            if ((decision.AllowedPorts & UnifiedBodyPort.Head) != 0
                && nano.HasOpeningCapability(NanoOpeningFlags.Head) && nano.MouthCovered)
            {
                previousHoodForm = nano.HoodForm;
                if (nano.SetHoodForm(NanoHoodForm.None, ai: false, byKeyholder: true, actor: req.Actor))
                    openedOnSuit |= UnifiedBodyPort.Head;
            }

            if (openedOnSuit != UnifiedBodyPort.None || removedAnalPlug || removedVaginalPlug)
            {
                session.OpenedSuits.Add(new AccessExecutionSession.OpenedSuitRecord
                {
                    Suit = nano,
                    OpenedPorts = openedOnSuit,
                    RemovedAnalPlug = removedAnalPlug,
                    RemovedVaginalPlug = removedVaginalPlug,
                    PreviousHoodForm = previousHoodForm
                });
            }
        }

        return true;
    }

    public static void Restore(AccessExecutionSession session)
    {
        if (session == null || session.KeepOpenAfter) return;
        if (session.Target == null || session.Target.Dead || session.Target.Destroyed) return;

        // 按设计仅关闭活体衣临时开口；RemovedAnalPlug / RemovedVaginalPlug 拔除的塞具不自动回塞。
        for (int i = 0; i < session.OpenedSuits.Count; i++)
        {
            var rec = session.OpenedSuits[i];
            Comp_NanoBodysuit nano = rec?.Suit;
            if (nano?.Suit == null || nano.Suit.Destroyed || nano.Suit.Wearer != session.Target)
                continue;

            bool? closeBreasts = (rec.OpenedPorts & UnifiedBodyPort.Breasts) != 0 ? false : (bool?)null;
            bool? closeGenitals = (rec.OpenedPorts & UnifiedBodyPort.Genitals) != 0 ? false : (bool?)null;
            bool? closeAnus = (rec.OpenedPorts & UnifiedBodyPort.Anus) != 0 ? false : (bool?)null;
            bool? closeUrethra = (rec.OpenedPorts & UnifiedBodyPort.Urethra) != 0 ? false : (bool?)null;

            if (closeBreasts.HasValue || closeGenitals.HasValue || closeAnus.HasValue || closeUrethra.HasValue)
                nano.SetOpening(breasts: closeBreasts, genitals: closeGenitals, anus: closeAnus, urethra: closeUrethra, byKeyholder: true, allowDropExternal: false);

            if ((rec.OpenedPorts & UnifiedBodyPort.Head) != 0 && rec.PreviousHoodForm != NanoHoodForm.None)
                nano.SetHoodForm(rec.PreviousHoodForm, ai: false, byKeyholder: true, allowDropExternal: false);
        }

        session.OpenedSuits.Clear();
    }

    public static IEnumerable<Toil> PrepareToils(AccessRequest req, JobDriver driver)
    {
        var session = new AccessExecutionSession();
        yield return Toils_General.Do(delegate
        {
            if (!TryPrepareUseOrSurgery(req, session, out _))
                driver.EndJobWith(JobCondition.Incompletable);
        });
        driver.AddFinishAction(delegate
        {
            Restore(session);
        });
    }

    public static IEnumerable<Toil> PreparePortToils(
        Pawn actor,
        Pawn target,
        UnifiedBodyPort ports,
        JobDriver driver,
        bool needsHands = false,
        UnifiedBodyPort actorPort = UnifiedBodyPort.None)
        => PrepareToils(new AccessRequest
        {
            Actor = actor,
            Target = target,
            TargetPorts = ports,
            ActorPort = actorPort,
            Intent = AccessIntent.Use,
            NeedsHands = needsHands
        }, driver);

    public static bool TryBeginPortSession(
        Pawn actor,
        Pawn target,
        UnifiedBodyPort ports,
        AccessExecutionSession session,
        bool keepOpenAfter = false)
        => TryPrepareUseOrSurgery(new AccessRequest
        {
            Actor = actor,
            Target = target,
            TargetPorts = ports,
            Intent = keepOpenAfter ? AccessIntent.Surgery : AccessIntent.Use,
            BypassWillingness = keepOpenAfter
        }, session, out _);

    /// <summary>
    /// 统一部位开关调度：全部转发至 TryExecuteConfigure，走唯一权限核心 AccessPolicy.Evaluate
    /// （访客保护、兄妹互锁、按部位 100% 同化远控、绑手校验、1.5s 走近 Job）。
    /// </summary>
    public static bool TryDispatchPartControl(
        Pawn actor,
        Pawn target,
        bool controlLocked,
        Action applyAction,
        UnifiedBodyPort port = UnifiedBodyPort.None)
    {
        if (target == null || applyAction == null) return false;
        if (actor == null)
        {
            if (!controlLocked)
            {
                applyAction();
                return true;
            }
            Messages.Message("BodyFluid.FluidAccessLockedNeedKeyholder".Translate(), target, MessageTypeDefOf.RejectInput, false);
            return false;
        }

        UnifiedBodyPort checkPort = port == UnifiedBodyPort.None ? UnifiedBodyPort.All : port;
        if (controlLocked && checkPort == UnifiedBodyPort.All && !BodyPortResolver.IsAuthorizedKeyholder(actor, target, UnifiedBodyPort.All))
        {
            Messages.Message("BodyFluid.FluidAccessLockedNeedKeyholder".Translate(), target, MessageTypeDefOf.RejectInput, false);
            return false;
        }

        var req = new AccessRequest
        {
            Actor = actor,
            Target = target,
            TargetPorts = checkPort,
            Intent = AccessIntent.Configure,
            NeedsHands = actor != target
        };
        return TryExecuteConfigure(req, applyAction, out _);
    }
}

/// <summary>
/// 极薄外部任务开口桥（替代旧 NotifyJobStarting 平行后门）：
/// 仅桥接原版/第三方 Ingest / UseToilet / RJW Sex，无喂食机豁免。
/// </summary>
public static class ExternalJobOpeningBridge
{
    public static bool TryOpenForExternalJob(Pawn actor, Pawn target, UnifiedBodyPort ports, out AccessExecutionSession session)
    {
        session = new AccessExecutionSession();
        var req = new AccessRequest
        {
            Actor = actor,
            Target = target,
            TargetPorts = ports,
            Intent = AccessIntent.Use,
            NeedsHands = false,
            BypassWillingness = false
        };
        return AccessExecutor.TryPrepareUseOrSurgery(req, session, out _);
    }
}
