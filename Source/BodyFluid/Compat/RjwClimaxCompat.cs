using RimWorld;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Compat;

/// <summary>
/// 可选零硬引用软桥：联动 rjw-climax-fx / rjw-elt-sexreaction 生态，
/// 在高潮喷乳反射或乳胶过载停机时统一触发体液晃动、微粒与轻微火花反馈。
/// </summary>
public static class RjwClimaxCompat
{
    public static void NotifyLactationOrLatexClimax(Pawn pawn, bool isLatexOverload = false)
    {
        if (pawn == null || !pawn.Spawned || pawn.Dead || pawn.Map == null) return;
        if (!pawn.RaceProps.Humanlike) return;

        BodyFluidVisualHelper.PulseActivityRemindExistingBodyFluid(pawn);
        if (pawn.IsLactating())
            MilkingChestDropVisualHelper.TrySpawnThrustDrop(pawn);

        if (isLatexOverload)
            FleckMaker.ThrowMicroSparks(pawn.DrawPos, pawn.Map);
    }
}
