using BodyFluid.Compat;
using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Latex;

/// <summary>点子 A：血缘至上文化信徒穿戴同血脉产主的活性乳胶衣时获得正面心情。</summary>
public class ThoughtWorker_AciBloodlineLatexHarmony : ThoughtWorker
{
    protected override ThoughtState CurrentStateInternal(Pawn p)
    {
        if (p?.apparel?.WornApparel == null || !ModsConfig.IdeologyActive) return ThoughtState.Inactive;
        if (!AciLactationCompat.HasBloodlinePurityMeme(p)) return ThoughtState.Inactive;

        var worn = p.apparel.WornApparel;
        for (int i = 0; i < worn.Count; i++)
        {
            if (worn[i]?.TryGetComp<Comp_LivingLatexSuit>() == null) continue;
            Pawn producer = worn[i].TryGetComp<Comp_ShowProducer>()?.producer;
            if (producer == null || producer == p) continue;
            if (AciLactationCompat.AreBloodKin(p, producer))
                return ThoughtState.ActiveAtStage(0);
        }
        return ThoughtState.Inactive;
    }
}
