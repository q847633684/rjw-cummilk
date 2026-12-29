using BodyFluid.Core;
using RimWorld;
using Verse;
using Verse.AI;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

public class MentalBreakWorker_RefuseMilking : MentalBreakWorker
{
    public override bool BreakCanOccur(Pawn pawn)
    {
        if (!LactationSocialHelper.Enabled) return false;
        if (!base.BreakCanOccur(pawn)) return false;
        if (pawn?.RaceProps?.Humanlike != true || !pawn.IsLactating()) return false;
        bool livestock = BodyFluidDefOf.BodyFluid_TreatedAsMilkLivestock?.Worker?.CurrentState(pawn).Active == true;
        bool industrial = LactationSocialHelper.IndustrialLowersLivestockThreshold(pawn);
        float mood = pawn.needs?.mood?.CurLevelPercentage ?? 1f;
        return livestock && (industrial || mood <= 0.35f);
    }
}
