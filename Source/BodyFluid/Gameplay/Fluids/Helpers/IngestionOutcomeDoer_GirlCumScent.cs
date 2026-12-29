using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Fluids;

/// <summary>用产主气味精油：恋人/自己安心；陌生人尴尬。无成瘾。</summary>
public class IngestionOutcomeDoer_GirlCumScent : IngestionOutcomeDoer
{
    public ThoughtDef comfortThought;
    /// <summary>无产主盖章时用（弱于 comfortThought）。缺省则不给安心。</summary>
    public ThoughtDef comfortThoughtAnonymous;
    public ThoughtDef awkwardThought;

    protected override void DoIngestionOutcomeSpecial(Pawn pawn, Thing ingested, int ingestedCount)
    {
        if (pawn?.needs?.mood?.thoughts?.memories == null || ingested == null) return;
        if (!pawn.RaceProps.Humanlike) return;

        Pawn producer = ingested.TryGetComp<Comp_ShowProducer>()?.producer;
        if (producer == null || producer.Destroyed)
        {
            ThoughtDef mild = comfortThoughtAnonymous ?? comfortThought;
            if (mild != null)
                pawn.needs.mood.thoughts.memories.TryGainMemory(mild);
            return;
        }

        if (producer == pawn || producer.IsLovePartnerOf(pawn))
        {
            if (comfortThought != null)
                pawn.needs.mood.thoughts.memories.TryGainMemory(comfortThought, producer == pawn ? null : producer);
            return;
        }

        int opinion = pawn.relations?.OpinionOf(producer) ?? 0;
        if (opinion >= 20)
        {
            if (comfortThought != null)
                pawn.needs.mood.thoughts.memories.TryGainMemory(comfortThought, producer);
            return;
        }

        if (awkwardThought != null)
            pawn.needs.mood.thoughts.memories.TryGainMemory(awkwardThought, producer);
    }
}
