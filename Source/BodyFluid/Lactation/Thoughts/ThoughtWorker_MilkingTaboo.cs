using RimWorld;
using Verse;
using BodyFluid.Compat;
using BodyFluid.Data;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Lactation;

/// <summary>Ideology：持有 BodyFluid_Milking_Taboo 且正在泌乳时轻微负心情。</summary>
public class ThoughtWorker_MilkingTaboo : ThoughtWorker
{
    protected override ThoughtState CurrentStateInternal(Pawn p)
    {
        if (p?.Ideo == null || !ModsConfig.IdeologyActive) return ThoughtState.Inactive;
        if (!p.IsLactating()) return ThoughtState.Inactive;
        if (!IdeoCompat.HasPrecept(p, "BodyFluid_Milking_Taboo")) return ThoughtState.Inactive;
        return ThoughtState.ActiveAtStage(0);
    }
}
