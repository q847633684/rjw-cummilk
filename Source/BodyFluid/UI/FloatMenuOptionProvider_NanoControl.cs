using System;
using System.Collections.Generic;
using BodyFluid.RJW;
using RimWorld;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.UI;

/// <summary>
/// 地图右键仅保留唯一收纳入口「锁具管理 ▸」：
/// - 选中 A 右击 B：只显示 A 有权操作的锁具/部位锁项（不可远程走近 1.5s，100% 同化可远程瞬间切换）。
/// - 选中 A 右击自己：若 A 持有自己的实体钥匙，同样显示自己的锁具/部位锁项。
/// - 体液权限白名单保留在 RJW 菜单 / 表格列 / Gizmo，不再挂在地图右键。
/// </summary>
public class FloatMenuOptionProvider_NanoControl : FloatMenuOptionProvider
{
    protected override bool Drafted => false;
    protected override bool Undrafted => true;
    protected override bool Multiselect => false;
    protected override bool RequiresManipulation => false;
    protected override bool CanSelfTarget => true;
    protected override bool MechanoidCanDo => false;
    public override bool CanTargetDespawned => false;

    public override bool TargetThingValid(Thing thing, FloatMenuContext context)
        => thing is Pawn p && !p.Dead && p.apparel?.WornApparel != null;

