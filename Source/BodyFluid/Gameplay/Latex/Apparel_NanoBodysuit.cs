using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Latex;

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
