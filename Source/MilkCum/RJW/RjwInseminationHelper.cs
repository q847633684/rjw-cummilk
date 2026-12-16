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

    public static bool TryInseminate(Pawn recipient, Comp_DonorSemen sample)
    {
        if (recipient == null || sample == null || !recipient.IsAdult()) return false;
        Pawn donor = sample.donor;
        if (donor == null) return false;
        if (!Rand.Chance(0.32f * sample.EffectiveVitality())) return false;

        TryRjwImpregnate(recipient, donor);
        return recipient.health?.hediffSet?.HasHediff(HediffDefOf.PregnantHuman) == true
            || HasRjwPregnancy(recipient);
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