using System.Collections.Generic;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using MilkCum.UI;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Fluids;

public class CompProperties_Catheter : CompProperties
{
    public CompProperties_Catheter()
    {
        compClass = typeof(Comp_Catheter);
    }
}

/// <summary>独立导尿管：两档阀门 + 袋位 + 可选锁具。</summary>
public class Comp_Catheter : ThingComp
{
    bool valveOpen;
    BagHangPosition hangPos = BagHangPosition.None;
    Thing attachedBag;

    public bool ValveOpen => valveOpen;
    public BagHangPosition HangPos => hangPos;
    public Thing AttachedBag => attachedBag;
    public Apparel Apparel => parent as Apparel;
    public Pawn Wearer => Apparel?.Wearer;

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref valveOpen, "MilkCum.CatheterValveOpen", false);
        Scribe_Values.Look(ref hangPos, "MilkCum.CatheterHangPos", BagHangPosition.None);
        Scribe_References.Look(ref attachedBag, "MilkCum.CatheterBag");
    }

    public bool IsEffectivelyLocked(Pawn pawn)
    {
        if (Comp_LockableApparel.IsLockedApparel(Apparel)) return true;
        var nano = NanoBodysuitUtility.GetWornComp(pawn);
        if (nano != null && (nano.UrethraLocked || nano.GenitalsLocked)) return true;
        return false;
    }

    public void SetValveOpen(bool open)
    {
        if (valveOpen == open) return;
        valveOpen = open;
        Window_ProducerRestrictions.NotifyStateChanged(Wearer);
    }

    public void SetHangPos(BagHangPosition hang)
    {
        if (hangPos == hang) return;
        hangPos = hang;
        Window_ProducerRestrictions.NotifyStateChanged(Wearer);
    }

    public bool AttachBag(Thing bag)
    {
        if (bag == null || attachedBag != null) return false;
        if (bag.TryGetComp<Comp_SterileBag>() == null) return false;
        // 从地图/背包拿起后挂到引用上；尽量放进穿戴者背包
        Pawn wearer = Wearer;
        if (bag.Spawned) bag.DeSpawn();
        if (wearer?.inventory != null && bag.holdingOwner == null)
            wearer.inventory.innerContainer.TryAdd(bag, true);
        attachedBag = bag;
        bag.TryGetComp<Comp_SterileBag>()?.ApplyDrawColor();
        Window_ProducerRestrictions.NotifyStateChanged(wearer);
        return true;
    }

    public Thing DetachBag()
    {
        Thing bag = attachedBag;
        attachedBag = null;
        Window_ProducerRestrictions.NotifyStateChanged(Wearer);
        return bag;
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        Pawn pawn = Wearer;
        if (pawn == null || !pawn.Spawned) return;
        CatheterFlowUtility.TickCatheter(pawn, 250);
            CatheterLinkUtility.TickLinkedPair(pawn, 250);
            CatheterLinkUtility.TickMutualLatexBagResonance(pawn, 250);
    }

    public override IEnumerable<Gizmo> CompGetWornGizmosExtra()
    {
        Pawn pawn = Wearer;
        if (pawn == null) yield break;
        bool locked = IsEffectivelyLocked(pawn);

        yield return new Command_Toggle
        {
            defaultLabel = valveOpen
                ? "MilkCum.CatheterValveOpenLabel".Translate()
                : "MilkCum.CatheterValveClosedLabel".Translate(),
            defaultDesc = "MilkCum.CatheterValveDesc".Translate(),
            isActive = () => valveOpen,
            toggleAction = () =>
            {
                bool next = !valveOpen;
                if (!locked)
                    SetValveOpen(next);
                else
                    CatheterControlDispatch.TryApply(pawn, () => SetValveOpen(next));
            },
            icon = TexCommand.ForbidOff,
        };

        yield return new Command_Action
        {
            defaultLabel = HangLabel(hangPos),
            defaultDesc = "MilkCum.CatheterHangDesc".Translate(),
            action = () =>
            {
                var next = hangPos switch
                {
                    BagHangPosition.None => BagHangPosition.LowDrain,
                    BagHangPosition.LowDrain => BagHangPosition.HighInfuse,
                    _ => BagHangPosition.None,
                };
                if (!locked)
                    SetHangPos(next);
                else
                    CatheterControlDispatch.TryApply(pawn, () => SetHangPos(next));
            },
            icon = TexCommand.Install,
        };
    }

    public static string HangLabel(BagHangPosition hang) => hang switch
    {
        BagHangPosition.LowDrain => "MilkCum.CatheterHangLow".Translate(),
        BagHangPosition.HighInfuse => "MilkCum.CatheterHangHigh".Translate(),
        _ => "MilkCum.CatheterHangNone".Translate(),
    };

    public override string CompInspectStringExtra()
    {
        string valve = valveOpen
            ? "MilkCum.CatheterValveOpenLabel".Translate()
            : "MilkCum.CatheterValveClosedLabel".Translate();
        string hang = HangLabel(hangPos);
        string bag = attachedBag != null
            ? attachedBag.LabelCap
            : "MilkCum.SterileBagEmpty".Translate();
        return valve + " · " + hang + " · " + bag;
    }
}
