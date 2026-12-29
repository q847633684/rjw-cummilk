using MilkCum.Core;
using MilkCum.Milk.Helpers;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilkCum.Milk.MentalStates;

public class MentalBreakWorker_RefuseMilking : MentalBreakWorker
{
    public override bool BreakCanOccur(Pawn pawn)
    {
        if (!LactationSocialHelper.Enabled) return false;
        if (!base.BreakCanOccur(pawn)) return false;
        if (pawn?.RaceProps?.Humanlike != true || !pawn.IsLactating()) return false;
        bool livestock = MilkCumDefOf.MilkCum_TreatedAsMilkLivestock?.Worker?.CurrentState(pawn).Active == true;
        bool industrial = LactationSocialHelper.IndustrialLowersLivestockThreshold(pawn);
        float mood = pawn.needs?.mood?.CurLevelPercentage ?? 1f;
        return livestock && (industrial || mood <= 0.35f);
    }
}
