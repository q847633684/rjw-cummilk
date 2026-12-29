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

public class MentalBreakWorker_UncontrolledVent : MentalBreakWorker
{
    public override bool BreakCanOccur(Pawn pawn)
    {
        if (!LactationSocialHelper.Enabled) return false;
        if (!base.BreakCanOccur(pawn)) return false;
        if (pawn?.RaceProps?.Humanlike != true || !pawn.IsAdult() || !pawn.IsLactating()) return false;
        var milk = pawn.Comp_BodyFluidMilkable();
        if (milk == null) return false;
        float fill = milk.Fullness / UnityEngine.Mathf.Max(0.01f, milk.maxFullness);
        bool livestock = BodyFluidDefOf.BodyFluid_TreatedAsMilkLivestock?.Worker?.CurrentState(pawn).Active == true;
        bool highPressure = fill >= 0.9f || milk.TicksFullPool >= 40000;
        var cumflation = Cumpilation.Cumflation.CumflationUtility.TryGetCumflationHediff(pawn);
        bool stuffed = cumflation != null && cumflation.Severity >= 0.6f;
        return livestock || highPressure || stuffed;
    }
}
