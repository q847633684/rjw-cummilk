using BodyFluid.Core;
using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Fluids;

/// <summary>S16 爱心食品：有产主章时走潮吹液香氛心情；轻量下游 hediff。</summary>
public static class S16FoodIngestHelper
{
    const string CookieDef = "S16LoveCookie";
    const string NectarDef = "S16LoveNectar";

    public static void NotifyIngested(Pawn ingester, Thing food)
    {
        if (ingester == null || food?.def == null || !ingester.RaceProps.Humanlike) return;
        string dn = food.def.defName;
        if (dn != CookieDef && dn != NectarDef) return;

        Pawn producer = food.TryGetComp<Comp_ShowProducer>()?.producer;
        if (producer != null && !producer.Destroyed)
            ApplyProducerScentThoughts(ingester, producer);

        if (dn == NectarDef)
            TryGiveLightLubricated(ingester);
        else if (dn == CookieDef && ingester.IsLactating())
            TryGiveLightLetdown(ingester);
    }

    static void ApplyProducerScentThoughts(Pawn ingester, Pawn producer)
    {
        var mem = ingester.needs?.mood?.thoughts?.memories;
        if (mem == null) return;

        ThoughtDef comfort = BodyFluidDefOf.BodyFluid_GirlCumScentComfort;
        ThoughtDef awkward = BodyFluidDefOf.BodyFluid_GirlCumScentAwkward;
        ThoughtDef mild = BodyFluidDefOf.BodyFluid_GirlCumScentComfortMild;

        if (producer == ingester || producer.IsLovePartnerOf(ingester))
        {
            if (comfort != null)
                mem.TryGainMemory(comfort, producer == ingester ? null : producer);
            return;
        }

        int opinion = ingester.relations?.OpinionOf(producer) ?? 0;
        if (opinion >= 20)
        {
            if (comfort != null)
                mem.TryGainMemory(comfort, producer);
            return;
        }

        if (awkward != null)
            mem.TryGainMemory(awkward, producer);
        else if (mild != null)
            mem.TryGainMemory(mild);
    }

    static void TryGiveLightLetdown(Pawn ingester)
    {
        if (BodyFluidDefOf.BodyFluid_OxytocinLetdown == null || ingester.health?.hediffSet == null) return;
        if (ingester.health.hediffSet.HasHediff(BodyFluidDefOf.BodyFluid_OxytocinLetdown)) return;
        ingester.health.AddHediff(BodyFluidDefOf.BodyFluid_OxytocinLetdown);
    }

    static void TryGiveLightLubricated(Pawn ingester)
    {
        HediffDef def = GirlCumDownstreamHelper.LubricatedDef;
        if (def == null || ingester.health?.hediffSet == null) return;
        Hediff existing = ingester.health.hediffSet.GetFirstHediffOfDef(def);
        if (existing != null)
        {
            if (existing.Severity < 0.45f)
                existing.Severity = 0.45f;
            return;
        }
        Hediff h = HediffMaker.MakeHediff(def, ingester);
        h.Severity = 0.45f;
        ingester.health.AddHediff(h);
    }
}