using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace BodyFluid.Bond;

/// <summary>意识形态「体液调和仪」结算 Worker：按仪式品质校准参与者阴阳向 0 收敛并大幅推进闭关跃迁进度。</summary>
public class RitualOutcomeEffectWorker_BodyFluid_HarmonizationRite : RitualOutcomeEffectWorker_FromQuality
{
    public RitualOutcomeEffectWorker_BodyFluid_HarmonizationRite() { }

    public RitualOutcomeEffectWorker_BodyFluid_HarmonizationRite(RitualOutcomeEffectDef def) : base(def) { }

    public override void Apply(float progress, Dictionary<Pawn, int> totalPresence, LordJob_Ritual jobRitual)
    {
        base.Apply(progress, totalPresence, jobRitual);
        if (!BioTaijiResonanceSystem.IsEnabled || totalPresence == null || totalPresence.Count == 0)
            return;
        if (progress < 0.25f)
            return;

        float quality = Mathf.Clamp01(progress);
        int affected = 0;
        foreach (KeyValuePair<Pawn, int> kv in totalPresence)
        {
            Pawn p = kv.Key;
            if (p == null || p.Dead || p.Destroyed || p.RaceProps?.Humanlike != true) continue;
            BioTaijiResonanceSystem.ApplyHarmonizationRitualEffect(p, quality);
            affected++;
        }

        if (affected > 0 && jobRitual?.selectedTarget.IsValid == true)
        {
            Messages.Message(
                "BodyFluid.BioTaiji.RitualHarmonizedMsg".Translate(affected),
                jobRitual.selectedTarget,
                MessageTypeDefOf.PositiveEvent,
                false);
        }
    }
}
