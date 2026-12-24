using RimWorld;
using Verse;

namespace MilkCum.Milk.SiblingBond;

public static class SiblingBondIngestGate
{
    public static void Apply(ref bool allow, Pawn eater, Thing food)
    {
        if (!allow || eater == null || food == null) return;
        int prodId = SiblingExclusivityHelper.ProducerIdFromProduct(food);
        if (prodId <= 0) return;
        Pawn producer = FindProducer(prodId);
        if (producer == null || producer == eater) return;
        if (!SiblingExclusivityHelper.IsOutsiderBlocked(eater, producer, SiblingExclusivityHelper.BlockContext.IngestFluid, food))
            return;
        allow = false;
    }

    static Pawn FindProducer(int thingId)
    {
        foreach (Pawn p in PawnsFinder.AllMapsWorldAndTemporary_Alive)
        {
            if (p.thingIDNumber == thingId) return p;
        }
        return null;
    }

    public static void NotifyIngested(Thing food, Pawn ingester)
    {
        if (food == null || ingester == null) return;
        Pawn producer = food.TryGetComp<MilkCum.Milk.Comps.CompShowProducer>()?.producer;
        if (producer == null) return;
        SiblingBondSocialHelper.OnPartnerFlavorIngest(ingester, producer);
        if (SiblingBondEnvironmentHelper.SameRoom(ingester, producer))
            SiblingBondSocialHelper.OnSharedSealDrink(ingester, producer);
    }
}