using System.Collections.Generic;
using System.Linq;
using BodyFluid.Core;
using RimWorld;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>共沐哺乳/定期收奶：仪式结束后按 progress 给泌乳参与者喷乳刺激 + 短时 hediff。</summary>
public class RitualOutcomeEffectWorker_BodyFluid_MilkingCeremony : RitualOutcomeEffectWorker_FromQuality
{
    public RitualOutcomeEffectWorker_BodyFluid_MilkingCeremony() { }

    public RitualOutcomeEffectWorker_BodyFluid_MilkingCeremony(RitualOutcomeEffectDef def) : base(def) { }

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
            if (BodyFluidDefOf.BodyFluid_RitualLetdownBoost != null && !p.health.hediffSet.HasHediff(BodyFluidDefOf.BodyFluid_RitualLetdownBoost))
                p.health.AddHediff(BodyFluidDefOf.BodyFluid_RitualLetdownBoost);
            // 仪式额外排一点奶（非完整排空）
            var milk = p.Comp_BodyFluidMilkable();
            if (milk != null)
            {
                float take = Mathf.Min(0.15f * scale, milk.TotalPoolEquivalent() * 0.12f);
                if (take > 0.02f)
                    milk.DrainDualStore(take, countAsEmptying: false, wantIsNutrition: false);
            }
        }
    }
}
