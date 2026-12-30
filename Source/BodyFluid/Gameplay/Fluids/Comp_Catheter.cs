using BodyFluid.UI;
using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Fluids;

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
    public Thing AttachedBag
    {
        get
        {
            if (attachedBag != null && attachedBag.Destroyed)
                attachedBag = null;
            return attachedBag;
        }
    }
    public Apparel Apparel => parent as Apparel;
    public Pawn Wearer => Apparel?.Wearer;

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref valveOpen, "BodyFluid.CatheterValveOpen", false);
        Scribe_Values.Look(ref hangPos, "BodyFluid.CatheterHangPos", BagHangPosition.None);
        Scribe_References.Look(ref attachedBag, "BodyFluid.CatheterBag");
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
        if (!open && Wearer != null)
            CatheterLinkUtility.SetAutoLinkPaused(Wearer, true);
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
        if (bag == null || bag.Destroyed || AttachedBag != null) return false;
        if (bag.TryGetComp<Comp_SterileBag>() == null) return false;
        // 从地图/其他持有人背包移入穿戴者背包后再挂到引用上
        Pawn wearer = Wearer;
        if (wearer != null)
            CatheterUtility.MoveBagToWearerInventory(wearer, bag);
        else if (bag.Spawned)
            bag.DeSpawn();
        attachedBag = bag;
        bag.TryGetComp<Comp_SterileBag>()?.ApplyDrawColor();
        Window_ProducerRestrictions.NotifyStateChanged(wearer);
        return true;
    }

    public Thing DetachBag()
    {
        Thing bag = AttachedBag;
        attachedBag = null;
        Window_ProducerRestrictions.NotifyStateChanged(Wearer);
        return bag;
    }

    public override void Notify_Unequipped(Pawn pawn)
    {
        DetachBag();
        base.Notify_Unequipped(pawn);
    }

    public override void PostDestroy(DestroyMode mode, Map previousMap)
    {
        DetachBag();
        base.PostDestroy(mode, previousMap);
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

    public static string HangLabel(BagHangPosition hang) => hang switch
    {
        BagHangPosition.LowDrain => "BodyFluid.CatheterHangLow".Translate(),
        BagHangPosition.HighInfuse => "BodyFluid.CatheterHangHigh".Translate(),
        _ => "BodyFluid.CatheterHangNone".Translate(),
    };

    public override string CompInspectStringExtra()
    {
        string valve = valveOpen
            ? "BodyFluid.CatheterValveOpenLabel".Translate()
            : "BodyFluid.CatheterValveClosedLabel".Translate();
        string hang = HangLabel(hangPos);
        Thing bagThing = AttachedBag;
        string bag = bagThing != null
            ? bagThing.LabelCap
            : "BodyFluid.SterileBagEmpty".Translate();
        return valve + " · " + hang + " · " + bag;
    }
}