    public override IEnumerable<FloatMenuOption> GetOptionsFor(Thing clickedThing, FloatMenuContext context)
    {
        Pawn actor = context.FirstSelectedPawn;
        if (actor == null || !actor.IsColonistPlayerControlled) yield break;
        if (clickedThing is not Pawn target || target.Dead || target.apparel?.WornApparel == null) yield break;
        if (!BodyPortResolver.HasAnyLockedGear(target)) yield break;

        bool isSelf = actor == target;
        // 访客/盟友保护：禁止对访客擅自解锁
        if (!isSelf && AccessGate.IsVisitorOrAllyOperator(target)) yield break;
        bool canTouch = isSelf || actor.CanReach(target, PathEndMode.Touch, Danger.Some);
        bool armbinder = BodyPortResolver.IsWearingArmbinder(actor);
        bool mutualBlocked = BodyPortResolver.IsBlockedBySiblingMutualLock(actor, target, isEmergency: false);

        var lockOpts = new List<FloatMenuOption>(10);
        var worn = target.apparel.WornApparel;
        int hololockedNanoCount = 0;
        for (int i = 0; i < worn.Count; i++)
        {
            Comp_NanoBodysuit c = worn[i]?.TryGetComp<Comp_NanoBodysuit>();
            if (c != null && c.IsHololocked) hololockedNanoCount++;
        }

        for (int i = 0; i < worn.Count; i++)
        {
            Comp_NanoBodysuit nano = worn[i]?.TryGetComp<Comp_NanoBodysuit>();
            if (nano == null || !nano.IsHololocked) continue;

            TryAddNanoPartLockOption(lockOpts, actor, target, nano, isSelf, canTouch, armbinder,
                UnifiedBodyPort.Breasts, NanoOpeningFlags.Breasts,
                "BodyFluid.FluidAccessFuncBreasts", nano.BreastsLocked,
                () => nano.SetBreastsLocked(!nano.BreastsLocked));

            TryAddNanoPartLockOption(lockOpts, actor, target, nano, isSelf, canTouch, armbinder,
                UnifiedBodyPort.Genitals, NanoOpeningFlags.Genitals,
                "BodyFluid.FluidAccessFuncGenitals", nano.GenitalsLocked,
                () => nano.SetGenitalsLocked(!nano.GenitalsLocked));

            TryAddNanoPartLockOption(lockOpts, actor, target, nano, isSelf, canTouch, armbinder,
                UnifiedBodyPort.Urethra, NanoOpeningFlags.Urethra,
                "BodyFluid.FluidAccessFuncBladder", nano.UrethraLocked,
                () => nano.SetUrethraLocked(!nano.UrethraLocked));

            TryAddNanoPartLockOption(lockOpts, actor, target, nano, isSelf, canTouch, armbinder,
                UnifiedBodyPort.Anus, NanoOpeningFlags.Anus,
                "BodyFluid.FluidAccessFuncAnus", nano.AnusLocked,
                () => nano.SetAnusLocked(!nano.AnusLocked));

            TryAddNanoPartLockOption(lockOpts, actor, target, nano, isSelf, canTouch, armbinder,
                UnifiedBodyPort.Head, NanoOpeningFlags.Head,
                "BodyFluid.FluidAccessLockNameHood", nano.HoodLocked,
                () => nano.SetHoodLocked(!nano.HoodLocked));

            if (nano.Suit != null && RjwBondageHelper.HasMatchingPhysicalHolokey(actor, nano.Suit))
            {
                string masterLabel = "BodyFluid.FluidAccessMasterUnlock".Translate();
                if (hololockedNanoCount > 1)
                    masterLabel = $"{masterLabel} ({nano.Suit.LabelCap})";
                if (armbinder)
                {
                    lockOpts.Add(new FloatMenuOption(
                        $"{masterLabel} ({"BodyFluid.FailArmbinderHolokey".Translate()})", null));
                }
                else if (mutualBlocked && !isSelf)
                {
                    lockOpts.Add(new FloatMenuOption(
                        $"{masterLabel} ({"BodyFluid.SiblingBond.RejectUnlockOnlyYou".Translate()})", null));
                }
                else if (!canTouch)
                {
                    lockOpts.Add(new FloatMenuOption(
                        "BodyFluid.NanoOpenFluidAccessUnreachable".Translate(masterLabel, "BodyFluid.NanoUnreachable".Translate()), null));
                }
                else
                {
                    string modeTag = isSelf ? "" : $" ({"BodyFluid.MapLockModeWalk".Translate()})";
                    Comp_NanoBodysuit capturedNano = nano;
                    lockOpts.Add(new FloatMenuOption(masterLabel + modeTag, () =>
                    {
                        Action doUnlock = () =>
                        {
                            if (capturedNano.Suit.TryGetComp<Comp_LockableApparel>()?.UnlockAndReturnLock(
                                    actor, usedPhysicalKey: null, dropApparel: false, allowNeuralKey: false) == true)
                                Window_ProducerRestrictions.NotifyStateChanged(target);
                        };
                        if (isSelf)
                            doUnlock();
                        else if (JobDriver_KeyholderAdjustGear.QueueAction(actor, target, doUnlock))
                            Messages.Message("BodyFluid.FluidAccessQueuedKeyholder".Translate(actor.LabelShort), target, MessageTypeDefOf.NeutralEvent, false);
                        else
                            Messages.Message("BodyFluid.NanoUnreachable".Translate(), target, MessageTypeDefOf.RejectInput, false);
                    }));
                    string removeLabel = "BodyFluid.Lock.UnlockAndRemoveOption".Translate(nano.Suit.LabelCap);
                    lockOpts.Add(new FloatMenuOption(removeLabel + modeTag, () =>
                    {
                        Action doRemove = () =>
                        {
                            if (capturedNano.Suit.TryGetComp<Comp_LockableApparel>()?.UnlockAndReturnLock(
                                    actor, usedPhysicalKey: null, dropApparel: true, allowNeuralKey: false) == true)
                                Window_ProducerRestrictions.NotifyStateChanged(target);
                        };
                        if (isSelf)
                            doRemove();
                        else if (JobDriver_KeyholderAdjustGear.QueueAction(actor, target, doRemove))
                            Messages.Message("BodyFluid.FluidAccessQueuedKeyholder".Translate(actor.LabelShort), target, MessageTypeDefOf.NeutralEvent, false);
                        else
                            Messages.Message("BodyFluid.NanoUnreachable".Translate(), target, MessageTypeDefOf.RejectInput, false);
                    }));
                }
            }
            else if (nano.Suit != null)
            {
                Comp_LockableApparel suitLc = nano.Suit.TryGetComp<Comp_LockableApparel>();
                if (suitLc != null && NeuralKeyringUtility.HasKey(actor, suitLc.LockKey))
                {
                    lockOpts.Add(new FloatMenuOption("BodyFluid.Lock.BrainKeyNoDirectUnlock".Translate(nano.Suit.LabelCap), null));
                }
            }
        }

        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            if (ap == null || ap.TryGetComp<Comp_NanoBodysuit>() != null) continue;
            Comp_LockableApparel lc = ap.TryGetComp<Comp_LockableApparel>();
            if (lc == null || !lc.IsLocked) continue;

            bool hasPhysical = RjwBondageHelper.HasMatchingPhysicalHolokey(actor, ap);
            bool hasNeural = NeuralKeyringUtility.HasKey(actor, lc.LockKey);
            if (!hasPhysical && !hasNeural) continue;

            if (!hasPhysical && hasNeural)
            {
                lockOpts.Add(new FloatMenuOption("BodyFluid.Lock.BrainKeyNoDirectUnlock".Translate(ap.LabelCap), null));
                continue;
            }

            string gearLabel = "BodyFluid.MapLockUnlockGear".Translate(ap.LabelCap);
            if (armbinder)
            {
                lockOpts.Add(new FloatMenuOption(
                    $"{gearLabel} ({"BodyFluid.FailArmbinderHolokey".Translate()})", null));
                continue;
            }
            if (mutualBlocked && !isSelf)
            {
                lockOpts.Add(new FloatMenuOption(
                    $"{gearLabel} ({"BodyFluid.SiblingBond.RejectUnlockOnlyYou".Translate()})", null));
                continue;
            }
            if (!isSelf && !canTouch)
            {
                lockOpts.Add(new FloatMenuOption(
                    "BodyFluid.NanoOpenFluidAccessUnreachable".Translate(gearLabel, "BodyFluid.NanoUnreachable".Translate()), null));
                continue;
            }

            string modeTag = isSelf ? "" : $" ({"BodyFluid.MapLockModeWalk".Translate()})";
            Comp_LockableApparel capLc = lc;
            lockOpts.Add(new FloatMenuOption(gearLabel + modeTag, () =>
            {
                Action doUnlock = () =>
                {
                    if (capLc.UnlockAndReturnLock(actor, usedPhysicalKey: null, dropApparel: false, allowNeuralKey: false))
                        Window_ProducerRestrictions.NotifyStateChanged(target);
                };
                if (isSelf)
                    doUnlock();
                else if (JobDriver_KeyholderAdjustGear.QueueAction(actor, target, doUnlock))
                    Messages.Message("BodyFluid.FluidAccessQueuedKeyholder".Translate(actor.LabelShort), target, MessageTypeDefOf.NeutralEvent, false);
                else
                    Messages.Message("BodyFluid.NanoUnreachable".Translate(), target, MessageTypeDefOf.RejectInput, false);
            }));

            string removeGearLabel = "BodyFluid.Lock.UnlockAndRemoveOption".Translate(ap.LabelCap);
            lockOpts.Add(new FloatMenuOption(removeGearLabel + modeTag, () =>
            {
                Action doRemove = () =>
                {
                    if (capLc.UnlockAndReturnLock(actor, usedPhysicalKey: null, dropApparel: true, allowNeuralKey: false))
                        Window_ProducerRestrictions.NotifyStateChanged(target);
                };
                if (isSelf)
                    doRemove();
                else if (JobDriver_KeyholderAdjustGear.QueueAction(actor, target, doRemove))
                    Messages.Message("BodyFluid.FluidAccessQueuedKeyholder".Translate(actor.LabelShort), target, MessageTypeDefOf.NeutralEvent, false);
                else
                    Messages.Message("BodyFluid.NanoUnreachable".Translate(), target, MessageTypeDefOf.RejectInput, false);
            }));
        }

