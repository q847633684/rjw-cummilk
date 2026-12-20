using System.Reflection;
using HarmonyLib;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;

namespace MilkCum.RJW;

public static class RjwInseminationHelper
{
    static MethodInfo _impregnate;

    public static bool TryInseminate(Pawn recipient, Comp_DonorSemen sample, Pawn medic = null)
    {
        if (recipient == null || sample == null || !recipient.IsAdult()) return false;
        Pawn donor = sample.donor;
        if (donor == null)
        {
            Log.WarningOnce("[MilkCum] Donor insemination skipped: semen sample has no donor pawn.", 0x4D43494E);
            return false;
        }
        bool donorAdult = donor.ageTracker != null
            ? (donor.ageTracker.CurLifeStage?.developmentalStage ?? DevelopmentalStage.Adult) >= DevelopmentalStage.Adult
            : donor.IsAdult();
        if (!donorAdult) return false;

        float effVitality = sample.EffectiveVitality();
        if (effVitality <= 0.001f) return false;

        float chance = 0.32f * effVitality;
        if (medic != null)
        {
            int med = medic.skills?.GetSkill(SkillDefOf.Medicine)?.Level ?? 0;
            chance *= 0.85f + med * 0.035f;
        }

        if (!Rand.Chance(chance)) return false;

        TryRjwImpregnate(recipient, donor);
        bool pregnant = recipient.health?.hediffSet?.HasHediff(HediffDefOf.PregnantHuman) == true
            || HasRjwPregnancy(recipient);
        MilkCum.Compat.AciLactationCompat.NotifyBloodlineInsemination(recipient, donor);
        return pregnant;
    }

    static bool HasRjwPregnancy(Pawn pawn)
    {
        var def = DefDatabase<HediffDef>.GetNamedSilentFail("RJW_pregnancy");
        if (def == null) def = DefDatabase<HediffDef>.GetNamedSilentFail("Hediff_BasePregnancy");
        return def != null && pawn.health.hediffSet.HasHediff(def);
    }

    static void TryRjwImpregnate(Pawn mother, Pawn father)
    {
        try
        {
            var t = AccessTools.TypeByName("rjw.PregnancyHelper");
            if (t == null) return;
            _impregnate ??= AccessTools.Method(t, "impregnate", new[] { typeof(Pawn), typeof(Pawn) })
                ?? AccessTools.Method(t, "DoImpregnate", new[] { typeof(Pawn), typeof(Pawn) });
            _impregnate?.Invoke(null, new object[] { mother, father });
        }
        catch { /* RJW optional signature */ }
    }
}