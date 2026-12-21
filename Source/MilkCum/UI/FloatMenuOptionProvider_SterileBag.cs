using System.Collections.Generic;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Fluids;
using MilkCum.Milk.Helpers;
using MilkCum.RJW;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.UI;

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
        if (thing?.def == MilkCumDefOf.MilkCum_SterileBag) return true;
        return thing is Pawn;
    }

    public override IEnumerable<FloatMenuOption> GetOptionsFor(Thing clickedThing, FloatMenuContext context)
    {
        Pawn sel = context.FirstSelectedPawn;
        if (sel == null) yield break;
        if (clickedThing?.def == MilkCumDefOf.MilkCum_SterileBag && clickedThing.Spawned)
        {
            bool locked = false;
            bool hasCath = CatheterUtility.TryGetActiveCatheter(sel, out _, out locked, out Thing existing, out _);
            var nanoSelf = NanoBodysuitUtility.GetWornComp(sel);
            bool hasPump = Comp_PortableBreastPump.GetWornBreastPump(sel) != null
                || Comp_PortableGenitalPumpBase.GetWornGenitalPump(sel, lockedOnly: false) != null
                || (nanoSelf != null && nanoSelf.BodyForm != NanoBodyForm.None);
            if (!hasCath && !hasPump) yield break;
            if (existing != null || (nanoSelf != null && nanoSelf.AttachedSterileBag != null)) yield break;
            if (!sel.CanReach(clickedThing, PathEndMode.ClosestTouch, Danger.Deadly)) yield break;
            yield return new FloatMenuOption("MilkCum.SterileBagHangOnSelf".Translate(), () =>
            {
                void Do()
                {
                    if (clickedThing.Spawned) clickedThing.DeSpawn();
                    if (!CatheterUtility.TryAttachBag(sel, clickedThing, byKeyholder: true, out string fail))
                    {
                        GenPlace.TryPlaceThing(clickedThing, sel.Position, sel.Map, ThingPlaceMode.Near);
                        if (!fail.NullOrEmpty()) Messages.Message(fail, MessageTypeDefOf.RejectInput, false);
                        return;
                    }
                    CatheterLinkUtility.NotifyManualBagAttach(sel);
                }
                if (!locked) Do(); else CatheterControlDispatch.TryApply(sel, Do);
            });
            yield break;
        }
        if (clickedThing is not Pawn target) yield break;
        Thing bagInInv = FindBagInInventory(sel);
        bool hangLocked = false;
        bool targetHasCath = CatheterUtility.TryGetActiveCatheter(target, out _, out hangLocked, out Thing existingBag, out _);
        var nanoT = NanoBodysuitUtility.GetWornComp(target);
        bool targetHasPump = Comp_PortableBreastPump.GetWornBreastPump(target) != null
            || Comp_PortableGenitalPumpBase.GetWornGenitalPump(target, lockedOnly: false) != null
            || (nanoT != null && nanoT.BodyForm != NanoBodyForm.None);
        if (bagInInv != null && (targetHasCath || targetHasPump) && existingBag == null && (nanoT == null || nanoT.AttachedSterileBag == null))
        {
            yield return new FloatMenuOption("MilkCum.SterileBagHangOnOther".Translate(target.LabelShort), () =>
            {
                void Do()
                {
                    var bagComp = bagInInv.TryGetComp<Comp_SterileBag>();
                    if (bagComp != null && bagComp.FluidKind == InfusedFluidKind.LivingLatex && bagComp.SourceProducer != null && bagComp.SourceProducer != target)
                        Messages.Message("MilkCum.SterileBagLatexProducerHint".Translate(bagComp.SourceProducer.LabelShort, target.LabelShort), target, MessageTypeDefOf.CautionInput, false);
                    if (!CatheterUtility.TryAttachBag(target, bagInInv, byKeyholder: true, out string fail))
                        Messages.Message(fail ?? "MilkCum.SterileBagNeedCatheter".Translate(), MessageTypeDefOf.RejectInput, false);
                    else CatheterLinkUtility.NotifyManualBagAttach(target);
                }
                if (!hangLocked) Do(); else CatheterControlDispatch.TryApply(target, Do);
            });
        }
        if (CatheterUtility.TryGetActiveCatheter(target, out _, out bool cathLocked, out Thing wornBag, out _) && wornBag != null)
        {
            yield return new FloatMenuOption("MilkCum.SterileBagDetach".Translate(target.LabelShort), () =>
            {
                void Do()
                {
                    Thing bag = CatheterUtility.TryDetachBag(target, byKeyholder: true);
                    if (bag == null) return;
                    if (sel.inventory != null) sel.inventory.innerContainer.TryAdd(bag, true);
                    else if (sel.Map != null) GenPlace.TryPlaceThing(bag, sel.Position, sel.Map, ThingPlaceMode.Near);
                }
                if (!cathLocked) Do(); else CatheterControlDispatch.TryApply(target, Do);
            });
        }
        if (bagInInv != null)
        {
            Comp_SterileBag bagComp = bagInInv.TryGetComp<Comp_SterileBag>();
            if (bagComp != null && !bagComp.IsEmpty)
            {
                yield return InfuseOption("MilkCum.SterileBagInfuseWomb".Translate(target.LabelShort), sel, target, bagInInv, FluidInfusionChamber.Womb);
                yield return InfuseOption("MilkCum.SterileBagInfuseAnus".Translate(target.LabelShort), sel, target, bagInInv, FluidInfusionChamber.Anus);
            }
        }
    }

    /// <summary>被锁或封堵、点下去也会被拒绝时，提前变灰并写明原因。</summary>
    static FloatMenuOption InfuseOption(string label, Pawn actor, Pawn target, Thing bag, FluidInfusionChamber chamber)
    {
        string reason = InfuseBlockReason(actor, target, chamber);
        if (reason != null)
            return new FloatMenuOption(label + " (" + reason + ")", null);
        return new FloatMenuOption(label, () => TryInfuseChamber(actor, target, bag, chamber));
    }

    static string InfuseBlockReason(Pawn actor, Pawn target, FluidInfusionChamber chamber)
    {
        var nano = NanoBodysuitUtility.GetWornComp(target);
        if (chamber == FluidInfusionChamber.Anus)
        {
            if (FluidInfusionUtility.IsChamberSealed(target, FluidInfusionChamber.Anus))
                return "MilkCum.SterileBagInfuseBlocked".Translate();
            return null;
        }
        if (chamber == FluidInfusionChamber.Womb)
        {
            bool genitalsLocked = nano != null && nano.GenitalsLocked && !nano.OpenGenitals;
            if (genitalsLocked)
            {
                bool keyholder = actor != target && nano.Suit != null && (RjwBondageHelper.HasMatchingHolokey(actor, nano.Suit) || LatexAssimilationSystem.CanProducerRemoteControl(actor, target));
                if (!keyholder) return "MilkCum.SterileBagInfuseNeedKey".Translate();
            }
            else if (FluidInfusionUtility.HasVaginalPlug(target) && !(nano != null && nano.OpenGenitals))
                return "MilkCum.SterileBagInfuseBlocked".Translate();
        }
        return null;
    }

    static void TryInfuseChamber(Pawn actor, Pawn target, Thing bag, FluidInfusionChamber chamber)
    {
        if (actor == null || target == null || bag == null) return;
        Comp_SterileBag bagComp = bag.TryGetComp<Comp_SterileBag>();
        if (bagComp == null || bagComp.IsEmpty)
        { Messages.Message("MilkCum.SterileBagEmptyNeedFluid".Translate(), MessageTypeDefOf.RejectInput, false); return; }
        var nano = NanoBodysuitUtility.GetWornComp(target);
        if (chamber == FluidInfusionChamber.Anus)
        {
            if (FluidInfusionUtility.IsChamberSealed(target, FluidInfusionChamber.Anus))
            { Messages.Message("MilkCum.SterileBagInfuseBlocked".Translate(), MessageTypeDefOf.RejectInput, false); return; }
        }
        else if (chamber == FluidInfusionChamber.Womb)
        {
            bool genitalsLocked = nano != null && nano.GenitalsLocked && !nano.OpenGenitals;
            if (genitalsLocked)
            {
                bool keyholder = actor != target && nano.Suit != null && (RjwBondageHelper.HasMatchingHolokey(actor, nano.Suit) || LatexAssimilationSystem.CanProducerRemoteControl(actor, target));
                if (!keyholder) { Messages.Message("MilkCum.SterileBagInfuseNeedKey".Translate(), MessageTypeDefOf.RejectInput, false); return; }
            }
            else if (FluidInfusionUtility.HasVaginalPlug(target) && !(nano != null && nano.OpenGenitals))
            { Messages.Message("MilkCum.SterileBagInfuseBlocked".Translate(), MessageTypeDefOf.RejectInput, false); return; }
        }
        void Do()
        {
            float took = bagComp.Take(0.25f, out var kind, out var src);
            if (took <= 0.0001f) { Messages.Message("MilkCum.SterileBagEmptyNeedFluid".Translate(), MessageTypeDefOf.RejectInput, false); return; }
            float added = FluidInfusionUtility.AddFluid(target, chamber, kind, took, src); // 来源按液体原本的产生者，不记成操作的人
            if (added < took - 0.0001f) bagComp.Add(kind, took - added, src);
        }
        bool needWalk = nano != null && nano.GenitalsLocked && !nano.OpenGenitals && chamber == FluidInfusionChamber.Womb;
        if (!needWalk) Do(); else CatheterControlDispatch.TryApply(target, Do);
    }

    static Thing FindBagInInventory(Pawn pawn)
    {
        if (pawn?.inventory?.innerContainer == null) return null;
        for (int i = 0; i < pawn.inventory.innerContainer.Count; i++)
        {
            Thing t = pawn.inventory.innerContainer[i];
            if (t?.def == MilkCumDefOf.MilkCum_SterileBag) return t;
        }
        return null;
    }
}
