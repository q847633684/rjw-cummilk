using System;
using System.Collections.Generic;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Data;
using MilkCum.Milk.Helpers;
using MilkCum.Milk.Jobs;
using MilkCum.Milk.Permissions;
using MilkCum.RJW;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.UI;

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
        bool canTouch = isSelf || actor.CanReach(target, PathEndMode.Touch, Danger.Some);
        bool armbinder = BodyPortResolver.IsWearingArmbinder(actor);

        var lockOpts = new List<FloatMenuOption>(10);
        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(target);

        if (nano != null && nano.IsHololocked)
        {
            TryAddNanoPartLockOption(lockOpts, actor, target, nano, isSelf, canTouch,
                UnifiedBodyPort.Breasts, NanoOpeningFlags.Breasts,
                "MilkCum.FluidAccessFuncBreasts", nano.BreastsLocked,
                () => nano.SetBreastsLocked(!nano.BreastsLocked));

            TryAddNanoPartLockOption(lockOpts, actor, target, nano, isSelf, canTouch,
                UnifiedBodyPort.Genitals, NanoOpeningFlags.Genitals,
                "MilkCum.FluidAccessFuncGenitals", nano.GenitalsLocked,
                () => nano.SetGenitalsLocked(!nano.GenitalsLocked));

            TryAddNanoPartLockOption(lockOpts, actor, target, nano, isSelf, canTouch,
                UnifiedBodyPort.Urethra, NanoOpeningFlags.Urethra,
                "MilkCum.FluidAccessFuncBladder", nano.UrethraLocked,
                () => nano.SetUrethraLocked(!nano.UrethraLocked));

            TryAddNanoPartLockOption(lockOpts, actor, target, nano, isSelf, canTouch,
                UnifiedBodyPort.Anus, NanoOpeningFlags.Anus,
                "MilkCum.FluidAccessFuncAnus", nano.AnusLocked,
                () => nano.SetAnusLocked(!nano.AnusLocked));

            TryAddNanoPartLockOption(lockOpts, actor, target, nano, isSelf, canTouch,
                UnifiedBodyPort.Head, NanoOpeningFlags.Head,
                "MilkCum.FluidAccessLockNameHood", nano.HoodLocked,
                () => nano.SetHoodLocked(!nano.HoodLocked));

            if (nano.Suit != null && RjwBondageHelper.HasMatchingPhysicalHolokey(actor, nano.Suit))
            {
                string masterLabel = "MilkCum.FluidAccessMasterUnlock".Translate();
                if (armbinder)
                {
                    lockOpts.Add(new FloatMenuOption(
                        $"{masterLabel} ({"MilkCum.FailArmbinderHolokey".Translate()})", null));
                }
                else if (!canTouch)
                {
                    lockOpts.Add(new FloatMenuOption(
                        "MilkCum.NanoOpenFluidAccessUnreachable".Translate(masterLabel, "MilkCum.NanoUnreachable".Translate()), null));
                }
                else
                {
                    string modeTag = isSelf ? "" : $" ({"MilkCum.MapLockModeWalk".Translate()})";
                    lockOpts.Add(new FloatMenuOption(masterLabel + modeTag, () =>
                    {
                        Action doUnlock = () =>
                        {
                            if (nano.Suit.TryGetComp<Comp_LockableApparel>()?.UnlockAndReturnLock(
                                    actor, usedPhysicalKey: null, dropApparel: false, allowNeuralKey: false) == true)
                                Window_ProducerRestrictions.NotifyStateChanged(target);
                        };
                        if (isSelf)
                            doUnlock();
                        else if (JobDriver_KeyholderAdjustGear.QueueAction(actor, target, doUnlock))
                            Messages.Message("MilkCum.FluidAccessQueuedKeyholder".Translate(actor.LabelShort), target, MessageTypeDefOf.NeutralEvent, false);
                        else
                            Messages.Message("MilkCum.NanoUnreachable".Translate(), target, MessageTypeDefOf.RejectInput, false);
                    }));
                }
            }
        }

        var worn = target.apparel.WornApparel;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            if (ap == null || ap == nano?.Suit) continue;
            Comp_LockableApparel lc = ap.TryGetComp<Comp_LockableApparel>();
            if (lc == null || !lc.IsLocked) continue;

            bool hasPhysical = RjwBondageHelper.HasMatchingPhysicalHolokey(actor, ap);
            bool hasAnyKey = isSelf ? hasPhysical : RjwBondageHelper.HasMatchingHolokey(actor, ap);
            if (!hasAnyKey) continue;

            bool canRemoteNeural = !isSelf && !hasPhysical && hasAnyKey;
            string gearLabel = "MilkCum.MapLockUnlockGear".Translate(ap.LabelCap);
            if (armbinder && !canRemoteNeural)
            {
                lockOpts.Add(new FloatMenuOption(
                    $"{gearLabel} ({"MilkCum.FailArmbinderHolokey".Translate()})", null));
                continue;
            }
            if (!isSelf && !canRemoteNeural && !canTouch)
            {
                lockOpts.Add(new FloatMenuOption(
                    "MilkCum.NanoOpenFluidAccessUnreachable".Translate(gearLabel, "MilkCum.NanoUnreachable".Translate()), null));
                continue;
            }

            string modeTag = isSelf ? "" : (canRemoteNeural
                ? $" ({"MilkCum.MapLockModeRemote".Translate()})"
                : $" ({"MilkCum.MapLockModeWalk".Translate()})");
            lockOpts.Add(new FloatMenuOption(gearLabel + modeTag, () =>
            {
                Action doUnlock = () =>
                {
                    if (lc.UnlockAndReturnLock(actor, usedPhysicalKey: null, dropApparel: false, allowNeuralKey: !isSelf))
                        Window_ProducerRestrictions.NotifyStateChanged(target);
                };
                if (isSelf || canRemoteNeural)
                    doUnlock();
                else if (JobDriver_KeyholderAdjustGear.QueueAction(actor, target, doUnlock))
                    Messages.Message("MilkCum.FluidAccessQueuedKeyholder".Translate(actor.LabelShort), target, MessageTypeDefOf.NeutralEvent, false);
                else
                    Messages.Message("MilkCum.NanoUnreachable".Translate(), target, MessageTypeDefOf.RejectInput, false);
            }));
        }

        if (lockOpts.Count == 0) yield break;

        string rootLabel = isSelf
            ? "MilkCum.MapLockMenuSelf".Translate()
            : "MilkCum.MapLockMenuOther".Translate(target.LabelShort);
        yield return new FloatMenuOption(rootLabel, () => Find.WindowStack?.Add(new FloatMenu(lockOpts)));
    }

    static void TryAddNanoPartLockOption(
        List<FloatMenuOption> lockOpts,
        Pawn actor,
        Pawn target,
        Comp_NanoBodysuit nano,
        bool isSelf,
        bool canTouch,
        UnifiedBodyPort port,
        NanoOpeningFlags capFlag,
        string partLabelKey,
        bool currentlyLocked,
        Action toggleLock)
    {
        if (!nano.HasOpeningCapability(capFlag)) return;
        if (!BodyPortResolver.IsAuthorizedKeyholder(actor, target, port)) return;

        bool canRemote = !isSelf && BodyPortResolver.IsRemoteControlAllowed(actor, target, port);
        string baseLabel = (currentlyLocked ? "MilkCum.NhtMenuUnlockPart" : "MilkCum.NhtMenuLockPart")
            .Translate(partLabelKey.Translate());

        if (!isSelf && !canRemote && !canTouch)
        {
            lockOpts.Add(new FloatMenuOption(
                "MilkCum.NanoOpenFluidAccessUnreachable".Translate(baseLabel, "MilkCum.NanoUnreachable".Translate()), null));
            return;
        }

        string modeTag = isSelf ? "" : (canRemote
            ? $" ({"MilkCum.MapLockModeRemote".Translate()})"
            : $" ({"MilkCum.MapLockModeWalk".Translate()})");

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