        if (lockOpts.Count == 0) yield break;

        string rootLabel = isSelf
            ? "BodyFluid.MapLockMenuSelf".Translate()
            : "BodyFluid.MapLockMenuOther".Translate(target.LabelShort);
        yield return new FloatMenuOption(rootLabel, () => Find.WindowStack?.Add(new FloatMenu(lockOpts)));
    }

    static void TryAddNanoPartLockOption(
        List<FloatMenuOption> lockOpts,
        Pawn actor,
        Pawn target,
        Comp_NanoBodysuit nano,
        bool isSelf,
        bool canTouch,
        bool armbinder,
        UnifiedBodyPort port,
        NanoOpeningFlags capFlag,
        string partLabelKey,
        bool currentlyLocked,
        Action toggleLock)
    {
        if (!nano.HasOpeningCapability(capFlag)) return;
        if (!BodyPortResolver.IsAuthorizedKeyholder(actor, target, port)) return;

        bool canRemote = !isSelf && BodyPortResolver.IsRemoteControlAllowed(actor, target, port);
        string baseLabel = (currentlyLocked ? "BodyFluid.NhtMenuUnlockPart" : "BodyFluid.NhtMenuLockPart")
            .Translate(partLabelKey.Translate());

        if (armbinder && !canRemote)
        {
            lockOpts.Add(new FloatMenuOption(
                $"{baseLabel} ({"BodyFluid.FailArmbinderHolokey".Translate()})", null));
            return;
        }
        if (!isSelf && !canRemote && !canTouch)
        {
            lockOpts.Add(new FloatMenuOption(
                "BodyFluid.NanoOpenFluidAccessUnreachable".Translate(baseLabel, "BodyFluid.NanoUnreachable".Translate()), null));
            return;
        }

        string modeTag = isSelf ? "" : (canRemote
            ? $" ({"BodyFluid.MapLockModeRemote".Translate()})"
            : $" ({"BodyFluid.MapLockModeWalk".Translate()})");

        lockOpts.Add(new FloatMenuOption(baseLabel + modeTag, () =>
        {
            AccessExecutor.TryExecuteConfigure(new AccessRequest
            {
                Actor = actor,
                Target = target,
                TargetPorts = port,
                Intent = AccessIntent.Configure,
                NeedsHands = true,
                RequireMasterLockKey = true
            }, () =>
            {
                toggleLock();
                Window_ProducerRestrictions.NotifyStateChanged(target);
            }, out _);
        }));
    }
}
