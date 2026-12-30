using System.Collections.Generic;
using BodyFluid.Core;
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

public class FloatMenuOptionProvider_SterileBag : FloatMenuOptionProvider
{
    protected override bool Drafted => true;
    protected override bool Undrafted => true;
    protected override bool Multiselect => false;
    protected override bool RequiresManipulation => true;
    protected override bool CanSelfTarget => true;
    protected override bool MechanoidCanDo => false;

    public override bool TargetThingValid(Thing thing, FloatMenuContext context)
    {
        if (!base.TargetThingValid(thing, context)) return false;
        if (thing?.def == BodyFluidDefOf.BodyFluid_SterileBag) return true;
        return thing is Pawn;
    }

    public override IEnumerable<FloatMenuOption> GetOptionsFor(Thing clickedThing, FloatMenuContext context)
    {
        Pawn sel = context.FirstSelectedPawn;
        if (sel == null) yield break;
        if (clickedThing?.def == BodyFluidDefOf.BodyFluid_SterileBag && clickedThing.Spawned)
        {
            bool hasCath = CatheterUtility.TryGetActiveCatheter(sel, out _, out _, out Thing existing, out _);
            var nanoSelf = NanoBodysuitUtility.GetWornCompForPart(sel, NanoBodysuitQueryPart.Bladder);
            bool hasPump = Comp_PortableBreastPump.GetWornBreastPump(sel) != null
                || Comp_PortableGenitalPumpBase.GetWornGenitalPump(sel, lockedOnly: false) != null
                || (nanoSelf != null && nanoSelf.HasBuiltInCatheter && nanoSelf.IsBodyLayerActive && !CatheterUtility.IsBuiltInHiddenByOpenUrethra(sel));
            if (!hasCath && !hasPump) yield break;
            if (existing != null || (nanoSelf != null && nanoSelf.AttachedSterileBag != null)) yield break;
            if (!sel.CanReach(clickedThing, PathEndMode.ClosestTouch, Danger.Deadly)) yield break;
            string selfHangLabel = "BodyFluid.SterileBagHangOnSelf".Translate();
            if (BodyPortResolver.IsWearingArmbinder(sel))
            {
                yield return new FloatMenuOption(selfHangLabel + " (" + "BodyFluid.FailArmbinderHands".Translate() + ")", null);
                yield break;
            }
            var selfReq = new AccessRequest
            {
                Actor = sel,
                Target = sel,
                TargetPorts = UnifiedBodyPort.Urethra,
                Intent = AccessIntent.Configure,
                NeedsHands = true
            };
            var selfDecision = AccessPolicy.Evaluate(selfReq);
            if (!selfDecision.Allowed)
            {
                yield return new FloatMenuOption(selfHangLabel + " (" + (selfDecision.FailReasonKey ?? "BodyFluid.UrethraLocked").Translate() + ")", null);
                yield break;
            }
            yield return new FloatMenuOption(selfHangLabel, () =>
            {
                void Do()
                {
                    if (clickedThing.Destroyed || !clickedThing.Spawned) return;
                    bool hasKey = BodyPortResolver.HoldsAllRequiredKeys(sel, sel, UnifiedBodyPort.Urethra, physicalOnly: true);
                    clickedThing.DeSpawn();
                    if (!CatheterUtility.TryAttachBag(sel, clickedThing, byKeyholder: hasKey, out string fail))
                    {
                        GenPlace.TryPlaceThing(clickedThing, sel.Position, sel.Map, ThingPlaceMode.Near);
                        if (!fail.NullOrEmpty()) Messages.Message(fail, MessageTypeDefOf.RejectInput, false);
                        return;
                    }
                    CatheterLinkUtility.NotifyManualBagAttach(sel);
                }
                BodyFluid.Gear.JobDriver_KeyholderAdjustGear.QueueThingAction(sel, clickedThing, Do);
            });
            yield break;
        }
        if (clickedThing is not Pawn target) yield break;
        // 访客/盟友严格保护：禁止未授权挂摘袋与灌液
        if (target != sel && AccessGate.IsVisitorOrAllyOperator(target)) yield break;
        bool armbound = BodyPortResolver.IsWearingArmbinder(sel);
        List<Thing> bagsInInv = CollectBagsInInventory(sel);
        Thing bagToHang = PickBagForHanging(bagsInInv);
        bool targetHasCath = CatheterUtility.TryGetActiveCatheter(target, out _, out _, out Thing existingBag, out _);
        var nanoT = NanoBodysuitUtility.GetWornCompForPart(target, NanoBodysuitQueryPart.Bladder);
        bool targetHasPump = Comp_PortableBreastPump.GetWornBreastPump(target) != null
            || Comp_PortableGenitalPumpBase.GetWornGenitalPump(target, lockedOnly: false) != null
            || (nanoT != null && nanoT.HasBuiltInCatheter && nanoT.IsBodyLayerActive && !CatheterUtility.IsBuiltInHiddenByOpenUrethra(target));
        if (bagToHang != null && (targetHasCath || targetHasPump) && existingBag == null && (nanoT == null || nanoT.AttachedSterileBag == null))
        {
            string hangLabel = "BodyFluid.SterileBagHangOnOther".Translate(target.LabelShort);
            if (armbound)
                yield return new FloatMenuOption(hangLabel + " (" + "BodyFluid.FailArmbinderHands".Translate() + ")", null);
            else
                yield return new FloatMenuOption(hangLabel, () =>
                {
                    var req = new AccessRequest
                    {
                        Actor = sel,
                        Target = target,
                        TargetPorts = UnifiedBodyPort.Urethra,
                        Intent = AccessIntent.Configure,
                        NeedsHands = true
                    };
                    void Do()
                    {
                        var bagComp = bagToHang.TryGetComp<Comp_SterileBag>();
                        if (bagComp != null && !bagComp.IsEmpty && bagComp.SourceProducer != null && bagComp.SourceProducer != target)
                            Messages.Message("BodyFluid.SterileBagLatexProducerHint".Translate(bagComp.SourceProducer.LabelShort, target.LabelShort), target, MessageTypeDefOf.CautionInput, false);
                        bool hasKey = BodyPortResolver.HoldsAllRequiredKeys(sel, target, UnifiedBodyPort.Urethra);
                        if (!CatheterUtility.TryAttachBag(target, bagToHang, byKeyholder: hasKey, out string fail))
                            Messages.Message(fail ?? "BodyFluid.SterileBagNeedCatheter".Translate(), MessageTypeDefOf.RejectInput, false);
                        else CatheterLinkUtility.NotifyManualBagAttach(target);
                    }
                    AccessExecutor.TryExecuteConfigure(req, Do, out _);
                });
        }
        if (CatheterUtility.TryGetActiveCatheter(target, out _, out _, out Thing wornBag, out _) && wornBag != null)
        {
            string detLabel = "BodyFluid.SterileBagDetach".Translate(target.LabelShort);
            if (armbound)
                yield return new FloatMenuOption(detLabel + " (" + "BodyFluid.FailArmbinderHands".Translate() + ")", null);
            else
                yield return new FloatMenuOption(detLabel, () =>
                {
                    var req = new AccessRequest
                    {
                        Actor = sel,
                        Target = target,
                        TargetPorts = UnifiedBodyPort.Urethra,
                        Intent = AccessIntent.Configure,
                        NeedsHands = true
                    };
                    void Do()
                    {
                        bool hasKey = BodyPortResolver.HoldsAllRequiredKeys(sel, target, UnifiedBodyPort.Urethra);
                        Thing bag = CatheterUtility.TryDetachBag(target, byKeyholder: hasKey);
                        if (bag == null) return;
                        PlaceBagWithWearer(target, bag);
                    }
                    AccessExecutor.TryExecuteConfigure(req, Do, out _);
                });
        }
        bool hasWomb = BodyPortResolver.IsPortPhysicallyPresent(target, UnifiedBodyPort.Vagina);
        bool hasAnus = BodyPortResolver.IsPortPhysicallyPresent(target, UnifiedBodyPort.Anus);
        if ((hasWomb || hasAnus) && bagsInInv.Count > 0)
        {
            int nonEmptyCount = 0;
            for (int i = 0; i < bagsInInv.Count; i++)
            {
                Comp_SterileBag c = bagsInInv[i]?.TryGetComp<Comp_SterileBag>();
                if (c != null && !c.IsEmpty) nonEmptyCount++;
            }
            for (int i = 0; i < bagsInInv.Count; i++)
            {
                Thing bag = bagsInInv[i];
                Comp_SterileBag bagComp = bag?.TryGetComp<Comp_SterileBag>();
                if (bagComp == null || bagComp.IsEmpty) continue;
                string suffix = nonEmptyCount > 1 ? $" [{bag.LabelShortCap}]" : string.Empty;
                if (hasWomb)
                    yield return InfuseOption("BodyFluid.SterileBagInfuseWomb".Translate(target.LabelShort) + suffix, sel, target, bag, FluidInfusionChamber.Womb);
                if (hasAnus)
                    yield return InfuseOption("BodyFluid.SterileBagInfuseAnus".Translate(target.LabelShort) + suffix, sel, target, bag, FluidInfusionChamber.Anus);
            }
        }
    }

