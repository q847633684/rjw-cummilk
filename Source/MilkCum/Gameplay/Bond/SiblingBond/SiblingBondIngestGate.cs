using MilkCum.Milk.Comps;
using RimWorld;
using Verse;

namespace MilkCum.Milk.SiblingBond;

public static class SiblingBondIngestGate
{
    public static void Apply(ref bool allow, Pawn eater, Thing food)
    {
        if (!allow || eater == null || food == null) return;
        Pawn producer = food.TryGetComp<CompShowProducer>()?.producer;
        if (producer == null || producer.Destroyed || producer == eater) return;
        if (!SiblingExclusivityHelper.IsOutsiderBlocked(eater, producer, SiblingExclusivityHelper.BlockContext.IngestFluid, food))
            return;
        allow = false;
    }

    public static void NotifyIngested(Thing food, Pawn ingester)
    {
        if (food == null || ingester == null) return;
        Pawn producer = food.TryGetComp<MilkCum.Milk.Comps.CompShowProducer>()?.producer;
        if (producer == null) return;
        SiblingBondSocialHelper.OnPartnerFlavorIngest(ingester, producer);
        if (SiblingBondEnvironmentHelper.SameRoom(ingester, producer))
            SiblingBondSocialHelper.OnSharedSealDrink(ingester, producer);
        MilkCum.Milk.Cultivation.BioTaijiResonanceSystem.NotifyIngestedFluid(ingester, food, producer);
    }
}