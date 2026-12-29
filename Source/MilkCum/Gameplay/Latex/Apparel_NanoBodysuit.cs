using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;

namespace MilkCum.Milk;

public class Apparel_NanoBodysuit : Apparel
{
    public override void Notify_Equipped(Pawn pawn)
    {
        base.Notify_Equipped(pawn);
        this.TryGetComp<Comp_NanoBodysuit>()?.NotifyEquipped(pawn);
    }

    public override void Notify_Unequipped(Pawn pawn)
    {
        this.TryGetComp<Comp_NanoBodysuit>()?.NotifyUnequipped(pawn);
        base.Notify_Unequipped(pawn);
    }
}