    /// <summary>被锁、束臂或封堵、点下去也会被拒绝时，提前变灰并写明原因。</summary>
    static FloatMenuOption InfuseOption(string label, Pawn actor, Pawn target, Thing bag, FluidInfusionChamber chamber)
    {
        if (BodyPortResolver.IsWearingArmbinder(actor))
            return new FloatMenuOption(label + " (" + "BodyFluid.FailArmbinderHands".Translate() + ")", null);
        string reason = InfuseBlockReason(actor, target, chamber);
        if (reason != null)
            return new FloatMenuOption(label + " (" + reason + ")", null);
        return new FloatMenuOption(label, () => TryInfuseChamber(actor, target, bag, chamber));
    }

    static string InfuseBlockReason(Pawn actor, Pawn target, FluidInfusionChamber chamber)
    {
        var nano = NanoBodysuitUtility.GetWornCompForPart(
            target,
            chamber == FluidInfusionChamber.Anus ? NanoBodysuitQueryPart.Anus : NanoBodysuitQueryPart.Genitals);
        UnifiedBodyPort port = chamber == FluidInfusionChamber.Anus ? UnifiedBodyPort.Anus : UnifiedBodyPort.Vagina;
        var facts = BodyPortResolver.GetPortFacts(target, port, actor);
        var decision = AccessPolicy.Evaluate(new AccessRequest
        {
            Actor = actor,
            Target = target,
            TargetPorts = port,
            Intent = AccessIntent.Configure,
            NeedsHands = true
        });
        if (!decision.Allowed)
        {
            string fallback = chamber == FluidInfusionChamber.Anus
                ? "BodyFluid.AnusBlocked"
                : "BodyFluid.FailGenitalChastityLocked";
            string key = decision.FailReasonKey;
            if (key.NullOrEmpty() || key == AccessPolicyCore.FailBreastLocked)
                key = fallback;
            return key.Translate();
        }
        if (chamber == FluidInfusionChamber.Anus)
        {
            bool nanoBuiltInPlug = nano != null && nano.AddedPlug;
            if (!facts.HasAnyPartOrInnerLock && !nanoBuiltInPlug && FluidInfusionUtility.IsChamberSealed(target, FluidInfusionChamber.Anus))
                return "BodyFluid.SterileBagInfuseBlocked".Translate();
            return null;
        }
        if (chamber == FluidInfusionChamber.Womb)
        {
            if (!facts.HasAnyPartOrInnerLock && FluidInfusionUtility.HasVaginalPlug(target) && !facts.IsOpen)
                return "BodyFluid.SterileBagInfuseBlocked".Translate();
        }
        return null;
    }

