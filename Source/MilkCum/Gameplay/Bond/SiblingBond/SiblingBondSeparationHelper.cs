using MilkCum.Core;
using RimWorld;
using Verse;

namespace MilkCum.Milk.SiblingBond;

/// <summary>#43：双生契约后长期分房/分居躁动与工效下滑。</summary>
public static class SiblingBondSeparationHelper
{
    const int RestlessAfterDays = 2;

    public static void TickDaily(Pawn a, Pawn b, GameComponent_SiblingBond.PairRecord rec)
    {
        if (rec == null || !rec.twinContract) return;
        int day = GenDate.DaysPassed;
        if (rec.lastSeparationCheckDay == day) return;
        rec.lastSeparationCheckDay = day;

        bool apart = a.Map != b.Map
            || (!SiblingBondEnvironmentHelper.ShareBed(a, b)
                && !SiblingBondEnvironmentHelper.SameRoom(a, b));
        if (apart) rec.separationStreakDays++;
        else rec.separationStreakDays = 0;

        if (rec.separationStreakDays < RestlessAfterDays)
        {
            RemoveRestless(a);
            RemoveRestless(b);
            return;
        }
        TryAddRestless(a);
        TryAddRestless(b);
    }

    static void TryAddRestless(Pawn pawn)
    {
        HediffDef def = MilkCumDefOf.MilkCum_SiblingSeparationRestless;
        if (def == null || pawn?.health == null) return;
        if (!pawn.health.hediffSet.HasHediff(def))
            pawn.health.AddHediff(def);
    }

    static void RemoveRestless(Pawn pawn)
    {
        HediffDef def = MilkCumDefOf.MilkCum_SiblingSeparationRestless;
        if (def == null || pawn?.health == null) return;
        Hediff h = pawn.health.hediffSet.GetFirstHediffOfDef(def);
        if (h != null) pawn.health.RemoveHediff(h);
    }
}