using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Milk.Helpers;

/// <summary>自行注射授精管的感染风险高于医生手术。</summary>
public static class DonorInseminationInfectionUtility
{
    public const float SelfIngestInfectionChance = 0.11f;

    public static float SurgeryInfectionChance(Pawn medic)
    {
        int med = medic?.skills?.GetSkill(SkillDefOf.Medicine)?.Level ?? 0;
        float skillFactor = Mathf.Clamp(1f - med * 0.04f, 0.35f, 1f);
        return 0.04f * skillFactor;
    }

    public static void TryRollInfection(Pawn recipient, float chance)
    {
        if (recipient == null || !Rand.Chance(chance)) return;
        BodyPartRecord part = recipient.RaceProps.body.GetPartsWithDef(BodyPartDefOf.Torso).FirstOrFallback();
        if (part == null) return;
        Hediff hediff = HediffMaker.MakeHediff(HediffDefOf.WoundInfection, recipient, part);
        recipient.health.AddHediff(hediff, part);
    }
}