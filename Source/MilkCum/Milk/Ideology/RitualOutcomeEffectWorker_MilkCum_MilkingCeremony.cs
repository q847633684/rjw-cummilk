using System.Collections.Generic;
using System.Linq;
using MilkCum.Core;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;

namespace MilkCum.Milk.Ideology;

/// <summary>共沐哺乳/定期收奶：仪式结束后按 progress 给泌乳参与者喷乳刺激 + 短时 hediff。</summary>
public class RitualOutcomeEffectWorker_MilkCum_MilkingCeremony : RitualOutcomeEffectWorker_FromQuality
{
    public RitualOutcomeEffectWorker_MilkCum_MilkingCeremony() { }

    public RitualOutcomeEffectWorker_MilkCum_MilkingCeremony(RitualOutcomeEffectDef def) : base(def) { }

    public override void Apply(float progress, Dictionary<Pawn, int> totalPresence, LordJob_Ritual jobRitual)
    {
        base.Apply(progress, totalPresence, jobRitual);
        if (totalPresence == null || totalPresence.Count == 0) return;
        // progress 大致对应质量；差结果不给 buff
        if (progress < 0.35f) return;
        float scale = progress >= 0.75f ? 1.75f : 1.15f;
        foreach (Pawn p in totalPresence.Keys.Where(x => x != null && !x.Dead))
        {
            if (!p.IsLactating()) continue;
            p.LactatingHediffComp()?.ApplyLetdownStimulusToAllSides(scale);
            if (MilkCumDefOf.MilkCum_RitualLetdownBoost != null && !p.health.hediffSet.HasHediff(MilkCumDefOf.MilkCum_RitualLetdownBoost))
                p.health.AddHediff(MilkCumDefOf.MilkCum_RitualLetdownBoost);
        }
    }
}
