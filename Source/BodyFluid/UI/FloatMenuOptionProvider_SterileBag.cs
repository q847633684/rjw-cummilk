using System.Collections.Generic;
using BodyFluid.Core;
using BodyFluid.RJW;
using RimWorld;
using UnityEngine;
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
            if (!sel.CanReach(clickedThing, PathEndMode.ClosestTouch, Danger.Deadly)) yield break;
            foreach (FloatMenuOption opt in OptionsForGroundSterileBag(sel, clickedThing))
                yield return opt;
            yield break;
        }
        if (clickedThing is not Pawn target) yield break;
        // 访客/盟友严格保护：禁止未授权挂摘袋与灌液
        if (target != sel && AccessGate.IsVisitorOrAllyOperator(target)) yield break;
        bool armbound = BodyPortResolver.IsWearingArmbinder(sel);
        List<Thing> bagsInInv = CollectBagsInInventory(sel);
        Thing bagToHang = PickBagForHanging(bagsInInv);
        bool nanoHandlesBag = NanoBodysuitUtility.GetWornCompForPart(target, NanoBodysuitQueryPart.Bladder) is { IsBodyLayerActive: true };
        if (!nanoHandlesBag && bagToHang != null && CanReceiveSterileBag(target))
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
        if (!nanoHandlesBag && CatheterUtility.TryGetActiveCatheter(target, out _, out _, out Thing wornBag, out _) && wornBag != null)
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
            var nonEmptyBags = new List<Thing>(bagsInInv.Count);
            for (int i = 0; i < bagsInInv.Count; i++)
            {
                Comp_SterileBag c = bagsInInv[i]?.TryGetComp<Comp_SterileBag>();
                if (c != null && !c.IsEmpty) nonEmptyBags.Add(bagsInInv[i]);
            }
            if (nonEmptyBags.Count == 1)
            {
                Thing bag = nonEmptyBags[0];
                if (hasWomb)
                    yield return InfuseChamberOption("BodyFluid.SterileBagInfuseWomb".Translate(target.LabelShort), sel, target, bag, FluidInfusionChamber.Womb);
                if (hasAnus)
                    yield return InfuseChamberOption("BodyFluid.SterileBagInfuseAnus".Translate(target.LabelShort), sel, target, bag, FluidInfusionChamber.Anus);
            }
            else if (nonEmptyBags.Count > 1)
            {
                if (hasWomb)
                {
                    yield return BuildMultiBagInfuseFolder(
                        "BodyFluid.SterileBagInfuseWombSubmenu".Translate(target.LabelShort, nonEmptyBags.Count),
                        sel, target, nonEmptyBags, FluidInfusionChamber.Womb);
                }
                if (hasAnus)
                {
                    yield return BuildMultiBagInfuseFolder(
                        "BodyFluid.SterileBagInfuseAnusSubmenu".Translate(target.LabelShort, nonEmptyBags.Count),
                        sel, target, nonEmptyBags, FluidInfusionChamber.Anus);
                }
            }
        }
    }

    static bool CanReceiveSterileBag(Pawn pawn)
    {
        if (pawn == null || pawn.Dead || pawn.Destroyed) return false;
        bool hasCath = CatheterUtility.TryGetActiveCatheter(pawn, out _, out _, out Thing existing, out _);
        var nano = NanoBodysuitUtility.GetWornCompForPart(pawn, NanoBodysuitQueryPart.Bladder);
        bool hasPump = Comp_PortableBreastPump.GetWornBreastPump(pawn) != null
            || Comp_PortableGenitalPumpBase.GetWornGenitalPump(pawn, lockedOnly: false) != null
            || GameComponent_AnalSterileBag.HasInterface(pawn)
            || (nano != null && nano.HasBuiltInCatheter && nano.IsBodyLayerActive && !CatheterUtility.IsBuiltInHiddenByOpenUrethra(pawn));
        if (!hasCath && !hasPump) return false;
        if (existing != null || (nano != null && nano.AttachedSterileBag != null)) return false;
        return true;
    }

    static IEnumerable<FloatMenuOption> OptionsForGroundSterileBag(Pawn sel, Thing bagThing)
    {
        bool armbound = BodyPortResolver.IsWearingArmbinder(sel);
        if (CanReceiveSterileBag(sel))
        {
            string selfHangLabel = "BodyFluid.SterileBagHangOnSelf".Translate();
            if (armbound)
            {
                yield return new FloatMenuOption(selfHangLabel + " (" + "BodyFluid.FailArmbinderHands".Translate() + ")", null);
            }
            else
            {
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
                }
                else
                {
                    yield return new FloatMenuOption(selfHangLabel, () =>
                    {
                        void Do()
                        {
                            if (bagThing.Destroyed || !bagThing.Spawned) return;
                            bool hasKey = BodyPortResolver.HoldsAllRequiredKeys(sel, sel, UnifiedBodyPort.Urethra, physicalOnly: true);
                            bagThing.DeSpawn();
                            if (!CatheterUtility.TryAttachBag(sel, bagThing, byKeyholder: hasKey, out string fail))
                            {
                                GenPlace.TryPlaceThing(bagThing, sel.Position, sel.Map, ThingPlaceMode.Near);
                                if (!fail.NullOrEmpty()) Messages.Message(fail, MessageTypeDefOf.RejectInput, false);
                                return;
                            }
                            CatheterLinkUtility.NotifyManualBagAttach(sel);
                        }
                        BodyFluid.Gear.JobDriver_KeyholderAdjustGear.QueueThingAction(sel, bagThing, Do);
                    });
                }
            }
        }

        // 支持地面无菌袋直接挂给其他可达殖民者/奴隶/囚犯
        Map map = sel.Map;
        if (map?.mapPawns == null || !sel.IsColonistPlayerControlled) yield break;
        var seen = new HashSet<Pawn> { sel };
        var otherOpts = new List<FloatMenuOption>();

        void ConsiderOther(Pawn other)
        {
            if (other == null || other.Dead || !seen.Add(other)) return;
            if (AccessGate.IsVisitorOrAllyOperator(other)) return;
            if (!CanReceiveSterileBag(other)) return;
            if (!sel.CanReach(other, PathEndMode.Touch, Danger.Some)) return;

            string label = "BodyFluid.SterileBagHangOnOther".Translate(other.LabelShort);
            if (armbound)
            {
                otherOpts.Add(new FloatMenuOption(label + " (" + "BodyFluid.FailArmbinderHands".Translate() + ")", null));
                return;
            }
            var req = new AccessRequest
            {
                Actor = sel,
                Target = other,
                TargetPorts = UnifiedBodyPort.Urethra,
                Intent = AccessIntent.Configure,
                NeedsHands = true
            };
            var decision = AccessPolicy.Evaluate(req);
            if (!decision.Allowed)
            {
                otherOpts.Add(new FloatMenuOption(label + " (" + (decision.FailReasonKey ?? "BodyFluid.UrethraLocked").Translate() + ")", null));
                return;
            }
            Pawn capOther = other;
            otherOpts.Add(new FloatMenuOption(label, () => QueuePickupAndHangOnOther(sel, bagThing, capOther)));
        }

        foreach (Pawn c in map.mapPawns.FreeColonists) ConsiderOther(c);
        foreach (Pawn s in map.mapPawns.SlavesOfColonySpawned) ConsiderOther(s);
        foreach (Pawn pr in map.mapPawns.PrisonersOfColony) ConsiderOther(pr);

        if (otherOpts.Count == 1)
            yield return otherOpts[0];
        else if (otherOpts.Count > 1)
        {
            yield return new FloatMenuOption(
                "BodyFluid.SterileBagHangOnOtherSubmenu".Translate(otherOpts.Count),
                () => Find.WindowStack?.Add(new FloatMenu(otherOpts)));
        }
    }

    static void QueuePickupAndHangOnOther(Pawn actor, Thing bagThing, Pawn target)
    {
        if (actor == null || target == null || bagThing == null || bagThing.Destroyed || !bagThing.Spawned) return;
        BodyFluid.Gear.JobDriver_KeyholderAdjustGear.QueueThingAction(actor, bagThing, () =>
        {
            if (bagThing.Destroyed || !bagThing.Spawned || target.Dead || target.Destroyed) return;
            bagThing.DeSpawn();
            if (actor.inventory?.innerContainer == null || !actor.inventory.innerContainer.TryAdd(bagThing))
            {
                if (actor.Map != null)
                    GenPlace.TryPlaceThing(bagThing, actor.Position, actor.Map, ThingPlaceMode.Near);
                return;
            }
            var req = new AccessRequest
            {
                Actor = actor,
                Target = target,
                TargetPorts = UnifiedBodyPort.Urethra,
                Intent = AccessIntent.Configure,
                NeedsHands = true
            };
            void DoAttach()
            {
                if (bagThing.Destroyed || target.Dead || target.Destroyed) return;
                var bagComp = bagThing.TryGetComp<Comp_SterileBag>();
                if (bagComp != null && !bagComp.IsEmpty && bagComp.SourceProducer != null && bagComp.SourceProducer != target)
                    Messages.Message("BodyFluid.SterileBagLatexProducerHint".Translate(bagComp.SourceProducer.LabelShort, target.LabelShort), target, MessageTypeDefOf.CautionInput, false);
                bool hasKey = BodyPortResolver.HoldsAllRequiredKeys(actor, target, UnifiedBodyPort.Urethra);
                if (!CatheterUtility.TryAttachBag(target, bagThing, byKeyholder: hasKey, out string fail))
                    Messages.Message(fail ?? "BodyFluid.SterileBagNeedCatheter".Translate(), MessageTypeDefOf.RejectInput, false);
                else
                    CatheterLinkUtility.NotifyManualBagAttach(target);
            }
            AccessExecutor.TryExecuteConfigure(req, DoAttach, out _);
        });
    }

    /// <summary>被锁、束臂或封堵、点下去也会被拒绝时，提前变灰并写明原因；否则打开 25% / 50% / 100% 灌注比例子菜单。</summary>
    static FloatMenuOption InfuseChamberOption(string label, Pawn actor, Pawn target, Thing bag, FluidInfusionChamber chamber)
    {
        if (BodyPortResolver.IsWearingArmbinder(actor))
            return new FloatMenuOption(label + " (" + "BodyFluid.FailArmbinderHands".Translate() + ")", null);
        string reason = InfuseBlockReason(actor, target, chamber);
        if (reason != null)
            return new FloatMenuOption(label + " (" + reason + ")", null);
        return new FloatMenuOption(label + " ▸", () => OpenInfuseFractionMenu(actor, target, bag, chamber));
    }

    static FloatMenuOption BuildMultiBagInfuseFolder(string folderLabel, Pawn actor, Pawn target, List<Thing> bags, FluidInfusionChamber chamber)
    {
        if (BodyPortResolver.IsWearingArmbinder(actor))
            return new FloatMenuOption(folderLabel + " (" + "BodyFluid.FailArmbinderHands".Translate() + ")", null);
        string reason = InfuseBlockReason(actor, target, chamber);
        if (reason != null)
            return new FloatMenuOption(folderLabel + " (" + reason + ")", null);
        return new FloatMenuOption(folderLabel, () =>
        {
            var bagOpts = new List<FloatMenuOption>(bags.Count);
            for (int i = 0; i < bags.Count; i++)
            {
                Thing capBag = bags[i];
                Comp_SterileBag c = capBag?.TryGetComp<Comp_SterileBag>();
                if (c == null || c.IsEmpty) continue;
                string bagSummary = $"{capBag.LabelShortCap} ({c.Fill01.ToStringPercent()}) ▸";
                bagOpts.Add(new FloatMenuOption(bagSummary, () => OpenInfuseFractionMenu(actor, target, capBag, chamber)));
            }
            if (bagOpts.Count > 0)
                Find.WindowStack?.Add(new FloatMenu(bagOpts));
        });
    }

    static void OpenInfuseFractionMenu(Pawn actor, Pawn target, Thing bag, FluidInfusionChamber chamber)
    {
        var opts = new List<FloatMenuOption>(3)
        {
            new("BodyFluid.SterileBagInfuseFraction25".Translate(), () => TryInfuseChamber(actor, target, bag, chamber, 0.25f)),
            new("BodyFluid.SterileBagInfuseFraction50".Translate(), () => TryInfuseChamber(actor, target, bag, chamber, 0.50f)),
            new("BodyFluid.SterileBagInfuseFraction100".Translate(), () => TryInfuseChamber(actor, target, bag, chamber, 1.00f)),
        };
        Find.WindowStack?.Add(new FloatMenu(opts));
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

    static void TryInfuseChamber(Pawn actor, Pawn target, Thing bag, FluidInfusionChamber chamber, float fractionOfBagCapacity)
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
            float wantBag = fractionOfBagCapacity >= 0.999f
                ? bagComp.Amount
                : bagComp.Capacity * Mathf.Clamp01(fractionOfBagCapacity);
            var batch = bagComp.TakeProportional(wantBag);
            if (batch.Count == 0) { Messages.Message("BodyFluid.SterileBagEmptyNeedFluid".Translate(), MessageTypeDefOf.RejectInput, false); return; }
            float chamberCapMl = Mathf.Max(1f, FluidInfusionUtility.GetChamberCapacityMl(target, chamber));
            float bagCapMl = Mathf.Max(1f, bagComp.TotalCapacityMl);
            float bagUnitMl = bagCapMl / Mathf.Max(0.01f, bagComp.Capacity);
            for (int i = 0; i < batch.Count; i++)
            {
                var (kind, tookBag, src) = batch[i];
                if (tookBag <= 0.0001f) continue;
                float tookMl = tookBag * bagUnitMl;
                float chamberWant = tookMl / chamberCapMl;
                float addedChamber = FluidInfusionUtility.AddFluid(target, chamber, kind, chamberWant, src);
                if (addedChamber < chamberWant - 0.0001f)
                {
                    float unaddedMl = (chamberWant - addedChamber) * chamberCapMl;
                    bagComp.Add(kind, unaddedMl / bagUnitMl, src);
                }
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