    static void TryInfuseChamber(Pawn actor, Pawn target, Thing bag, FluidInfusionChamber chamber)
    {
        if (actor == null || target == null || bag == null) return;
        Comp_SterileBag bagComp = bag.TryGetComp<Comp_SterileBag>();
        if (bagComp == null || bagComp.IsEmpty)
        { Messages.Message("BodyFluid.SterileBagEmptyNeedFluid".Translate(), MessageTypeDefOf.RejectInput, false); return; }
        UnifiedBodyPort port = chamber == FluidInfusionChamber.Anus ? UnifiedBodyPort.Anus : UnifiedBodyPort.Vagina;
        var req = new AccessRequest
        {
            Actor = actor,
            Target = target,
            TargetPorts = port,
            Intent = AccessIntent.Configure,
            NeedsHands = true
        };
        void Do()
        {
            var batch = bagComp.TakeProportional(0.25f);
            if (batch.Count == 0) { Messages.Message("BodyFluid.SterileBagEmptyNeedFluid".Translate(), MessageTypeDefOf.RejectInput, false); return; }
            for (int i = 0; i < batch.Count; i++)
            {
                var (kind, took, src) = batch[i];
                if (took <= 0.0001f) continue;
                float added = FluidInfusionUtility.AddFluid(target, chamber, kind, took, src);
                if (added < took - 0.0001f) bagComp.Add(kind, took - added, src);
            }
        }
        AccessExecutor.TryExecuteConfigure(req, Do, out _);
    }

    static void PlaceBagWithWearer(Pawn wearer, Thing bag)
        => CatheterUtility.MoveBagToWearerInventory(wearer, bag, dropNearIfFull: true);

    static List<Thing> CollectBagsInInventory(Pawn pawn)
    {
        var list = new List<Thing>();
        if (pawn?.inventory?.innerContainer == null) return list;
        for (int i = 0; i < pawn.inventory.innerContainer.Count; i++)
        {
            Thing t = pawn.inventory.innerContainer[i];
            if (t?.def == BodyFluidDefOf.BodyFluid_SterileBag)
                list.Add(t);
        }
        return list;
    }

    static Thing PickBagForHanging(List<Thing> bags)
    {
        if (bags == null || bags.Count == 0) return null;
        for (int i = 0; i < bags.Count; i++)
        {
            Comp_SterileBag c = bags[i]?.TryGetComp<Comp_SterileBag>();
            if (c != null && c.IsEmpty) return bags[i];
        }
        return bags[0];
    }
}
