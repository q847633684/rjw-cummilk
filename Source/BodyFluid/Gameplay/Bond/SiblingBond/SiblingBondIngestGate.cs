using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Gear;

namespace BodyFluid.Bond;

public static class SiblingBondIngestGate
{
    public static void Apply(ref bool allow, Pawn eater, Thing food)
    {
        if (!allow || eater == null || food == null) return;
        Pawn producer = food.TryGetComp<Comp_ShowProducer>()?.producer;
        if (producer == null || producer.Destroyed || producer == eater) return;
        if (!SiblingExclusivityHelper.IsOutsiderBlocked(eater, producer, SiblingExclusivityHelper.BlockContext.IngestFluid, food))
            return;
        allow = false;
    }

    public static void NotifyIngested(Thing food, Pawn ingester)
    {
        if (food == null || ingester == null) return;
        Pawn producer = food.TryGetComp<BodyFluid.Gear.Comp_ShowProducer>()?.producer;
        if (producer == null) return;
        SiblingBondSocialHelper.OnPartnerFlavorIngest(ingester, producer);
        if (SiblingBondEnvironmentHelper.SameRoom(ingester, producer))
            SiblingBondSocialHelper.OnSharedSealDrink(ingester, producer);
        BodyFluid.Bond.BioTaijiResonanceSystem.NotifyIngestedFluid(ingester, food, producer);
    }
}