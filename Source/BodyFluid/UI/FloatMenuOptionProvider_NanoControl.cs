using System;
using System.Collections.Generic;
using BodyFluid.Core;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Gear;
using BodyFluid.Lactation;
using BodyFluid.Latex;
using BodyFluid.RJW;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace BodyFluid.UI;

/// <summary>
/// 统一纳米衣 / 带锁装备地图右键菜单（RimWorld 1.7 FloatMenuOptionProvider）：
/// - 选中 A 右击 B：
///   · 为 B 穿上纳米衣 / 为 B 穿上锁定装备（调用原版 JobDefOf.ForceTargetWear，不要求 A 已有钥匙，穿后自动落锁发 Holokey）
///   · 为 B 脱下纳米衣 / 为 B 脱下锁定装备（仅持物理 Holokey 时显示，走近 1.5s 销毁钥匙并脱下保留锁芯）
///   · 对 B 的纳米衣控制 ▸（部位锁：胸/生殖器/尿道/肛门/头部 + 服装形态；仅持钥人显示）
///   · 若 B 未穿纳米衣但穿了已锁外置泵/导尿管且 A 持钥：对 B 的锁定装备控制 ▸
/// - 小人 B 右击自己：
///   · 对自己的纳米衣控制 ▸（已锁且无钥的分组直接显示 XXX(已上锁) 灰显不展开；未锁分组展开操控，无开锁/上锁按钮）
///   · 若 B 恰好持有自己衣服的物理钥匙，同时显示脱下按钮并开放开锁/上锁。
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

        bool isSelf = actor == target;
        if (!isSelf && AccessGate.IsVisitorOrAllyOperator(target)) yield break;

        bool canTouch = isSelf || actor.CanReach(target, PathEndMode.Touch, Danger.Some);
        bool armbinder = BodyPortResolver.IsWearingArmbinder(actor);
        bool mutualBlocked = BodyPortResolver.IsBlockedBySiblingMutualLock(actor, target, isEmergency: false);

        if (!isSelf)
        {
            foreach (FloatMenuOption o in BuildOtherTargetOptions(actor, target, canTouch, armbinder, mutualBlocked))
                yield return o;
        }
        else
        {
            foreach (FloatMenuOption o in BuildSelfTargetOptions(actor, armbinder))
                yield return o;
        }
    }

    static IEnumerable<FloatMenuOption> BuildOtherTargetOptions(
        Pawn actor,
        Pawn target,
        bool canTouch,
        bool armbinder,
        bool mutualBlocked)
    {
        // 1. 为 B 穿上纳米衣 / 锁定装备（原版 ForceTargetWear）
        var nanoToWear = CollectWearableApparel(actor, wantNano: true);
        if (nanoToWear.Count > 0)
            yield return BuildForceDressFolder("BodyFluid.NanoMenu.DressNano".Translate(target.LabelShort), actor, target, nanoToWear, armbinder);

        var lockedGearToWear = CollectWearableApparel(actor, wantNano: false);
        if (lockedGearToWear.Count > 0)
            yield return BuildForceDressFolder("BodyFluid.NanoMenu.DressLockedGear".Translate(target.LabelShort), actor, target, lockedGearToWear, armbinder);

        var worn = target.apparel.WornApparel;
        var nanoSuits = new List<Comp_NanoBodysuit>(2);
        var removeNanoOpts = new List<FloatMenuOption>(2);
        var removeGearOpts = new List<FloatMenuOption>(4);

        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            if (ap == null) continue;
            Comp_NanoBodysuit nano = ap.TryGetComp<Comp_NanoBodysuit>();
            if (nano != null)
            {
                nanoSuits.Add(nano);
                if (nano.IsHololocked)
                    TryAddRemoveOption(removeNanoOpts, actor, target, ap, canTouch, armbinder, mutualBlocked, isSelf: false);
                continue;
            }
            if (Comp_LockableApparel.IsLockedApparel(ap))
                TryAddRemoveOption(removeGearOpts, actor, target, ap, canTouch, armbinder, mutualBlocked, isSelf: false);
        }

        // 2. 为 B 脱下纳米衣 / 锁定装备
        if (removeNanoOpts.Count == 1)
            yield return removeNanoOpts[0];
        else if (removeNanoOpts.Count > 1)
            yield return new FloatMenuOption("BodyFluid.NanoMenu.UndressNano".Translate(target.LabelShort) + " ▸",
                () => Find.WindowStack?.Add(new FloatMenu(removeNanoOpts)));

        if (removeGearOpts.Count == 1)
            yield return removeGearOpts[0];
        else if (removeGearOpts.Count > 1)
            yield return new FloatMenuOption("BodyFluid.NanoMenu.UndressLockedGear".Translate(target.LabelShort) + " ▸",
                () => Find.WindowStack?.Add(new FloatMenu(removeGearOpts)));

        // 3. 对 B 的纳米衣控制（仅持钥人显示）
        NanoOpeningFlags coveredOpenings = NanoOpeningFlags.None;
        for (int i = 0; i < nanoSuits.Count; i++)
        {
            Comp_NanoBodysuit nano = nanoSuits[i];
            if (nano.Suit == null) continue;
            bool authorized = nano.IsHololocked
                && (RjwBondageHelper.HasMatchingHolokey(actor, nano.Suit)
                    || LatexAssimilationSystem.CanProducerRemoteControl(actor, target));
            if (!authorized) continue;

            if (nano.HasOpeningCapability(NanoOpeningFlags.Breasts))
                coveredOpenings |= NanoOpeningFlags.Breasts;
            if (nano.HasOpeningCapability(NanoOpeningFlags.Genitals))
                coveredOpenings |= NanoOpeningFlags.Genitals;
            if (nano.HasOpeningCapability(NanoOpeningFlags.Urethra))
                coveredOpenings |= NanoOpeningFlags.Urethra;

            string label = nanoSuits.Count > 1
                ? "BodyFluid.NanoMenu.ControlOtherPiece".Translate(target.LabelShort, nano.Suit.LabelShort)
                : "BodyFluid.NanoMenu.ControlOther".Translate(target.LabelShort);
            Comp_NanoBodysuit capNano = nano;
            yield return new FloatMenuOption(label + " ▸", () =>
            {
                var rootOpts = BuildNanoControlRootOptions(actor, target, capNano, isSelf: false, showLockToggles: true, armbinder, canTouch);
                if (rootOpts.Count > 0)
                    Find.WindowStack?.Add(new FloatMenu(rootOpts));
            });
        }

        // 4. 未被任何已展开纳米衣的对应部位菜单覆盖的外置泵/导尿管兜底入口
        var extOpts = BuildStandaloneExternalControlOptions(actor, target, isSelf: false, armbinder, canTouch, coveredOpenings);
        if (extOpts.Count > 0)
        {
            yield return new FloatMenuOption("BodyFluid.NanoMenu.ControlLockedGearOther".Translate(target.LabelShort) + " ▸",
                () => Find.WindowStack?.Add(new FloatMenu(extOpts)));
        }
    }

    static IEnumerable<FloatMenuOption> BuildSelfTargetOptions(Pawn actor, bool armbinder)
    {
        var worn = actor.apparel.WornApparel;
        var nanoSuits = new List<Comp_NanoBodysuit>(2);
        var selfRemoveNanoOpts = new List<FloatMenuOption>(2);
        var selfRemoveGearOpts = new List<FloatMenuOption>(4);

        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            if (ap == null) continue;
            Comp_NanoBodysuit nano = ap.TryGetComp<Comp_NanoBodysuit>();
            if (nano != null)
            {
                nanoSuits.Add(nano);
                if (nano.IsHololocked && RjwBondageHelper.HasMatchingPhysicalHolokey(actor, ap))
                    TryAddRemoveOption(selfRemoveNanoOpts, actor, actor, ap, canTouch: true, armbinder, mutualBlocked: false, isSelf: true);
                continue;
            }
            if (Comp_LockableApparel.IsLockedApparel(ap) && RjwBondageHelper.HasMatchingPhysicalHolokey(actor, ap))
                TryAddRemoveOption(selfRemoveGearOpts, actor, actor, ap, canTouch: true, armbinder, mutualBlocked: false, isSelf: true);
        }

        if (selfRemoveNanoOpts.Count == 1)
            yield return selfRemoveNanoOpts[0];
        else if (selfRemoveNanoOpts.Count > 1)
            yield return new FloatMenuOption("BodyFluid.NanoMenu.UndressNanoSelf".Translate() + " ▸",
                () => Find.WindowStack?.Add(new FloatMenu(selfRemoveNanoOpts)));

        if (selfRemoveGearOpts.Count == 1)
            yield return selfRemoveGearOpts[0];
        else if (selfRemoveGearOpts.Count > 1)
            yield return new FloatMenuOption("BodyFluid.NanoMenu.UndressLockedGearSelf".Translate() + " ▸",
                () => Find.WindowStack?.Add(new FloatMenu(selfRemoveGearOpts)));

        NanoOpeningFlags coveredOpenings = NanoOpeningFlags.None;
        for (int i = 0; i < nanoSuits.Count; i++)
        {
            Comp_NanoBodysuit nano = nanoSuits[i];
            if (nano.Suit == null) continue;
            bool holdsSelfKey = nano.IsHololocked && RjwBondageHelper.HasMatchingHolokey(actor, nano.Suit);

            if (nano.HasOpeningCapability(NanoOpeningFlags.Breasts) && (holdsSelfKey || !nano.BreastsLocked))
                coveredOpenings |= NanoOpeningFlags.Breasts;
            if (nano.HasOpeningCapability(NanoOpeningFlags.Genitals) && (holdsSelfKey || !nano.GenitalsLocked))
                coveredOpenings |= NanoOpeningFlags.Genitals;
            if (nano.HasOpeningCapability(NanoOpeningFlags.Urethra) && (holdsSelfKey || !nano.UrethraLocked))
                coveredOpenings |= NanoOpeningFlags.Urethra;

            string label = nanoSuits.Count > 1
                ? "BodyFluid.NanoMenu.ControlSelfPiece".Translate(nano.Suit.LabelShort)
                : "BodyFluid.NanoMenu.ControlSelf".Translate();
            Comp_NanoBodysuit capNano = nano;
            yield return new FloatMenuOption(label + " ▸", () =>
            {
                var rootOpts = BuildNanoControlRootOptions(actor, actor, capNano, isSelf: true, showLockToggles: holdsSelfKey, armbinder, canTouch: true);
                if (rootOpts.Count > 0)
                    Find.WindowStack?.Add(new FloatMenu(rootOpts));
            });
        }

        var extOpts = BuildStandaloneExternalControlOptions(actor, actor, isSelf: true, armbinder, canTouch: true, coveredOpenings);
        if (extOpts.Count > 0)
        {
            yield return new FloatMenuOption("BodyFluid.NanoMenu.ControlSelfGear".Translate() + " ▸",
                () => Find.WindowStack?.Add(new FloatMenu(extOpts)));
        }
    }

    static List<Apparel> CollectWearableApparel(Pawn actor, bool wantNano)
    {
        var list = new List<Apparel>();
        var seen = new HashSet<Apparel>();

        bool Matches(Apparel ap)
        {
            if (ap?.def == null || !ap.def.IsApparel || ap.Destroyed) return false;
            if (!seen.Add(ap)) return false;
            bool isNano = ap.TryGetComp<Comp_NanoBodysuit>() != null;
            if (wantNano) return isNano;
            if (isNano) return false;
            Comp_LockableApparel lc = ap.TryGetComp<Comp_LockableApparel>();
            return lc != null && lc.HasLockHardware && !lc.IsLocked;
        }

        if (actor.inventory?.innerContainer != null)
        {
            var inv = actor.inventory.innerContainer;
            for (int i = 0; i < inv.Count; i++)
            {
                if (inv[i] is Apparel ap && Matches(ap))
                    list.Add(ap);
            }
        }

        Map map = actor.Map;
        if (map?.listerThings != null)
        {
            var ground = map.listerThings.ThingsInGroup(ThingRequestGroup.Apparel);
            for (int i = 0; i < ground.Count && list.Count < 24; i++)
            {
                if (ground[i] is not Apparel ap || !ap.Spawned || ap.Wearer != null) continue;
                if (ap.IsForbidden(actor) || ap.IsBurning()) continue;
                if (!actor.CanReach(ap, PathEndMode.ClosestTouch, Danger.Some)) continue;
                if (!actor.CanReserve(ap)) continue;
                if (Matches(ap))
                    list.Add(ap);
            }
        }

        return list;
    }

    static FloatMenuOption BuildForceDressFolder(string folderLabel, Pawn actor, Pawn target, List<Apparel> items, bool armbinder)
    {
        if (armbinder)
            return new FloatMenuOption($"{folderLabel} ({"BodyFluid.FailArmbinderHands".Translate()})", null);

        return new FloatMenuOption(folderLabel + " ▸", () =>
        {
            var opts = new List<FloatMenuOption>(items.Count);
            for (int i = 0; i < items.Count; i++)
            {
                Apparel ap = items[i];
                bool fromInv = actor.inventory?.innerContainer?.Contains(ap) == true;
                string srcTag = fromInv ? $" ({"BodyFluid.NanoMenu.FromInventory".Translate()})" : "";
                string itemLabel = ap.LabelCap + srcTag;

                string disableReason = ValidateForceDressTarget(actor, target, ap);
                if (disableReason != null)
                {
                    opts.Add(new FloatMenuOption($"{itemLabel} ({disableReason})", null));
                    continue;
                }

                Apparel capAp = ap;
                opts.Add(new FloatMenuOption(itemLabel, () => StartVanillaForceTargetWear(actor, target, capAp)));
            }
            if (opts.Count > 0)
                Find.WindowStack?.Add(new FloatMenu(opts));
        });
    }

    static string ValidateForceDressTarget(Pawn actor, Pawn target, Apparel ap)
    {
        if (ap == null || ap.Destroyed) return "BodyFluid.NanoUnreachable".Translate();
        if (target.apparel.WouldReplaceLockedApparel(ap))
            return "WouldReplaceLockedApparel".Translate().CapitalizeFirst();
        if (!ApparelUtility.HasPartsToWear(target, ap.def))
            return "CannotWearBecauseOfMissingBodyParts".Translate().CapitalizeFirst();
        if (!EquipmentUtility.CanEquip(ap, target, out string cantReason))
            return cantReason;
        if (AccessGate.IsProducerHololockedApparel(ap, out Pawn prod) && actor != prod)
            return "BodyFluid.WearProducerOnly".Translate(ap.LabelCap, prod.LabelShort);
        bool genital = NanoBodysuitUtility.IsNanoSuit(ap)
            || ap.TryGetComp<Comp_PortableGenitalPumpBase>() != null
            || ap.TryGetComp<Comp_Catheter>() != null;
        if (!AccessGate.PassesForcedDressLists(actor, target, genital, out string listFail))
            return (listFail ?? "BodyFluid.FailNotOnMilkList").Translate(target.LabelShort);
        return null;
    }

    static void StartVanillaForceTargetWear(Pawn actor, Pawn target, Apparel apparel)
    {
        if (actor == null || target == null || apparel == null || apparel.Destroyed) return;
        Apparel toWear = apparel;

        // 若衣物在 A 背包里，先原版 TryDrop 到脚边，再走原版 JobDefOf.ForceTargetWear
        if (actor.inventory?.innerContainer?.Contains(apparel) == true)
        {
            if (!actor.inventory.innerContainer.TryDrop(apparel, actor.Position, actor.Map, ThingPlaceMode.Near, out Thing dropped)
                || dropped is not Apparel droppedAp || !droppedAp.Spawned)
            {
                Messages.Message("BodyFluid.NanoUnreachable".Translate(), actor, MessageTypeDefOf.RejectInput, false);
                return;
            }
            toWear = droppedAp;
        }

        toWear.SetForbidden(false);
        Job job = JobMaker.MakeJob(JobDefOf.ForceTargetWear, target, toWear);
        actor.jobs?.TryTakeOrderedJob(job, JobTag.Misc);
    }

    static void TryAddRemoveOption(
        List<FloatMenuOption> list,
        Pawn actor,
        Pawn target,
        Apparel ap,
        bool canTouch,
        bool armbinder,
        bool mutualBlocked,
        bool isSelf)
    {
        Comp_LockableApparel lc = ap.TryGetComp<Comp_LockableApparel>();
        if (lc == null || !lc.IsLocked) return;

        bool hasPhysical = RjwBondageHelper.HasMatchingPhysicalHolokey(actor, ap);
        bool hasNeural = NeuralKeyringUtility.HasKey(actor, lc.LockKey);
        if (!hasPhysical && !hasNeural) return;

        if (!hasPhysical && hasNeural)
        {
            list.Add(new FloatMenuOption("BodyFluid.Lock.BrainKeyNoDirectUnlock".Translate(ap.LabelCap), null));
            return;
        }

        string label = isSelf
            ? "BodyFluid.NanoMenu.UndressSelfItem".Translate(ap.LabelCap)
            : "BodyFluid.NanoMenu.UndressOtherItem".Translate(target.LabelShort, ap.LabelCap);
        if (armbinder)
        {
            list.Add(new FloatMenuOption($"{label} ({"BodyFluid.FailArmbinderHolokey".Translate()})", null));
            return;
        }
        if (mutualBlocked && !isSelf)
        {
            list.Add(new FloatMenuOption($"{label} ({"BodyFluid.SiblingBond.RejectUnlockOnlyYou".Translate()} — {"BodyFluid.AccessFixMutual".Translate()})", null));
            return;
        }
        if (!isSelf && !canTouch)
        {
            list.Add(new FloatMenuOption($"{label} ({"BodyFluid.NanoUnreachable".Translate()})", null));
            return;
        }

        string modeTag = isSelf ? "" : $" ({"BodyFluid.MapLockModeWalk".Translate()})";
        Comp_LockableApparel capLc = lc;
        list.Add(new FloatMenuOption(label + modeTag, () =>
        {
            void DoRemove()
            {
                if (capLc.UnlockAndRemove(actor, usedPhysicalKey: null, dropApparel: true, allowNeuralKey: false))
                    Window_ProducerRestrictions.NotifyStateChanged(target);
            }
            if (isSelf)
                DoRemove();
            else if (JobDriver_KeyholderAdjustGear.QueueAction(actor, target, DoRemove))
                Messages.Message("BodyFluid.FluidAccessQueuedKeyholder".Translate(actor.LabelShort), target, MessageTypeDefOf.NeutralEvent, false);
            else
                Messages.Message("BodyFluid.NanoUnreachable".Translate(), target, MessageTypeDefOf.RejectInput, false);
        }));
    }

    static List<FloatMenuOption> BuildNanoControlRootOptions(
        Pawn actor,
        Pawn target,
        Comp_NanoBodysuit nano,
        bool isSelf,
        bool showLockToggles,
        bool armbinder,
        bool canTouch)
    {
        var root = new List<FloatMenuOption>(2);
        var partOpts = new List<FloatMenuOption>(5);

        if (nano.HasOpeningCapability(NanoOpeningFlags.Breasts))
        {
            AddPartFolder(partOpts, "BodyFluid.FluidAccessFuncBreasts".Translate(),
                locked: nano.BreastsLocked, isSelf, showLockToggles,
                () => BuildBreastMenu(actor, target, nano, isSelf, showLockToggles, armbinder, canTouch));
        }

        if (nano.HasOpeningCapability(NanoOpeningFlags.Genitals))
        {
            AddPartFolder(partOpts, "BodyFluid.FluidAccessFuncGenitals".Translate(),
                locked: nano.GenitalsLocked, isSelf, showLockToggles,
                () => BuildGenitalMenu(actor, target, nano, isSelf, showLockToggles, armbinder, canTouch));
        }

        if (nano.HasOpeningCapability(NanoOpeningFlags.Urethra))
        {
            AddPartFolder(partOpts, "BodyFluid.FluidAccessFuncBladder".Translate(),
                locked: nano.UrethraLocked, isSelf, showLockToggles,
                () => BuildUrethraMenu(actor, target, nano, isSelf, showLockToggles, armbinder, canTouch));
        }

        if (nano.HasOpeningCapability(NanoOpeningFlags.Anus))
        {
            AddPartFolder(partOpts, "BodyFluid.FluidAccessFuncAnus".Translate(),
                locked: nano.AnusLocked, isSelf, showLockToggles,
                () => BuildAnusMenu(actor, target, nano, isSelf, showLockToggles, armbinder, canTouch));
        }

        if (nano.HasOpeningCapability(NanoOpeningFlags.Head))
        {
            AddPartFolder(partOpts, "BodyFluid.NanoMenu.HeadGroup".Translate(),
                locked: nano.HoodLocked, isSelf, showLockToggles,
                () => BuildHeadMenu(actor, target, nano, isSelf, showLockToggles, armbinder, canTouch));
        }

        if (partOpts.Count > 0)
            root.Add(new FloatMenuOption("BodyFluid.NanoMenu.PartLocksGroup".Translate() + " ▸",
                () => Find.WindowStack?.Add(new FloatMenu(partOpts))));

        if (nano.HasFormControls)
        {
            AddPartFolder(root, "BodyFluid.NanoMenu.FormGroup".Translate(),
                locked: nano.FormLocked, isSelf, showLockToggles,
                () => BuildFormMenu(actor, target, nano, isSelf, showLockToggles, armbinder, canTouch));
        }

        return root;
    }

    static void AddPartFolder(
        List<FloatMenuOption> parent,
        string partName,
        bool locked,
        bool isSelf,
        bool showLockToggles,
        Func<List<FloatMenuOption>> buildChildren)
    {
        if (isSelf && locked && !showLockToggles)
        {
            parent.Add(new FloatMenuOption("BodyFluid.NanoMenu.LockedGroupTag".Translate(partName), null));
            return;
        }
        parent.Add(new FloatMenuOption(partName + " ▸", () =>
        {
            var children = buildChildren();
            if (children != null && children.Count > 0)
                Find.WindowStack?.Add(new FloatMenu(children));
        }));
    }

    static FloatMenuOption MakeActionOption(
        string label,
        Pawn actor,
        Pawn target,
        UnifiedBodyPort port,
        bool isSelf,
        bool armbinder,
        bool canTouch,
        bool requireMasterKey,
        Action apply)
    {
        bool canRemote = !isSelf && BodyPortResolver.IsRemoteControlAllowed(actor, target, port);
        if (armbinder && !canRemote)
            return new FloatMenuOption($"{label} ({"BodyFluid.FailArmbinderHands".Translate()})", null);
        if (!isSelf && !canRemote && !canTouch)
            return new FloatMenuOption($"{label} ({"BodyFluid.NanoUnreachable".Translate()})", null);

        string modeTag = isSelf ? "" : (canRemote
            ? $" ({"BodyFluid.MapLockModeRemote".Translate()})"
            : $" ({"BodyFluid.MapLockModeWalk".Translate()})");

        return new FloatMenuOption(label + modeTag, () =>
        {
            AccessExecutor.TryExecuteConfigure(new AccessRequest
            {
                Actor = actor,
                Target = target,
                TargetPorts = port,
                Intent = AccessIntent.Configure,
                NeedsHands = true,
                RequireMasterLockKey = requireMasterKey
            }, () =>
            {
                apply();
                Window_ProducerRestrictions.NotifyStateChanged(target);
            }, out _);
        });
    }

    static List<FloatMenuOption> BuildBreastMenu(Pawn actor, Pawn target, Comp_NanoBodysuit nano, bool isSelf, bool showLockToggles, bool armbinder, bool canTouch)
    {
        var opts = new List<FloatMenuOption>(6);
        if (showLockToggles && nano.IsHololocked)
        {
            string lkLabel = (nano.BreastsLocked ? "BodyFluid.NanoMenu.Unlock" : "BodyFluid.NanoMenu.Lock").Translate();
            opts.Add(MakeActionOption(lkLabel, actor, target, UnifiedBodyPort.Breasts, isSelf, armbinder, canTouch, true,
                () => nano.SetBreastsLocked(!nano.BreastsLocked)));
        }

        string openLabel = (nano.OpenBreasts ? "BodyFluid.NanoMenu.CloseOrifice" : "BodyFluid.NanoMenu.OpenOrifice").Translate();
        opts.Add(MakeActionOption(openLabel, actor, target, UnifiedBodyPort.Breasts, isSelf, armbinder, canTouch, false,
            () =>
            {
                if (!nano.SetOpening(breasts: !nano.OpenBreasts, byKeyholder: showLockToggles || !nano.BreastsLocked, actor: actor))
                    Messages.Message("BodyFluid.NanoMenu.CloseBlockedByLockedExternal".Translate(), target, MessageTypeDefOf.RejectInput, false);
            }));

        if (nano.IsBodyLayerActive && !nano.OpenBreasts && nano.HasPumpCapability(NanoPumpFlags.Breast))
        {
            bool isOn = nano.BreastPumpMode != NanoPumpMode.Off;
            string pToggle = (isOn ? "BodyFluid.NanoMenu.BuiltInPumpOff" : "BodyFluid.NanoMenu.BuiltInPumpOn").Translate();
            opts.Add(MakeActionOption(pToggle, actor, target, UnifiedBodyPort.Breasts, isSelf, armbinder, canTouch, false,
                () => nano.SetBreastPumpEnabled(!isOn, byKeyholder: showLockToggles || !nano.BreastsLocked)));

            if (isOn)
            {
                PumpIntensityTier cur = Comp_NanoBodysuit.ToIntensityTier(nano.BreastPumpMode);
                opts.Add(BuildTierSubmenu("BodyFluid.NanoMenu.BuiltInPumpTier".Translate(Comp_NanoBodysuit.PumpTierLabel(cur)),
                    cur, actor, target, UnifiedBodyPort.Breasts, isSelf, armbinder, canTouch,
                    tier => nano.SetBreastPumpMode(Comp_NanoBodysuit.ToNanoMode(tier), byKeyholder: showLockToggles || !nano.BreastsLocked)));
            }
        }

        // 外置便携吸乳器（仅实际穿戴时显示）
        var worn = target.apparel?.WornApparel;
        if (worn != null)
        {
            for (int i = 0; i < worn.Count; i++)
            {
                Apparel ap = worn[i];
                if (ap == null || NanoBodysuitUtility.IsNanoSuit(ap)) continue;
                Comp_PortableBreastPump bp = ap.TryGetComp<Comp_PortableBreastPump>();
                if (bp == null) continue;
                AddExternalPumpFolder(opts, ap, bp.AutoPump, bp.Intensity, actor, target, UnifiedBodyPort.Breasts, isSelf, armbinder, canTouch,
                    on => bp.SetAutoPump(on, byKeyholder: true),
                    tier => bp.SetIntensityTier(tier, byKeyholder: true));
            }
        }

        AddAbsorbSwapControls(opts, actor, target, genital: false, isSelf, armbinder, canTouch);
        return opts;
    }

    static List<FloatMenuOption> BuildGenitalMenu(Pawn actor, Pawn target, Comp_NanoBodysuit nano, bool isSelf, bool showLockToggles, bool armbinder, bool canTouch)
    {
        var opts = new List<FloatMenuOption>(7);
        if (showLockToggles && nano.IsHololocked)
        {
            string lkLabel = (nano.GenitalsLocked ? "BodyFluid.NanoMenu.Unlock" : "BodyFluid.NanoMenu.Lock").Translate();
            opts.Add(MakeActionOption(lkLabel, actor, target, UnifiedBodyPort.Genitals, isSelf, armbinder, canTouch, true,
                () => nano.SetGenitalsLocked(!nano.GenitalsLocked)));
        }

        string openLabel = (nano.OpenGenitals ? "BodyFluid.NanoMenu.CloseOrifice" : "BodyFluid.NanoMenu.OpenOrifice").Translate();
        opts.Add(MakeActionOption(openLabel, actor, target, UnifiedBodyPort.Genitals, isSelf, armbinder, canTouch, false,
            () =>
            {
                if (!nano.SetOpening(genitals: !nano.OpenGenitals, byKeyholder: showLockToggles || !nano.GenitalsLocked, actor: actor))
                    Messages.Message("BodyFluid.NanoMenu.CloseBlockedByLockedExternal".Translate(), target, MessageTypeDefOf.RejectInput, false);
            }));

        if (nano.IsBodyLayerActive && !nano.OpenGenitals && (nano.HasPumpCapability(NanoPumpFlags.Cum) || nano.HasPumpCapability(NanoPumpFlags.Vagina)))
        {
            bool isOn = nano.GenitalPumpMode != NanoPumpMode.Off;
            string pToggle = (isOn ? "BodyFluid.NanoMenu.BuiltInPumpOff" : "BodyFluid.NanoMenu.BuiltInPumpOn").Translate();
            opts.Add(MakeActionOption(pToggle, actor, target, UnifiedBodyPort.Genitals, isSelf, armbinder, canTouch, false,
                () => nano.SetGenitalPumpEnabled(!isOn, byKeyholder: showLockToggles || !nano.GenitalsLocked)));

            if (isOn)
            {
                PumpIntensityTier cur = Comp_NanoBodysuit.ToIntensityTier(nano.GenitalPumpMode);
                opts.Add(BuildTierSubmenu("BodyFluid.NanoMenu.BuiltInPumpTier".Translate(Comp_NanoBodysuit.PumpTierLabel(cur)),
                    cur, actor, target, UnifiedBodyPort.Genitals, isSelf, armbinder, canTouch,
                    tier => nano.SetGenitalPumpMode(Comp_NanoBodysuit.ToNanoMode(tier), byKeyholder: showLockToggles || !nano.GenitalsLocked)));
            }
        }

        if (nano.IsBodyLayerActive && !nano.OpenGenitals && nano.HasPlugCapability(NanoPlugFlags.Vagina)
            && BodyPortResolver.IsPortPhysicallyPresent(target, UnifiedBodyPort.Vagina))
        {
            string vpLabel = (nano.VaginalPlugWorn ? "BodyFluid.UiVaginalPlugRemove" : "BodyFluid.UiVaginalPlugWear").Translate();
            opts.Add(MakeActionOption(vpLabel, actor, target, UnifiedBodyPort.Vagina, isSelf, armbinder, canTouch, false,
                () => nano.SetVaginalPlugWorn(!nano.VaginalPlugWorn, byKeyholder: showLockToggles || !nano.GenitalsLocked)));
        }

        var worn = target.apparel?.WornApparel;
        if (worn != null)
        {
            for (int i = 0; i < worn.Count; i++)
            {
                Apparel ap = worn[i];
                if (ap == null || NanoBodysuitUtility.IsNanoSuit(ap)) continue;
                Comp_PortableGenitalPumpBase gp = ap.TryGetComp<Comp_PortableGenitalPumpBase>();
                if (gp == null) continue;
                UnifiedBodyPort port = ap.TryGetComp<Comp_PortableCumPump>() != null ? UnifiedBodyPort.Penis : UnifiedBodyPort.Vagina;
                AddExternalPumpFolder(opts, ap, gp.AutoPump, gp.Intensity, actor, target, port, isSelf, armbinder, canTouch,
                    on => gp.SetAutoPump(on, byKeyholder: true),
                    tier => gp.SetIntensityTier(tier, byKeyholder: true));
            }
        }

        AddChastityCageControls(opts, actor, target, isSelf, armbinder, canTouch);
        AddAbsorbSwapControls(opts, actor, target, genital: true, isSelf, armbinder, canTouch);
        return opts;
    }

    static List<FloatMenuOption> BuildUrethraMenu(Pawn actor, Pawn target, Comp_NanoBodysuit nano, bool isSelf, bool showLockToggles, bool armbinder, bool canTouch)
    {
        var opts = new List<FloatMenuOption>(7);
        if (showLockToggles && nano.IsHololocked)
        {
            string lkLabel = (nano.UrethraLocked ? "BodyFluid.NanoMenu.Unlock" : "BodyFluid.NanoMenu.Lock").Translate();
            opts.Add(MakeActionOption(lkLabel, actor, target, UnifiedBodyPort.Urethra, isSelf, armbinder, canTouch, true,
                () => nano.SetUrethraLocked(!nano.UrethraLocked)));
        }

        string openLabel = (nano.OpenUrethra ? "BodyFluid.NanoMenu.CloseOrifice" : "BodyFluid.NanoMenu.OpenOrifice").Translate();
        opts.Add(MakeActionOption(openLabel, actor, target, UnifiedBodyPort.Urethra, isSelf, armbinder, canTouch, false,
            () =>
            {
                if (!nano.SetOpening(urethra: !nano.OpenUrethra, byKeyholder: showLockToggles || !nano.UrethraLocked, actor: actor))
                    Messages.Message("BodyFluid.NanoMenu.CloseBlockedByLockedExternal".Translate(), target, MessageTypeDefOf.RejectInput, false);
            }));

        if (nano.IsBodyLayerActive && !nano.OpenUrethra && nano.HasBuiltInCatheter)
        {
            string cLabel = (nano.CatheterValveOpen ? "BodyFluid.NanoMenu.BuiltInCatheterOff" : "BodyFluid.NanoMenu.BuiltInCatheterOn").Translate();
            opts.Add(MakeActionOption(cLabel, actor, target, UnifiedBodyPort.Urethra, isSelf, armbinder, canTouch, false,
                () => nano.SetCatheterValveOpen(!nano.CatheterValveOpen, byKeyholder: showLockToggles || !nano.UrethraLocked)));
        }

        Comp_Catheter extCath = CatheterUtility.GetWornCatheterComp(target);
        if (extCath != null)
        {
            bool extLocked = Comp_LockableApparel.IsLockedApparel(extCath.Apparel);
            bool hasExtKey = !extLocked || RjwBondageHelper.HasMatchingHolokey(actor, extCath.Apparel);
            string ecLabel = (extCath.ValveOpen ? "BodyFluid.NanoMenu.ExternalCatheterOff" : "BodyFluid.NanoMenu.ExternalCatheterOn").Translate();
            if (!hasExtKey)
                opts.Add(new FloatMenuOption("BodyFluid.NanoMenu.LockedGroupTag".Translate(ecLabel), null));
            else
                opts.Add(MakeActionOption(ecLabel, actor, target, UnifiedBodyPort.Urethra, isSelf, armbinder, canTouch, false,
                    () => extCath.SetValveOpen(!extCath.ValveOpen)));
        }

        AddSterileBagControls(opts, actor, target, nano, isSelf, armbinder, canTouch);
        AddCatheterLinkControls(opts, actor, target, isSelf, armbinder, canTouch);
        return opts;
    }

    static List<FloatMenuOption> BuildAnusMenu(Pawn actor, Pawn target, Comp_NanoBodysuit nano, bool isSelf, bool showLockToggles, bool armbinder, bool canTouch)
    {
        var opts = new List<FloatMenuOption>(4);
        if (showLockToggles && nano.IsHololocked)
        {
            string lkLabel = (nano.AnusLocked ? "BodyFluid.NanoMenu.Unlock" : "BodyFluid.NanoMenu.Lock").Translate();
            opts.Add(MakeActionOption(lkLabel, actor, target, UnifiedBodyPort.Anus, isSelf, armbinder, canTouch, true,
                () => nano.SetAnusLocked(!nano.AnusLocked)));
        }

        string openLabel = (nano.OpenAnus ? "BodyFluid.NanoMenu.CloseOrifice" : "BodyFluid.NanoMenu.OpenOrifice").Translate();
        opts.Add(MakeActionOption(openLabel, actor, target, UnifiedBodyPort.Anus, isSelf, armbinder, canTouch, false,
            () =>
            {
                if (!nano.SetOpening(anus: !nano.OpenAnus, byKeyholder: showLockToggles || !nano.AnusLocked, actor: actor))
                    Messages.Message("BodyFluid.NanoMenu.CloseBlockedByLockedExternal".Translate(), target, MessageTypeDefOf.RejectInput, false);
            }));

        if (nano.IsBodyLayerActive && !nano.OpenAnus && nano.HasPlugCapability(NanoPlugFlags.Anus) && NanoBodysuitUtility.PluggedDef != null)
        {
            string plugLabel = (nano.PlugWorn ? "BodyFluid.NanoPlugRemoveBtn" : "BodyFluid.NanoPlugWearBtn").Translate();
            opts.Add(MakeActionOption(plugLabel, actor, target, UnifiedBodyPort.Anus, isSelf, armbinder, canTouch, false,
                () => nano.SetPlugWorn(!nano.PlugWorn, byKeyholder: showLockToggles || !nano.AnusLocked)));
        }

        return opts;
    }

    static List<FloatMenuOption> BuildHeadMenu(Pawn actor, Pawn target, Comp_NanoBodysuit nano, bool isSelf, bool showLockToggles, bool armbinder, bool canTouch)
    {
        var opts = new List<FloatMenuOption>(5);
        if (showLockToggles && nano.IsHololocked)
        {
            string lkLabel = (nano.HoodLocked ? "BodyFluid.NanoMenu.Unlock" : "BodyFluid.NanoMenu.Lock").Translate();
            opts.Add(MakeActionOption(lkLabel, actor, target, UnifiedBodyPort.Head, isSelf, armbinder, canTouch, true,
                () => nano.SetHoodLocked(!nano.HoodLocked)));
        }

        if (nano.HasHoodMorph)
        {
            opts.Add(new FloatMenuOption("BodyFluid.NanoMenu.HoodForm".Translate(Comp_NanoBodysuit.HoodLabel(nano.HoodForm)) + " ▸", () =>
            {
                NanoHoodForm[] forms = { NanoHoodForm.None, NanoHoodForm.Hood, NanoHoodForm.Cat, NanoHoodForm.Glory };
                var sub = new List<FloatMenuOption>(forms.Length);
                for (int i = 0; i < forms.Length; i++)
                {
                    NanoHoodForm f = forms[i];
                    string prefix = nano.HoodForm == f ? "● " : "○ ";
                    sub.Add(MakeActionOption(prefix + Comp_NanoBodysuit.HoodLabel(f), actor, target, UnifiedBodyPort.Head, isSelf, armbinder, canTouch, false,
                        () =>
                        {
                            if (!nano.SetHoodForm(f, ai: false, byKeyholder: showLockToggles || !nano.HoodLocked, actor: actor))
                                Messages.Message("BodyFluid.NanoMenu.CloseBlockedByLockedExternal".Translate(), target, MessageTypeDefOf.RejectInput, false);
                        }));
                }
                Find.WindowStack?.Add(new FloatMenu(sub));
            }));
        }

        if (nano.HoodForm != NanoHoodForm.None && LatexApparelVisualCache.UsesRuntimeNanoStyle(nano.Suit?.def))
        {
            opts.Add(new FloatMenuOption("BodyFluid.NanoMenu.HoodStyle".Translate(Comp_NanoBodysuit.StyleLabel(nano.HoodStyle)) + " ▸", () =>
            {
                NanoVisualStyle[] styles = { NanoVisualStyle.Base, NanoVisualStyle.Transparent, NanoVisualStyle.Invisible, NanoVisualStyle.Obsidian };
                var sub = new List<FloatMenuOption>(styles.Length);
                for (int i = 0; i < styles.Length; i++)
                {
                    NanoVisualStyle st = styles[i];
                    string prefix = nano.HoodStyle == st ? "● " : "○ ";
                    sub.Add(MakeActionOption(prefix + Comp_NanoBodysuit.StyleLabel(st), actor, target, UnifiedBodyPort.Head, isSelf, armbinder, canTouch, false,
                        () => nano.SetHoodStyle(st, byKeyholder: showLockToggles || !nano.HoodLocked)));
                }
                Find.WindowStack?.Add(new FloatMenu(sub));
            }));
        }

        return opts;
    }

    static FloatMenuOption MakeFormActionOption(
        string label,
        Pawn actor,
        Pawn target,
        Comp_NanoBodysuit nano,
        bool isSelf,
        bool armbinder,
        bool canTouch,
        bool isLockToggle,
        Action apply)
    {
        bool canRemote = !isSelf && LatexAssimilationSystem.CanProducerRemoteControl(actor, target);
        bool hasSuitKey = nano?.Suit != null && RjwBondageHelper.HasMatchingHolokey(actor, nano.Suit);
        if (armbinder && !canRemote)
            return new FloatMenuOption($"{label} ({"BodyFluid.FailArmbinderHands".Translate()})", null);
        if (!isSelf && BodyPortResolver.IsBlockedBySiblingMutualLock(actor, target, isEmergency: false))
            return new FloatMenuOption($"{label} ({"BodyFluid.SiblingBond.RejectUnlockOnlyYou".Translate()} — {"BodyFluid.AccessFixMutual".Translate()})", null);
        if (!isSelf && !canRemote && !canTouch)
            return new FloatMenuOption($"{label} ({"BodyFluid.NanoUnreachable".Translate()})", null);

        string modeTag = isSelf ? "" : (canRemote
            ? $" ({"BodyFluid.MapLockModeRemote".Translate()})"
            : $" ({"BodyFluid.MapLockModeWalk".Translate()})");

        return new FloatMenuOption(label + modeTag, () =>
        {
            bool allowed = isLockToggle
                ? (hasSuitKey || canRemote)
                : (!nano.FormLocked || hasSuitKey || canRemote);
            if (!allowed)
            {
                Messages.Message("BodyFluid.NanoSuitBodyLocked".Translate(), target, MessageTypeDefOf.RejectInput, false);
                return;
            }
            void DoApply()
            {
                apply();
                Window_ProducerRestrictions.NotifyStateChanged(target);
            }
            if (isSelf || canRemote)
                DoApply();
            else if (JobDriver_KeyholderAdjustGear.QueueAction(actor, target, DoApply))
                Messages.Message("BodyFluid.FluidAccessQueuedKeyholder".Translate(actor.LabelShort), target, MessageTypeDefOf.NeutralEvent, false);
            else
                Messages.Message("BodyFluid.NanoUnreachable".Translate(), target, MessageTypeDefOf.RejectInput, false);
        });
    }

    static List<FloatMenuOption> BuildFormMenu(Pawn actor, Pawn target, Comp_NanoBodysuit nano, bool isSelf, bool showLockToggles, bool armbinder, bool canTouch)
    {
        var opts = new List<FloatMenuOption>(4);
        if (showLockToggles && nano.IsHololocked)
        {
            string lkLabel = (nano.FormLocked ? "BodyFluid.NanoMenu.Unlock" : "BodyFluid.NanoMenu.Lock").Translate();
            opts.Add(MakeFormActionOption(lkLabel, actor, target, nano, isSelf, armbinder, canTouch, isLockToggle: true,
                () => nano.SetFormLocked(!nano.FormLocked)));
        }

        if (nano.IsFullBodyMorph)
        {
            opts.Add(new FloatMenuOption("BodyFluid.NanoMenu.BodyForm".Translate(Comp_NanoBodysuit.BodyLabel(nano.BodyForm)) + " ▸", () =>
            {
                NanoBodyForm[] forms = { NanoBodyForm.None, NanoBodyForm.Harness, NanoBodyForm.Suit };
                var sub = new List<FloatMenuOption>(forms.Length);
                bool anyPartLocked = nano.AnyBodyPartLocked;
                for (int i = 0; i < forms.Length; i++)
                {
                    NanoBodyForm f = forms[i];
                    string prefix = nano.BodyForm == f ? "● " : "○ ";
                    if (f == NanoBodyForm.None && anyPartLocked)
                    {
                        sub.Add(new FloatMenuOption($"{prefix}{Comp_NanoBodysuit.BodyLabel(f)} ({"BodyFluid.NanoMenu.RetractBlockedByPartLock".Translate()})", null));
                        continue;
                    }
                    sub.Add(MakeFormActionOption(prefix + Comp_NanoBodysuit.BodyLabel(f), actor, target, nano, isSelf, armbinder, canTouch, isLockToggle: false,
                        () =>
                        {
                            if (!nano.SetBodyForm(f, ai: false, byKeyholder: showLockToggles || !nano.FormLocked, actor: actor))
                                Messages.Message("BodyFluid.NanoMenu.CloseBlockedByLockedExternal".Translate(), target, MessageTypeDefOf.RejectInput, false);
                        }));
                }
                Find.WindowStack?.Add(new FloatMenu(sub));
            }));
            if (nano.HasRobeMorph)
            {
                string robeLabel = nano.RobeWorn
                    ? "BodyFluid.NanoMenu.RobeOff".Translate()
                    : "BodyFluid.NanoMenu.RobeOn".Translate();
                opts.Add(MakeFormActionOption(robeLabel, actor, target, nano, isSelf, armbinder, canTouch, isLockToggle: false,
                    () =>
                    {
                        if (!nano.SetRobeWorn(!nano.RobeWorn, ai: false, byKeyholder: showLockToggles || !nano.FormLocked, actor: actor))
                            Messages.Message("BodyFluid.NanoMenu.CloseBlockedByLockedExternal".Translate(), target, MessageTypeDefOf.RejectInput, false);
                    }));
            }
        }

        if (LatexApparelVisualCache.UsesRuntimeNanoStyle(nano.Suit?.def))
        {
            opts.Add(new FloatMenuOption("BodyFluid.NanoMenu.BodyStyle".Translate(Comp_NanoBodysuit.StyleLabel(nano.BodyStyle)) + " ▸", () =>
            {
                NanoVisualStyle[] styles = LatexApparelVisualCache.UsesFullNanoStyleMenu(nano.Suit?.def)
                    ? new[] { NanoVisualStyle.Base, NanoVisualStyle.Transparent, NanoVisualStyle.Invisible, NanoVisualStyle.Obsidian }
                    : new[] { NanoVisualStyle.Obsidian, NanoVisualStyle.Transparent };
                var sub = new List<FloatMenuOption>(styles.Length);
                for (int i = 0; i < styles.Length; i++)
                {
                    NanoVisualStyle st = styles[i];
                    string prefix = nano.BodyStyle == st ? "● " : "○ ";
                    sub.Add(MakeFormActionOption(prefix + Comp_NanoBodysuit.StyleLabel(st), actor, target, nano, isSelf, armbinder, canTouch, isLockToggle: false,
                        () => nano.SetBodyStyle(st, byKeyholder: showLockToggles || !nano.FormLocked)));
                }
                Find.WindowStack?.Add(new FloatMenu(sub));
            }));
        }

        return opts;
    }

    static void AddExternalPumpFolder(
        List<FloatMenuOption> opts,
        Apparel pumpApparel,
        bool isOn,
        PumpIntensityTier curTier,
        Pawn actor,
        Pawn target,
        UnifiedBodyPort port,
        bool isSelf,
        bool armbinder,
        bool canTouch,
        Action<bool> setOn,
        Action<PumpIntensityTier> setTier)
    {
        bool locked = Comp_LockableApparel.IsLockedApparel(pumpApparel);
        bool hasKey = !locked || RjwBondageHelper.HasMatchingHolokey(actor, pumpApparel)
            || BodyPortResolver.IsRemoteControlAllowed(actor, target, port);
        string title = "BodyFluid.NanoMenu.ExternalPump".Translate(pumpApparel.LabelShortCap);
        if (!hasKey)
        {
            opts.Add(new FloatMenuOption("BodyFluid.NanoMenu.LockedGroupTag".Translate(title), null));
            return;
        }
        opts.Add(new FloatMenuOption(title + " ▸", () =>
        {
            var sub = new List<FloatMenuOption>(2)
            {
                MakeActionOption((isOn ? "BodyFluid.NanoMenu.PumpOff" : "BodyFluid.NanoMenu.PumpOn").Translate(),
                    actor, target, port, isSelf, armbinder, canTouch, false, () => setOn(!isOn))
            };
            if (isOn)
            {
                sub.Add(BuildTierSubmenu("BodyFluid.NanoMenu.PumpTier".Translate(Comp_NanoBodysuit.PumpTierLabel(curTier)),
                    curTier, actor, target, port, isSelf, armbinder, canTouch, setTier));
            }
            Find.WindowStack?.Add(new FloatMenu(sub));
        }));
    }

    static FloatMenuOption BuildTierSubmenu(
        string title,
        PumpIntensityTier current,
        Pawn actor,
        Pawn target,
        UnifiedBodyPort port,
        bool isSelf,
        bool armbinder,
        bool canTouch,
        Action<PumpIntensityTier> setter)
    {
        return new FloatMenuOption(title + " ▸", () =>
        {
            PumpIntensityTier[] tiers = { PumpIntensityTier.Gentle, PumpIntensityTier.Basic, PumpIntensityTier.Strong };
            var sub = new List<FloatMenuOption>(3);
            for (int i = 0; i < tiers.Length; i++)
            {
                PumpIntensityTier t = tiers[i];
                string prefix = current == t ? "● " : "○ ";
                sub.Add(MakeActionOption(prefix + Comp_NanoBodysuit.PumpTierLabel(t),
                    actor, target, port, isSelf, armbinder, canTouch, false, () => setter(t)));
            }
            Find.WindowStack?.Add(new FloatMenu(sub));
        });
    }

    static void AddSterileBagControls(
        List<FloatMenuOption> opts,
        Pawn actor,
        Pawn target,
        Comp_NanoBodysuit nano,
        bool isSelf,
        bool armbinder,
        bool canTouch)
    {
        bool hasCath = CatheterUtility.TryGetActiveCatheter(target, out _, out _, out Thing attachedBag, out BagHangPosition hangPos);
        if (attachedBag == null && nano?.AttachedSterileBag != null)
            attachedBag = nano.AttachedSterileBag;

        if (attachedBag != null && !attachedBag.Destroyed)
        {
            Comp_SterileBag bc = attachedBag.TryGetComp<Comp_SterileBag>();
            int capMl = bc != null ? Mathf.RoundToInt(bc.TotalCapacityMl) : Mathf.RoundToInt(Comp_SterileBag.CapacityMl);
            int curMl = bc != null ? Mathf.RoundToInt(bc.Amount * bc.TotalCapacityMl) : 0;
            opts.Add(MakeActionOption("BodyFluid.NanoMenu.BagDetach".Translate(curMl, capMl),
                actor, target, UnifiedBodyPort.Urethra, isSelf, armbinder, canTouch, false, () =>
                {
                    Thing detached = CatheterUtility.TryDetachBag(target, byKeyholder: true);
                    if (detached == null && nano?.AttachedSterileBag != null)
                        detached = nano.DetachSterileBag();
                    if (detached != null)
                        CatheterUtility.MoveBagToWearerInventory(target, detached, dropNearIfFull: true);
                }));

            string highMark = hangPos == BagHangPosition.HighInfuse ? "● " : "○ ";
            string lowMark = hangPos == BagHangPosition.LowDrain ? "● " : "○ ";
            opts.Add(MakeActionOption(highMark + "BodyFluid.NanoMenu.BagHangHigh".Translate(),
                actor, target, UnifiedBodyPort.Urethra, isSelf, armbinder, canTouch, false, () =>
                {
                    CatheterUtility.TrySetHang(target, BagHangPosition.HighInfuse, byKeyholder: true);
                }));
            opts.Add(MakeActionOption(lowMark + "BodyFluid.NanoMenu.BagHangLow".Translate(),
                actor, target, UnifiedBodyPort.Urethra, isSelf, armbinder, canTouch, false, () =>
                {
                    CatheterUtility.TrySetHang(target, BagHangPosition.LowDrain, byKeyholder: true);
                }));
            return;
        }

        bool canAttach = hasCath
            || (nano != null && nano.HasBuiltInCatheter && nano.IsBodyLayerActive)
            || Comp_PortableBreastPump.GetWornBreastPump(target) != null
            || Comp_PortableGenitalPumpBase.GetWornGenitalPump(target, lockedOnly: false) != null
            || GameComponent_AnalSterileBag.HasInterface(target);
        if (!canAttach) return;

        string attachLabel = "BodyFluid.NanoMenu.BagAttach".Translate();
        bool canRemote = !isSelf && BodyPortResolver.IsRemoteControlAllowed(actor, target, UnifiedBodyPort.Urethra);
        if (armbinder && !canRemote)
        {
            opts.Add(new FloatMenuOption($"{attachLabel} ({"BodyFluid.FailArmbinderHands".Translate()})", null));
            return;
        }
        opts.Add(new FloatMenuOption(attachLabel, () =>
        {
            Thing bag = FindAvailableSterileBag(actor, target, out bool fromMapGround);
            if (bag == null)
            {
                Messages.Message("BodyFluid.SterileBagNoneAvailable".Translate(), target, MessageTypeDefOf.RejectInput, false);
                return;
            }

            void AttachNow(Thing b)
            {
                if (b == null || b.Destroyed || target.Dead || target.Destroyed) return;
                if (b.Spawned) b.DeSpawn();
                if (!CatheterUtility.TryAttachBag(target, b, byKeyholder: true, out string fail))
                {
                    if (target.Map != null && b.holdingOwner == null)
                        GenPlace.TryPlaceThing(b, target.Position, target.Map, ThingPlaceMode.Near);
                    if (!fail.NullOrEmpty())
                        Messages.Message(fail, target, MessageTypeDefOf.RejectInput, false);
                }
                else
                {
                    CatheterLinkUtility.NotifyManualBagAttach(target);
                }
                Window_ProducerRestrictions.NotifyStateChanged(target);
            }

            if (!fromMapGround)
            {
                AccessExecutor.TryExecuteConfigure(new AccessRequest
                {
                    Actor = actor,
                    Target = target,
                    TargetPorts = UnifiedBodyPort.Urethra,
                    Intent = AccessIntent.Configure,
                    NeedsHands = true
                }, () => AttachNow(bag), out _);
                return;
            }

            // 地面无菌袋：先走到袋子旁拾取，再挂接到目标身上（禁止隔空瞬移）
            if (!JobDriver_KeyholderAdjustGear.QueueThingAction(actor, bag, () =>
            {
                if (bag.Destroyed || !bag.Spawned || target.Dead || target.Destroyed) return;
                bag.DeSpawn();
                if (actor.inventory?.innerContainer == null || !actor.inventory.innerContainer.TryAdd(bag))
                {
                    if (actor.Map != null)
                        GenPlace.TryPlaceThing(bag, actor.Position, actor.Map, ThingPlaceMode.Near);
                    return;
                }
                if (isSelf)
                {
                    AttachNow(bag);
                    return;
                }
                AccessExecutor.TryExecuteConfigure(new AccessRequest
                {
                    Actor = actor,
                    Target = target,
                    TargetPorts = UnifiedBodyPort.Urethra,
                    Intent = AccessIntent.Configure,
                    NeedsHands = true
                }, () => AttachNow(bag), out _);
            }))
            {
                Messages.Message("BodyFluid.NanoUnreachable".Translate(), bag, MessageTypeDefOf.RejectInput, false);
            }
        }));
    }

    static Thing FindAvailableSterileBag(Pawn actor, Pawn target, out bool fromMapGround)
    {
        fromMapGround = false;
        ThingDef bagDef = BodyFluidDefOf.BodyFluid_SterileBag;
        if (bagDef == null) return null;

        static Thing ScanInv(Pawn p, ThingDef def, bool preferEmpty)
        {
            var inv = p?.inventory?.innerContainer;
            if (inv == null) return null;
            Thing fallback = null;
            for (int i = 0; i < inv.Count; i++)
            {
                Thing t = inv[i];
                if (t?.def != def) continue;
                if (t.TryGetComp<Comp_SterileBag>() is { IsEmpty: true }) return t;
                fallback ??= t;
            }
            return preferEmpty ? null : fallback;
        }

        Thing found = ScanInv(actor, bagDef, true) ?? ScanInv(target, bagDef, true)
            ?? ScanInv(actor, bagDef, false) ?? ScanInv(target, bagDef, false);
        if (found != null) return found;

        Map map = target?.Map ?? actor?.Map;
        if (map?.listerThings == null) return null;
        var mapBags = map.listerThings.ThingsOfDef(bagDef);
        for (int i = 0; i < mapBags.Count; i++)
        {
            Thing t = mapBags[i];
            if (t == null || !t.Spawned || t.Destroyed || t.IsForbidden(actor)) continue;
            if (t.TryGetComp<Comp_SterileBag>() is { IsEmpty: true }
                && actor.CanReserveAndReach(t, PathEndMode.ClosestTouch, Danger.Some))
            {
                fromMapGround = true;
                return t;
            }
        }
        return null;
    }

    static List<FloatMenuOption> BuildStandaloneExternalControlOptions(
        Pawn actor,
        Pawn target,
        bool isSelf,
        bool armbinder,
        bool canTouch,
        NanoOpeningFlags coveredOpenings)
    {
        var opts = new List<FloatMenuOption>(6);
        var worn = target.apparel?.WornApparel;
        if (worn == null) return opts;

        bool addedBagControls = false;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            if (ap == null || NanoBodysuitUtility.IsNanoSuit(ap)) continue;
            bool locked = Comp_LockableApparel.IsLockedApparel(ap);
            if (!isSelf && !locked) continue;
            if (!isSelf && locked && !RjwBondageHelper.HasMatchingHolokey(actor, ap)) continue;

            Comp_PortableBreastPump bp = ap.TryGetComp<Comp_PortableBreastPump>();
            if (bp != null)
            {
                if ((coveredOpenings & NanoOpeningFlags.Breasts) != 0) continue;
                AddExternalPumpFolder(opts, ap, bp.AutoPump, bp.Intensity, actor, target, UnifiedBodyPort.Breasts, isSelf, armbinder, canTouch,
                    on => bp.SetAutoPump(on, byKeyholder: true),
                    tier => bp.SetIntensityTier(tier, byKeyholder: true));
                continue;
            }

            Comp_PortableGenitalPumpBase gp = ap.TryGetComp<Comp_PortableGenitalPumpBase>();
            if (gp != null)
            {
                if ((coveredOpenings & NanoOpeningFlags.Genitals) != 0) continue;
                UnifiedBodyPort port = ap.TryGetComp<Comp_PortableCumPump>() != null ? UnifiedBodyPort.Penis : UnifiedBodyPort.Vagina;
                AddExternalPumpFolder(opts, ap, gp.AutoPump, gp.Intensity, actor, target, port, isSelf, armbinder, canTouch,
                    on => gp.SetAutoPump(on, byKeyholder: true),
                    tier => gp.SetIntensityTier(tier, byKeyholder: true));
                continue;
            }

            Comp_Catheter cath = ap.TryGetComp<Comp_Catheter>();
            if (cath != null)
            {
                if ((coveredOpenings & NanoOpeningFlags.Urethra) != 0) continue;
                string ecLabel = (cath.ValveOpen ? "BodyFluid.NanoMenu.ExternalCatheterOff" : "BodyFluid.NanoMenu.ExternalCatheterOn").Translate();
                bool hasCathKey = !locked || RjwBondageHelper.HasMatchingHolokey(actor, ap)
                    || BodyPortResolver.IsRemoteControlAllowed(actor, target, UnifiedBodyPort.Urethra);
                if (!hasCathKey)
                {
                    opts.Add(new FloatMenuOption("BodyFluid.NanoMenu.LockedGroupTag".Translate(ecLabel), null));
                    continue;
                }
                opts.Add(MakeActionOption(ecLabel, actor, target, UnifiedBodyPort.Urethra, isSelf, armbinder, canTouch, false,
                    () => cath.SetValveOpen(!cath.ValveOpen)));
                if (!addedBagControls)
                {
                    AddSterileBagControls(opts, actor, target, null, isSelf, armbinder, canTouch);
                    AddCatheterLinkControls(opts, actor, target, isSelf, armbinder, canTouch);
                    addedBagControls = true;
                }
            }
        }

        if ((coveredOpenings & NanoOpeningFlags.Breasts) == 0)
            AddAbsorbSwapControls(opts, actor, target, genital: false, isSelf, armbinder, canTouch);
        if ((coveredOpenings & NanoOpeningFlags.Genitals) == 0)
        {
            AddChastityCageControls(opts, actor, target, isSelf, armbinder, canTouch);
            AddAbsorbSwapControls(opts, actor, target, genital: true, isSelf, armbinder, canTouch);
        }

        return opts;
    }

    static void AddCatheterLinkControls(
        List<FloatMenuOption> opts,
        Pawn actor,
        Pawn target,
        bool isSelf,
        bool armbinder,
        bool canTouch)
    {
        bool hasLink = CatheterLinkUtility.TryGetActiveLink(target, out Pawn linkPartner) && linkPartner != null;
        bool paused = CatheterLinkUtility.IsAutoLinkPaused(target);
        if (!hasLink && !paused) return;

        if (hasLink)
        {
            string flowLabel = CatheterLinkUtility.FlowModeLabel(target, linkPartner);
            opts.Add(MakeActionOption(flowLabel, actor, target, UnifiedBodyPort.Urethra, isSelf, armbinder, canTouch, false,
                () => CatheterLinkUtility.CycleFlowMode(target, linkPartner)));
        }

        string linkLabel = (paused ? "BodyFluid.CatheterLinkPaused" : "BodyFluid.CatheterLinkToggle").Translate();
        opts.Add(MakeActionOption(linkLabel, actor, target, UnifiedBodyPort.Urethra, isSelf, armbinder, canTouch, false,
            () =>
            {
                bool nextPaused = !paused;
                CatheterLinkUtility.SetAutoLinkPaused(target, nextPaused);
                string msgKey = nextPaused ? "BodyFluid.CatheterLinkPausedMsg" : "BodyFluid.CatheterLinkResumedMsg";
                Messages.Message(msgKey.Translate(target.LabelShort), target, MessageTypeDefOf.SilentInput, false);
            }));
    }

    static void AddChastityCageControls(
        List<FloatMenuOption> opts,
        Pawn actor,
        Pawn target,
        bool isSelf,
        bool armbinder,
        bool canTouch)
    {
        var worn = target.apparel?.WornApparel;
        if (worn == null) return;
        Apparel cage = null;
        Comp_ChastityCageSize sizeComp = null;
        for (int i = 0; i < worn.Count; i++)
        {
            Comp_ChastityCageSize sc = worn[i]?.TryGetComp<Comp_ChastityCageSize>();
            if (sc != null)
            {
                cage = worn[i];
                sizeComp = sc;
                break;
            }
        }
        if (cage == null || sizeComp == null) return;

        string title = "BodyFluid.ChastityCage.SizeGizmo".Translate(Comp_ChastityCageSize.SizeLabel(sizeComp.Size));
        bool locked = Comp_LockableApparel.IsLockedApparel(cage);
        bool hasPerm = locked
            ? (RjwBondageHelper.HasMatchingHolokey(actor, cage) || BodyPortResolver.IsRemoteControlAllowed(actor, target, UnifiedBodyPort.Genitals))
            : isSelf;
        if (!hasPerm)
        {
            if (isSelf && locked)
                opts.Add(new FloatMenuOption("BodyFluid.NanoMenu.LockedGroupTag".Translate(title), null));
            return;
        }

        opts.Add(new FloatMenuOption(title + " ▸", () =>
        {
            ChastityCageSize[] sizes = { ChastityCageSize.Standard, ChastityCageSize.Small, ChastityCageSize.Micro };
            var sub = new List<FloatMenuOption>(3);
            for (int i = 0; i < sizes.Length; i++)
            {
                ChastityCageSize sz = sizes[i];
                string prefix = sizeComp.Size == sz ? "● " : "○ ";
                sub.Add(MakeActionOption(prefix + Comp_ChastityCageSize.SizeLabel(sz),
                    actor, target, UnifiedBodyPort.Genitals, isSelf, armbinder, canTouch, false,
                    () => sizeComp.SetSize(sz)));
            }
            Find.WindowStack?.Add(new FloatMenu(sub));
        }));
    }

    static void AddAbsorbSwapControls(
        List<FloatMenuOption> opts,
        Pawn actor,
        Pawn target,
        bool genital,
        bool isSelf,
        bool armbinder,
        bool canTouch)
    {
        var worn = target.apparel?.WornApparel;
        if (worn == null) return;

        string label = (genital ? "BodyFluid.AbsorbSwapUnderwear" : "BodyFluid.AbsorbSwapPad").Translate();
        UnifiedBodyPort port = genital ? UnifiedBodyPort.Genitals : UnifiedBodyPort.Breasts;
        Comp_ApparelFluidAbsorb actionable = null;
        bool anyLockedForSelf = false;
        for (int i = 0; i < worn.Count; i++)
        {
            Apparel ap = worn[i];
            Comp_ApparelFluidAbsorb ab = ap?.TryGetComp<Comp_ApparelFluidAbsorb>();
            if (ab == null) continue;
            if (!(genital ? ab.AbsorbsGenital : ab.AbsorbsMilk)) continue;
            if (ab.FillRatio < 0.75f) continue;

            bool locked = Comp_LockableApparel.IsLockedApparel(ap);
            bool hasPerm = locked
                ? (RjwBondageHelper.HasMatchingHolokey(actor, ap) || BodyPortResolver.IsRemoteControlAllowed(actor, target, port))
                : (isSelf || AccessGate.IsDownedOrSurgery(target));
            if (hasPerm)
            {
                actionable = ab;
                break;
            }
            if (isSelf && locked)
                anyLockedForSelf = true;
        }

        if (actionable == null)
        {
            if (anyLockedForSelf)
                opts.Add(new FloatMenuOption("BodyFluid.NanoMenu.LockedGroupTag".Translate(label), null));
            return;
        }

        opts.Add(MakeActionOption(label, actor, target, port, isSelf, armbinder, canTouch, false, () =>
        {
            actionable.ClearStored();
            RealisticOverflowWetHelper.OnPadSwap(target);
        }));
    }
}
